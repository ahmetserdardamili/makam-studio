using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using SesStudio;
class GenerateLogo {
 static void Main(string[] args){
  string folder=args[0];Directory.CreateDirectory(folder);
  var sizes=new[]{16,20,24,32,40,48,64,96,128,256};var chunks=new List<byte[]>();
  foreach(int size in sizes)using(var b=BrandMark.Render(size)){
   if(size==256)b.Save(Path.Combine(folder,"MakamStudio.png"),ImageFormat.Png);
   // Smaller icon frames are standard 32-bit DIBs for compatibility.
   if(size<=48){using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){int mask=((size+31)/32)*4;w.Write(40);w.Write(size);w.Write(size*2);w.Write((short)1);w.Write((short)32);w.Write(0);w.Write(size*size*4+mask*size);w.Write(0);w.Write(0);w.Write(0);w.Write(0);for(int y=size-1;y>=0;y--)for(int x=0;x<size;x++){var c=b.GetPixel(x,y);w.Write(c.B);w.Write(c.G);w.Write(c.R);w.Write(c.A);}for(int y=size-1;y>=0;y--){var line=new byte[mask];for(int x=0;x<size;x++)if(b.GetPixel(x,y).A==0)line[x/8]|=(byte)(1<<(7-x%8));w.Write(line);}chunks.Add(m.ToArray());}}
   else using(var m=new MemoryStream()){b.Save(m,ImageFormat.Png);chunks.Add(m.ToArray());}
  }
  using(var w=new BinaryWriter(File.Create(Path.Combine(folder,"MakamStudio.ico")))){
   w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(chunks[i].Length);w.Write(offset);offset+=chunks[i].Length;}
   foreach(var b in chunks)w.Write(b);
  }
 }
}
