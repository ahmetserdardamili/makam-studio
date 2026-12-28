"""Offline Aalto BABE-2 adapter for Ses Studio. Official weights; HT-Demucs vocal separation.
Input is the Aalto-precleaned 48 kHz stereo PCM signal. All processing is local.
"""
import os, sys, argparse, time, math, hashlib, contextlib
from pathlib import Path
ROOT=Path(__file__).resolve().parent
BABE=ROOT/'babe2'
for var,value in {'TORCH_HOME':str(BABE/'torch_cache'),'WANDB_MODE':'disabled','WANDB_DIR':str(BABE),'HF_HUB_OFFLINE':'1','TRANSFORMERS_OFFLINE':'1','HF_HUB_DISABLE_TELEMETRY':'1','TOKENIZERS_PARALLELISM':'false'}.items(): os.environ[var]=value
sys.path[:0]=[str(BABE/'fastdeps'),str(BABE/'sepdeps'),str(ROOT/'aalto/venv/Lib/site-packages'),str(ROOT/'sony/deps'),str(BABE/'source')]
FS=44100; LENGTH=131072; OVERLAP=13230
PROFILES={'quality':(51,100),'fast':(20,25)}

def report(text): print(text,flush=True)
def chunk_starts(n):
    if n<=LENGTH+round(.04*FS): return [max(0,(n-LENGTH)//2)]
    count=math.ceil((n-LENGTH)/(LENGTH-OVERLAP))+1
    return [round(i*(n-LENGTH)/(count-1)) for i in range(count)]

def main():
    p=argparse.ArgumentParser(); p.add_argument('--input',type=Path); p.add_argument('--output',type=Path);p.add_argument('--strength',type=float,default=.8);p.add_argument('--mix',choices=('full','half','detail'),default='detail');p.add_argument('--profile',choices=tuple(PROFILES),default='quality');p.add_argument('--offline',action='store_true');p.add_argument('--check',action='store_true');p.add_argument('--target-start',type=int,default=0,help='Start frame at 48 kHz after context separation');p.add_argument('--target-frames',type=int);p.add_argument('--compare-full',type=Path);p.add_argument('--compare-half',type=Path);p.add_argument('--compare-detail',type=Path);p.add_argument('--debug-vocal',type=Path);p.add_argument('--prepare-only',action='store_true');a=p.parse_args()
    if not 0<=a.strength<=1:raise ValueError('Invalid strength')
    import numpy as np
    import scipy.signal as sig
    import soundfile as sf
    import torch
    import torchaudio
    from fractions import Fraction
    from demucs.htdemucs import HTDemucs
    from demucs.states import load_model
    from demucs.apply import apply_model
    from hydra import initialize_config_dir, compose
    from utils import setup
    from collections import defaultdict
    from typing import Any
    from omegaconf.base import Metadata,ContainerMetadata
    from omegaconf import DictConfig,ListConfig
    from omegaconf.nodes import AnyNode
    from testing import sampler_BABE2
    ckpt_path=BABE/'VocalSet_male2_44kHz_6s-8kits.pt'; demucs_path=BABE/'torch_cache/hub/checkpoints/955717e8-8726e21a.th'
    for f in (ckpt_path,demucs_path):
        if not f.is_file():raise FileNotFoundError(f)
    if ckpt_path.stat().st_size!=663092884 or demucs_path.stat().st_size!=84141911:raise ValueError('Model checkpoint incomplete')
    if not torch.cuda.is_available():raise RuntimeError('BABE-2 requires a CUDA GPU. GPU not available.')
    if a.check:
        report('STATUS BABE-2 runtime ready: '+torch.cuda.get_device_name(0));return
    if a.input is None or a.output is None or a.input.resolve()==a.output.resolve() or a.output.exists():raise ValueError('Use separate input and a new output file')
    audio,sr=sf.read(str(a.input),dtype='float32',always_2d=True)
    if sr!=48000 or audio.shape[1]!=2 or not len(audio) or not np.isfinite(audio).all():raise ValueError('Expected nonempty stereo 48 kHz PCM')
    all_frames=len(audio); target_start=a.target_start; nframes=a.target_frames if a.target_frames is not None else all_frames-target_start
    if target_start<0 or nframes<=0 or target_start+nframes>all_frames:raise ValueError('Invalid target range')
    extra=[(a.compare_full,'full',1.),(a.compare_half,'half',1.),(a.compare_detail,'detail',.8)]
    outputs=[(a.output,a.mix,a.strength)]+[(path,kind,strength) for path,kind,strength in extra if path is not None]
    paths=[path.resolve() for path,_,_ in outputs]
    if len(set(paths))!=len(paths) or any(path==a.input.resolve() or path.exists() for path in paths):raise ValueError('Comparison outputs must be separate new files')
    selected_audio=audio[target_start:target_start+nframes]
    def unchanged():
        for path,_,_ in outputs:sf.write(str(path),selected_audio,sr,subtype='PCM_16')
        report('PROGRESS 100')
    steps,iters=PROFILES[a.profile]; device=torch.device('cuda:0'); torch.set_num_threads(4);torch.manual_seed(42);torch.backends.cuda.matmul.allow_tf32=True;torch.backends.cudnn.allow_tf32=True;torch.backends.cudnn.benchmark=False
    if (a.strength==0 and len(outputs)==1) or np.max(np.abs(audio))<1e-5:
        unchanged();return
    mono=torchaudio.functional.resample(torch.from_numpy(audio.mean(axis=1)),sr,FS).contiguous(); n=len(mono)
    report('STATUS HT-Demucs: vokal ve enstrumanlar ayriliyor')
    # Local verified official HT-Demucs checkpoint; never call the network loader.
    with open(demucs_path,'rb') as f:
        h=hashlib.sha256();
        for b in iter(lambda:f.read(1<<20),b''):h.update(b)
    if not h.hexdigest().startswith('8726e21a'):raise ValueError('Demucs checkpoint hash mismatch')
    import numpy.core.multiarray
    safe=[HTDemucs,Fraction,np.dtype,np.core.multiarray.scalar,type(np.dtype('float64')),type(np.dtype('float32')),type(np.dtype('int64')),type(np.dtype('int32'))]
    with torch.serialization.safe_globals(safe): pkg=torch.load(demucs_path,map_location='cpu',weights_only=True)
    model=load_model(pkg).to(device).eval();del pkg
    mix=mono.repeat(2,1); offset=mix.mean(); std=mix.mean(0).std()
    if float(std)<1e-7:unchanged();return
    with torch.no_grad(): stems=apply_model(model,((mix-offset)/std)[None],device=device,shifts=0,split=True,overlap=.25,progress=False)[0].cpu()*std
    vocal=stems[model.sources.index('vocals')].mean(0).contiguous().numpy();del stems,mix,model;torch.cuda.empty_cache();report('PROGRESS 9')
    # Separate using the whole recording context, then crop only the requested audition.
    first=round(target_start*FS/sr); count=round(nframes*FS/sr)
    mono=mono[first:first+count].contiguous(); vocal=vocal[first:first+count];n=len(mono);audio=selected_audio
    if n<1 or len(vocal)!=n:raise ValueError('Target crop failed')
    if a.debug_vocal is not None:
        if a.debug_vocal.exists():raise ValueError('Debug output already exists')
        sf.write(str(a.debug_vocal),vocal,FS,subtype='FLOAT')
    if a.prepare_only:
        report(f'STATUS Context preparation complete: {all_frames} input frames, {nframes} output frames');return
    # The browser experiment used seed 42 directly before BABE-2 model construction,
    # in a different process from Demucs. Reset after separation to reproduce it.
    torch.manual_seed(42);torch.backends.cudnn.benchmark=False
    report(f'STATUS BABE-2 model yukleniyor ({steps} adim, {iters} filtre iterasyonu)')
    with initialize_config_dir(config_dir=str(BABE/'source/conf'),version_base='1.3'):
        cfg=compose(config_name='conf_singing_voice',overrides=['tester=singer_evaluator_BABE2',f'tester.T={steps}',f'tester.blind_bwe.optimization.max_iter={iters}','tester.wandb.use=False','exp.device=cuda:0',f'exp.audio_len={LENGTH}'])
    net=setup.setup_network(cfg,device)
    with torch.serialization.safe_globals([Metadata,ContainerMetadata,DictConfig,ListConfig,AnyNode,defaultdict,Any,int,dict,list]): ckpt=torch.load(ckpt_path,map_location='cpu',weights_only=True)
    net.load_state_dict(ckpt['ema']); net.eval();net.requires_grad_(False)
    test=setup.setup_tester(cfg,network=net,diff_params=setup.setup_diff_parameters(cfg),device=device);test.LTAS_ref=ckpt['LTAS'].cpu();test.it=ckpt['it'];del ckpt;torch.backends.cudnn.benchmark=False
    lp=sig.butter(4,2200,fs=FS,output='sos');hp=sig.butter(4,2500,btype='highpass',fs=FS,output='sos')
    starts=chunk_starts(n); delta=np.zeros(n,np.float32);delta_detail=np.zeros(n,np.float32);weights=np.zeros(n,np.float32);raw_stdout=sys.stdout; started=time.monotonic();skips=0
    def progress(msg):print(msg,file=raw_stdout,flush=True)
    def step_progress(iterable,*args,**kwargs):
        # BABE-2's outer loop has exactly `steps` iterations; filters use `iters`.
        if len(iterable)!=steps:return iterable
        def generator():
            for j,k in enumerate(iterable):
                yield k
                frac=(idx+(j+1)/steps)/len(starts);progress(f'PROGRESS {min(98,round(10+88*frac))}')
                elapsed=time.monotonic()-started; remaining=elapsed/max(frac,1e-6)*(1-frac)
                progress(f'STATUS Parca {idx+1}/{len(starts)} | Adim {j+1}/{steps} | Kalan ~{round(remaining/60,1)} dk')
        return generator()
    original_tqdm=sampler_BABE2.tqdm; sampler_BABE2.tqdm=step_progress
    try:
        for idx,pos in enumerate(starts):
            actual=min(LENGTH,n-pos); old=vocal[pos:pos+actual]
            # Preserve very quiet or instrumental regions instead of inventing a voice.
            m=mono[pos:pos+actual].numpy(); vrms=float(np.sqrt(np.mean(old*old))); mrms=float(np.sqrt(np.mean(m*m)))
            if vrms<1e-4 or vrms<.025*max(mrms,1e-8):
                correction=np.zeros(actual,np.float32);skips+=1;progress(f'STATUS Parca {idx+1}/{len(starts)}: vokal yok, korundu')
            else:
                padded=np.pad(old,(0,LENGTH-actual),mode='reflect' if actual>1 else 'constant')
                v=torch.from_numpy(np.ascontiguousarray(padded)); x=test.apply_LTAS_init(v);dev=x.std()
                if not torch.isfinite(x).all() or float(dev)<1e-7: raise RuntimeError('Invalid LTAS initialization')
                y=(x/dev)[None].to(device);progress(f'STATUS Parca {idx+1}/{len(starts)} | Adim 0/{steps}')
                with open(os.devnull,'w') as sink,contextlib.redirect_stdout(sink):
                    pred,_=test.sampler.predict_blind_bwe(y,x_init=y.clone())
                new=(pred[0].detach().cpu()*dev).numpy()[:actual];del pred,y
                if not np.isfinite(new).all():raise RuntimeError('Nonfinite BABE-2 estimate')
                if actual>30:
                    lo=lambda z:sig.sosfiltfilt(lp,z)
                    gain=np.sqrt(np.mean(lo(old)**2)/max(np.mean(lo(new)**2),1e-12));new*=np.clip(gain,.25,4)
                    correction=new-old
                else:correction=np.zeros(actual,np.float32)
            w=np.ones(actual,np.float32)
            if idx:
                overlap=max(0,starts[idx-1]+LENGTH-pos);t=min(overlap,actual);w[:t]*=np.sin(np.linspace(0,np.pi/2,t,dtype=np.float32))**2
            elif pos>0:
                t=min(actual,round(.025*FS));w[:t]*=np.sin(np.linspace(0,np.pi/2,t,dtype=np.float32))**2
            if idx+1<len(starts):
                overlap=max(0,pos+actual-starts[idx+1]);t=min(overlap,actual)
                if t:w[-t:]*=np.cos(np.linspace(0,np.pi/2,t,dtype=np.float32))**2
            elif pos+actual<n:
                t=min(actual,round(.025*FS));w[-t:]*=np.cos(np.linspace(0,np.pi/2,t,dtype=np.float32))**2
            detail=sig.sosfiltfilt(hp,correction) if actual>30 else np.zeros(actual,np.float32)
            delta[pos:pos+actual]+=np.asarray(correction,dtype=np.float32)*w;delta_detail[pos:pos+actual]+=np.asarray(detail,dtype=np.float32)*w;weights[pos:pos+actual]+=w
            progress(f'PROGRESS {min(98,round(10+88*(idx+1)/len(starts)))}')
    finally:sampler_BABE2.tqdm=original_tqdm
    # Overlaps are normalized. The ~28 ms border of an exact 3 s preview is faded to Aalto.
    delta/=np.maximum(weights,1.0);delta_detail/=np.maximum(weights,1.0)
    def resample_delta(x):
        d=sig.resample_poly(x,160,147)[:nframes]
        return np.pad(d,(0,max(0,nframes-len(d))))
    full=resample_delta(delta);detail=resample_delta(delta_detail)
    for path,kind,strength in outputs:
        d=(detail if kind=='detail' else full)*strength*(.5 if kind=='half' else 1.)
        out=audio+d[:,None];peak=float(np.max(np.abs(out)))
        if not np.isfinite(out).all():raise RuntimeError('Nonfinite output')
        if peak>.999:out*=.999/peak
        sf.write(str(path),out,sr,subtype='PCM_16')
    report(f'STATUS Complete: {nframes} frames; {len(starts)} chunks; {skips} quiet; {time.monotonic()-started:.1f} s; {torch.cuda.max_memory_allocated()/1024**3:.2f} GiB')
    report('PROGRESS 100')
if __name__=='__main__':main()
