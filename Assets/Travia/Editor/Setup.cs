using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Travia.EditorTools
{
    /// <summary>Makes the settings that Unity has to write itself. Safe to run again. Menu: Travia > Set up project.</summary>
    public static class Setup
    {
        public const string Scene = "Assets/Travia/Main.unity", PackageId = "com.myapk.travia"; const string Cfg = "Assets/Travia/Settings";

        [MenuItem("Travia/Set up project")] public static void Run()
        {
            Directory.CreateDirectory(Cfg); AssetDatabase.Refresh(); Graphics(); Panel(); Import(); Player(); Unity.Notifications.NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = true; if (!File.Exists(Scene)) EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; AssetDatabase.SaveAssets(); Debug.Log("[Setup] Done");
        }
        static void Graphics()
        {
            string rp = Cfg + "/Renderer.asset", pp = Cfg + "/Pipeline.asset"; var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp); if (r == null) { r = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(r, rp); }
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp); if (a == null) { a = UniversalRenderPipelineAsset.Create(r); AssetDatabase.CreateAsset(a, pp); }
            a.supportsHDR = false; a.shadowDistance = 28; a.shadowCascadeCount = 1; a.msaaSampleCount = 4; a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false; Set(a, "m_SoftShadowsSupported", true); Set(a, "m_AdditionalLightsRenderingMode", 0); Set(a, "m_MainLightShadowmapResolution", 2048); EditorUtility.SetDirty(a);
            GraphicsSettings.defaultRenderPipeline = a; int now = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = a; } QualitySettings.SetQualityLevel(now, false);
        }
        static void Set(Object o, string field, object v) { var s = new SerializedObject(o); var p = s.FindProperty(field); if (p == null) { Debug.LogWarning("[Setup] No field " + field); return; } if (v is bool b) p.boolValue = b; else p.intValue = (int)v; s.ApplyModifiedPropertiesWithoutUndo(); }
        static void Panel()
        {
            const string path = "Assets/Travia/Resources/Ui/Panel.asset"; var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (p == null) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Travia/Resources/Ui/Theme.tss"); if (p.themeStyleSheet == null) throw new BuildFailedException("Theme.tss did not load"); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(390, 800); p.screenMatchMode = PanelScreenMatchMode.Expand; p.targetTexture = null; EditorUtility.SetDirty(p);
        }
        static void Import()
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Travia/Resources/Audio" })) { if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is AudioImporter a)) continue; bool tune = a.assetPath.Contains("/music"); var d = a.defaultSampleSettings; var want = tune ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; if (d.loadType == want) continue; d.loadType = want; d.compressionFormat = tune ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; if (tune) d.quality = .6f; a.defaultSampleSettings = d; a.SaveAndReimport(); }
            Picture("Assets/Travia/Resources/Models/numbers.png", true); foreach (var n in new[] { "icon", "icon_fg", "icon_bg", "icon_mono", "bell" }) Picture("Assets/Travia/Art/" + n + ".png", false);
        }
        static void Picture(string path, bool mips) { if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) return; if (t.npotScale == TextureImporterNPOTScale.None && t.mipmapEnabled == mips && t.isReadable == !mips) return; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = mips; t.isReadable = !mips; t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = true; t.anisoLevel = 4; t.textureCompression = TextureImporterCompression.Uncompressed; t.SaveAndReimport(); }
        static void Player()
        {
            var and = NamedBuildTarget.Android; PlayerSettings.companyName = "MyAPK"; PlayerSettings.productName = "Travia"; PlayerSettings.SetApplicationIdentifier(and, PackageId); if (PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1") PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.Android.predictiveBackSupport = false; /* otherwise the back button does not reach the game on Android 16 */ PlayerSettings.SetScriptingBackend(and, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(and, ManagedStrippingLevel.Low); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; PlayerSettings.SplashScreen.backgroundColor = new Color32(28, 127, 224, 255);
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); if (all.Length > 0) { var s = new SerializedObject(all[0]); var p = s.FindProperty("activeInputHandler"); if (p != null && p.intValue != 1) { p.intValue = 1; s.ApplyModifiedPropertiesWithoutUndo(); } }
            Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Travia/Art/" + n + ".png"); if (Tex("icon") == null) return; PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Tex("icon") }, IconKind.Any);
            foreach (var k in PlayerSettings.GetSupportedIconKinds(and)) { if (!k.ToString().Contains("Adaptive")) continue; var icons = PlayerSettings.GetPlatformIcons(and, k); foreach (var i in icons) { if (i.maxLayerCount > 2) i.SetTextures(Tex("icon_bg"), Tex("icon_fg"), Tex("icon_mono")); else i.SetTextures(Tex("icon_bg"), Tex("icon_fg")); } PlayerSettings.SetPlatformIcons(and, k, icons); }
        }
    }
}
