using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Travia.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Travia.PlayTests
{
    /// <summary>A robot plays the real app from the first start, presses the real buttons and saves pictures in Builds/Shots.</summary>
    public sealed class Tour
    {
        App _app; RenderTexture _cam, _ui; string _save; const int W = 780, H = 1688;
        [UnitySetUp] public IEnumerator Open()
        {
            _save = Path.Combine(Application.temporaryCachePath, "tour.json"); foreach (var f in new[] { _save, _save + ".bak" }) File.Delete(f); App.SaveFile = _save; App.Clock = () => new DateTime(2026, 12, 23, 10, 0, 0); UnityEngine.Random.InitState(4); yield return StartApp();
        }
        IEnumerator StartApp()
        {
            _ui = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); _cam = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var panel = Resources.Load<PanelSettings>("Ui/Panel"); Assert.IsNotNull(panel, "Run Travia > Set up project first"); panel.targetTexture = _ui; panel.clearColor = true; panel.colorClearValue = Color.clear;
            _app = new GameObject("Travia").AddComponent<App>(); _app.World.Cam.targetTexture = _cam; for (int i = 0; i < 5; i++) yield return null;
        }
        [TearDown] public void CloseApp() { UnityEngine.Object.DestroyImmediate(_app.gameObject); var p = Resources.Load<PanelSettings>("Ui/Panel"); p.targetTexture = null; p.clearColor = false; App.SaveFile = null; App.Clock = () => DateTime.Now; }

        IEnumerator Wait(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Shot(string name, float after = .9f)
        {
            yield return Wait(after); _app.World.Cam.Render(); Debug.Log("[Tour] " + name + " " + UnityEngine.Object.FindObjectsByType<MeshRenderer>().Where(r => r.enabled && r.isVisible).Sum(r => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3) / 1000 + " thousand triangles"); yield return null; var a = Read(_cam); var b = Read(_ui); for (int i = 0; i < a.Length; i++) { Color x = ((Color)a[i]).linear, y = ((Color)b[i]).linear; float k = 1 - b[i].a / 255f; a[i] = new Color(x.r * k + y.r, x.g * k + y.g, x.b * k + y.b, 1).gamma; }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.SetPixels32(a); Directory.CreateDirectory("Builds/Shots"); File.WriteAllBytes("Builds/Shots/" + name + ".png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        }
        static Color32[] Read(RenderTexture r) { var was = RenderTexture.active; RenderTexture.active = r; var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = was; var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c; }

        VisualElement Root => _app.Doc.rootVisualElement;
        void Press(Button b) { Assert.IsTrue(b.enabledInHierarchy, "This button is off"); using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); } }
        void Press(string text) { var b = Root.Query<Button>().ToList().LastOrDefault(x => x.Query<Label>().ToList().Any(l => l.text == text)); Assert.IsNotNull(b, "No button '" + text + "' on " + _app.Screens.Now); Press(b); }
        IEnumerator Answer(bool right) { var s = _app.Screens.S; int i = right ? s.RightIndex : (s.RightIndex + 1) % s.Shown.Length; Press(Root.Query<Button>(null, "ans").ToList()[i]); yield return null; Assert.AreEqual(right, s.Log[s.Log.Count - 1]); }
        string Now => _app.Screens.Now;

        /// <summary>Takes the picture for the app icon. Run by name only; the picture is put in Assets/Travia/Art by tools/art/icons.py.</summary>
        [UnityTest, Explicit] public IEnumerator PictureForTheIcon()
        {
            Press(Words.T("splash.start")); yield return Wait(3.2f); var w = _app.World; var cam = w.Cam; var was = _cam; _cam = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; Directory.CreateDirectory("Builds/Shots");
            var head = w.Camel.Root.position + new Vector3(-.25f, 2.42f, 0) * w.Camel.Root.lossyScale.y;
            for (int i = 0; i < 2; i++) { yield return null; var at = cam.transform.position; var turn = cam.transform.rotation; var lens = cam.projectionMatrix; cam.targetTexture = _cam; cam.aspect = 1; cam.ResetProjectionMatrix(); cam.fieldOfView = 22 + i * 3; cam.transform.position = head + new Vector3(0, -1.1f, -6); cam.transform.LookAt(head); cam.Render(); RenderTexture.active = _cam; var t = new Texture2D(1024, 1024, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); RenderTexture.active = null; File.WriteAllBytes("Builds/Shots/icon-" + i + ".png", t.EncodeToPNG()); cam.targetTexture = was; cam.ResetAspect(); cam.transform.SetPositionAndRotation(at, turn); cam.projectionMatrix = lens; yield return null; }
        }

        [UnityTest, Timeout(300000)] public IEnumerator TheWholeAppCanBePlayed()
        {
            var sc = _app.Screens; var d = _app.P.D; Assert.AreEqual("splash", Now); yield return Shot("01-splash"); Press(Words.T("splash.start")); yield return Shot("02-hello"); Press(Words.T("guide.start"));
            for (int i = 0; i < 3; i++) { Assert.AreEqual("quiz", Now); yield return Answer(true); Press(Words.T("common.continue")); yield return null; }
            Assert.AreEqual("name", Now); Root.Q<TextField>().value = "Hodan"; yield return Shot("03-name", 1.5f); Press(Words.T("name.start")); yield return null; Assert.AreEqual("map", Now); Assert.AreEqual("Hodan", d.name); Assert.IsTrue(File.Exists(_save)); yield return Shot("04-map-start");
            // the first level, with one mistake and all helpers
            d.coins = 300; Press(Words.T("common.level", 1)); yield return Shot("05-level"); Press(Words.T("common.play")); yield return Shot("06-quiz", 1.5f); while (sc.S.Now.TrueFalse) { yield return Answer(true); Press(Words.T("common.continue")); yield return null; }
            Press(Words.T("quiz.half")); yield return null; Assert.AreEqual(2, Root.Query<Button>(null, "gone").ToList().Count); Press(Words.T("quiz.time")); yield return Shot("07-helpers"); yield return Answer(true); yield return Shot("08-right", .35f); Press(Words.T("common.continue")); yield return null; yield return Answer(false); yield return Shot("09-wrong", .6f); Assert.AreEqual(2, sc.S.Hearts); Press(Words.T("common.continue")); yield return null; Press(Words.T("quiz.skip")); yield return null;
            while (Now == "quiz") { yield return Answer(true); Press(Words.T("common.continue")); yield return null; } Assert.AreEqual("done", Now); Assert.AreEqual(1, d.level); Assert.AreEqual(2, d.stars[0]); yield return Shot("10-done", 1.3f); Press(Words.T("done.share")); yield return Shot("11-share"); sc.Back(); yield return null; Assert.AreEqual("badge", Now); yield return Shot("12-badge"); Press(Words.T("common.okay")); yield return Shot("13-walk", 1); yield return Wait(1.6f);
            // losing a level
            sc.Play(Mode.Level, 1); yield return null; for (int i = 0; i < 3; i++) { yield return Answer(false); Press(Words.T("common.continue")); yield return null; } Assert.AreEqual("over", Now); Assert.AreEqual(1, d.level); yield return Shot("14-over"); Press(Words.T("common.tomap")); yield return null;
            // the other modes
            Press(Words.T("daily.short")); yield return Shot("15-daily", 1.5f); Press(Words.T("common.play")); yield return null; while (Now == "quiz") { yield return Answer(true); Press(Words.T("common.continue")); yield return null; } Assert.AreEqual("tally", Now); Assert.AreEqual(1, d.streak); yield return Shot("16-daily-done"); Press(Words.T("common.tomap")); yield return null; while (Now == "badge") { Press(Words.T("common.okay")); yield return null; }
            Press(Words.T("endless.short")); yield return Shot("17-endless", 1.5f); Press(Words.T("common.play")); yield return null; yield return Answer(true); Press(Words.T("common.continue")); yield return null; for (int i = 0; i < 3; i++) { yield return Answer(false); Press(Words.T("common.continue")); yield return null; } Assert.AreEqual("tally", Now); Assert.AreEqual(1, d.bestEndless); Press(Words.T("common.tomap")); yield return null; while (Now == "badge") { Press(Words.T("common.okay")); yield return null; }
            Press(Words.T("rush.short")); yield return Shot("18-rush", 1.5f); Press(Words.T("common.play")); yield return null; for (int i = 0; i < 3; i++) { int n = sc.S.Index; yield return Answer(true); while (sc.S.Index == n) yield return null; } yield return Shot("19-rush-play", .3f); sc.S.Tick(sc.S.Left - .3f); while (Now == "quiz") yield return null; Assert.AreEqual(3, d.bestRush); yield return Shot("20-rush-done"); Press(Words.T("common.tomap")); yield return null; while (Now == "badge") { Press(Words.T("common.okay")); yield return null; }
            // shop, badges, profile, options
            d.coins = 1000; sc.Shop(); yield return Shot("21-shop"); Press(Words.T("outfit.crown")); yield return null; Assert.AreEqual("none", d.outfit); Press(Words.T("shop.buy", 800)); yield return Shot("22-shop-crown", 1.6f); Assert.AreEqual("crown", d.outfit); Assert.AreEqual(200, d.coins); foreach (var o in new[] { "koofi", "cap", "shades", "space" }) { Press(Words.T("outfit." + o)); yield return Shot("23-outfit-" + o, 1.5f); }
            sc.Badges(); yield return Shot("24-badges"); Press(Words.T("badge.right100")); yield return Shot("25-badge-card"); sc.Back(); Assert.IsFalse(sc.HasSheet); sc.Profile(); yield return Shot("26-profile"); sc.Options(sc.Map); yield return Shot("27-options"); Press(Words.T("options.music")); yield return null; Assert.IsFalse(d.music); sc.Back(); yield return null; Assert.AreEqual("map", Now);
            // progress is still there after closing the app
            _app.Save(); int coins = d.coins; UnityEngine.Object.DestroyImmediate(_app.gameObject); yield return null; yield return StartApp(); Assert.AreEqual("map", Now); Assert.AreEqual(coins, _app.P.D.coins); Assert.AreEqual("crown", _app.P.D.outfit); Assert.IsFalse(_app.P.D.music);
        }

        [UnityTest, Timeout(200000)] public IEnumerator EveryRegionAndPictureLooksRight()
        {
            var d = _app.P.D; d.started = true; d.name = "Hodan"; d.coins = 340; d.streak = 6; foreach (int l in new[] { 4, 11, 18, 25 }) { d.level = l; d.stars.Clear(); for (int i = 0; i < l; i++) d.stars.Add(1 + i % 3); _app.Screens.Map(); _app.World.ScrollTo(l); yield return Shot("30-map-" + (l + 1)); }
            foreach (var n in Pictures.Names().OrderBy(x => x)) { int region = n.Length % 4; _app.World.ShowStage(new StageView { Focus = .3f, Size = .29f, Region = region, Show = n }); yield return Shot("40-" + n, .15f); }
        }
    }
}
