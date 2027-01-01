using System; using System.IO; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons.EditorTools
{
    public class ArtImport : AssetPostprocessor
    {
        void OnPreprocessAudio() { var a = (AudioImporter)assetImporter; string n = System.IO.Path.GetFileName(assetPath); var s = a.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .6f; s.loadType = n.StartsWith("music") || n.StartsWith("amb") ? AudioClipLoadType.Streaming : n.StartsWith("loop") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; a.defaultSampleSettings = s; }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/SandBarons/Resources/Tex/")) return; var t = (TextureImporter)assetImporter; t.mipmapEnabled = true; t.anisoLevel = 8; t.wrapMode = TextureWrapMode.Repeat; t.maxTextureSize = 2048;
            if (assetPath.EndsWith("_nor.jpg")) t.textureType = TextureImporterType.NormalMap; else if (assetPath.EndsWith("_rough.jpg")) t.sRGBTexture = false; else if (assetPath.EndsWith("sky.hdr")) { t.mipmapEnabled = false; t.maxTextureSize = 4096; t.npotScale = TextureImporterNPOTScale.None; }
        }
    }
    public static class BuildScript
    {
        const string ScenePath = "Assets/SandBarons/Scenes/Main.unity"; static string Arg(string n, string d = null) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return d; }
        public static void Prepare(string version)
        {
            PlayerSettings.companyName = "polemarxos"; PlayerSettings.productName = "Sand Barons"; if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore });
            // the picture with the title for big sizes, the close-up without it for small ones
            Texture2D Pic(string n) { string p = "Assets/SandBarons/Icon/" + n + ".png"; var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null) { Debug.LogError("icon missing: " + p); return null; } ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter; ti.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            Texture2D big = Pic("AppIcon"), small = Pic("AppIconSmall"); var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application); var pics = new Texture2D[sizes.Length]; for (int q = 0; q < sizes.Length; q++) pics[q] = sizes[q] >= 100 ? big : small; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, pics, IconKind.Application); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { big }, IconKind.Any); Debug.Log("[SandBarons] icon sizes " + string.Join(",", sizes));
            Directory.CreateDirectory("Assets/SandBarons/Resources/Mats"); const string mp = "Assets/SandBarons/Resources/Mats/Machine.mat"; AssetDatabase.DeleteAsset(mp); var m = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/SandBarons/Resources/Shaders/Machine.shader")) { enableInstancing = true }; AssetDatabase.CreateAsset(m, mp); const string sp = "Assets/SandBarons/Resources/Mats/Stream.mat"; AssetDatabase.DeleteAsset(sp); AssetDatabase.CreateAsset(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/SandBarons/Resources/Shaders/Stream.shader")) { enableInstancing = true }, sp);
            // a shader that no material of the project uses with instancing would lose that part in the build
            foreach (var sn in new[] { "Leaf", "Fur" }) { string lp = "Assets/SandBarons/Resources/Mats/" + sn + ".mat"; AssetDatabase.DeleteAsset(lp); AssetDatabase.CreateAsset(new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/SandBarons/Resources/Shaders/" + sn + ".shader")) { enableInstancing = true }, lp); }
            foreach (var sf in Directory.GetFiles("Assets/SandBarons/Resources/Shaders", "*.shader")) if (ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(sf.Replace('\\', '/')))) throw new System.Exception("broken shader: " + sf);
            // the scene has fog on, so its shader variants are kept in the build
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)); var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .002f; EditorSceneManager.SaveScene(sc, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }; AssetDatabase.SaveAssets();
        }
        public static void BuildCI()
        {
            string path = Arg("-customBuildPath", "build/SandBarons.exe"), tn = Arg("-buildTarget", "StandaloneWindows64"); var t = (BuildTarget)Enum.Parse(typeof(BuildTarget), tn); if (t == BuildTarget.StandaloneLinux64 && path.EndsWith(".exe")) path = path.Substring(0, path.Length - 4) + ".x86_64"; Prepare(Arg("-buildVersion", "0.1.0"));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = t }); Debug.Log($"[SandBarons] build {r.summary.result}, {r.summary.totalErrors} errors"); if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
