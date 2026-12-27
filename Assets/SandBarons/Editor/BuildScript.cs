using System; using System.IO; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons.EditorTools
{
    public class ArtImport : AssetPostprocessor
    {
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
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/SandBarons/Icon/AppIcon.png"); if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            Directory.CreateDirectory("Assets/SandBarons/Resources/Mats"); const string mp = "Assets/SandBarons/Resources/Mats/Machine.mat"; AssetDatabase.DeleteAsset(mp); var m = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/SandBarons/Resources/Shaders/Machine.shader")) { enableInstancing = true }; AssetDatabase.CreateAsset(m, mp);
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
