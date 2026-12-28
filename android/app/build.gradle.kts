import java.util.Properties

plugins { id("com.android.application") }

// İmza bilgisi depoda durmaz: makam.imza özelliği anahtar.properties dosyasının yolunu verir.
val imza = (findProperty("makam.imza") as String?)?.let { yol -> Properties().apply { file(yol).inputStream().use { load(it) } } to file(yol).parentFile }

android {
    namespace = "com.ahmet.makamstudio"
    compileSdk = 34
    defaultConfig {
        applicationId = "com.ahmet.makamstudio"
        minSdk = 29
        targetSdk = 34
        versionCode = 1
        versionName = "1.0"
    }
    signingConfigs {
        if (imza != null) create("yayin") {
            storeFile = File(imza.second, imza.first.getProperty("dosya"))
            storePassword = imza.first.getProperty("parola")
            keyAlias = imza.first.getProperty("ad")
            keyPassword = imza.first.getProperty("parola")
        }
    }
    buildTypes { release { isMinifyEnabled = false; signingConfig = signingConfigs.findByName("yayin") } }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    lint { checkReleaseBuilds = false }
}

// Uygulamanın arayüzü web sürümüyle aynıdır; docs klasörü derlemede APK'ya kopyalanır.
abstract class SiteKopyala : DefaultTask() {
    @get:InputDirectory abstract val kaynak: DirectoryProperty
    @get:OutputDirectory abstract val hedef: DirectoryProperty
    @TaskAction fun kopyala() { kaynak.get().asFile.copyRecursively(File(hedef.get().asFile.apply { deleteRecursively() }, "site"), true) }
}
val site = tasks.register<SiteKopyala>("siteKopyala") { kaynak.set(rootProject.layout.projectDirectory.dir("../docs")) }
androidComponents { onVariants { it.sources.assets?.addGeneratedSourceDirectory(site, SiteKopyala::hedef) } }
