using System;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Travia.EditorTools
{
    /// <summary>Makes the phone app: an APK to install directly, or an AAB for Google Play.</summary>
    public static class Build
    {
        [MenuItem("Travia/Build phone app (APK)")] public static void Apk() => Make("Builds/Travia.apk", false);
        [MenuItem("Travia/Build store app (AAB)")] public static void Aab()
        {
            // The signing key stays outside the project. Its place and passwords come from the computer, never from the code.
            string E(string n) => Environment.GetEnvironmentVariable(n); string key = E("TRAVIA_KEYSTORE"); if (string.IsNullOrEmpty(key) || !File.Exists(key)) throw new BuildFailedException("Set TRAVIA_KEYSTORE, TRAVIA_KEYSTORE_PASS, TRAVIA_KEY and TRAVIA_KEY_PASS first");
            PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = E("TRAVIA_KEYSTORE_PASS"); PlayerSettings.Android.keyaliasName = E("TRAVIA_KEY"); PlayerSettings.Android.keyaliasPass = E("TRAVIA_KEY_PASS"); try { Make("Builds/Travia.aab", true); } finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; }
        }
        static void Make(string path, bool bundle)
        {
            Setup.Run(); Directory.CreateDirectory("Builds"); EditorUserBuildSettings.buildAppBundle = bundle; var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Setup.Scene }, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.CompressWithLz4HC }).summary;
            if (r.result != BuildResult.Succeeded) throw new BuildFailedException("Build " + r.result + ", " + r.totalErrors + " errors"); Debug.Log("[Build] " + path + " " + new FileInfo(path).Length / 1048576 + " MB in " + r.totalTime);
        }
    }

    /// <summary>Adds the vibration permission, the part that shares the score picture, and the small bell icon.</summary>
    public sealed class AndroidExtras : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string ns = "http://schemas.android.com/apk/res/android"; string f = Path.Combine(path, "src/main/AndroidManifest.xml"); var d = new XmlDocument(); d.Load(f); var root = d.DocumentElement; var app = (XmlElement)root.GetElementsByTagName("application")[0];
            void Add(XmlElement at, string tag, params (string, string)[] a) { foreach (XmlElement x in at.GetElementsByTagName(tag)) if (x.GetAttribute("name", ns) == a[0].Item2) return; var e = d.CreateElement(tag); foreach (var (k, v) in a) e.SetAttribute(k, ns, v); at.AppendChild(e); }
            Add(root, "uses-permission", ("name", "android.permission.VIBRATE")); Add(app, "provider", ("name", "com.myapk.travia.SharePicture"), ("authorities", Setup.PackageId + ".share"), ("exported", "false"), ("grantUriPermissions", "true"));
            // The game is offline, so it does not ask for the internet.
            foreach (var p in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" }) { var e = d.CreateElement("uses-permission"); e.SetAttribute("name", ns, p); e.SetAttribute("node", "http://schemas.android.com/tools", "remove"); XmlElement old = null; foreach (XmlElement x in root.GetElementsByTagName("uses-permission")) if (x.GetAttribute("name", ns) == p) old = x; if (old != null) root.RemoveChild(old); root.AppendChild(e); }
            d.Save(f); string icon = "Assets/Travia/Art/bell.png"; if (File.Exists(icon)) { string dir = Path.Combine(path, "src/main/res/drawable-nodpi"); Directory.CreateDirectory(dir); File.Copy(icon, Path.Combine(dir, "travia_small.png"), true); }
        }
    }
}
