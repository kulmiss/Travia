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
    /// <summary>What all robots share: starting the app with an empty save, pressing buttons, taking pictures.</summary>
    public abstract class Robot
    {
        protected App _app; protected RenderTexture _cam, _ui; protected string _save; protected int W = 780, H = 1688;
        [UnitySetUp] public IEnumerator Open()
        {
            _save = Path.Combine(Application.temporaryCachePath, "tour.json"); foreach (var f in new[] { _save, _save + ".new", _save + ".bak" }) File.Delete(f); App.SaveFile = _save; App.Clock = () => new DateTime(2026, 12, 23, 10, 0, 0); UnityEngine.Random.InitState(4); yield return StartApp();
        }
        protected IEnumerator StartApp()
        {
            _ui = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); _cam = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var panel = Resources.Load<PanelSettings>("Ui/Panel"); Assert.IsNotNull(panel, "Run Travia > Set up project first"); panel.targetTexture = _ui; panel.clearColor = true; panel.colorClearValue = Color.clear;
            _app = new GameObject("Travia").AddComponent<App>(); _app.World.Cam.targetTexture = _cam; for (int i = 0; i < 5; i++) yield return null;
        }
        [TearDown] public void CloseApp() { UnityEngine.Object.DestroyImmediate(_app.gameObject); var p = Resources.Load<PanelSettings>("Ui/Panel"); p.targetTexture = null; p.clearColor = false; App.SaveFile = null; App.Clock = () => DateTime.Now; }

        protected IEnumerator Wait(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        protected IEnumerator Shot(string name, float after = .9f)
        {
            yield return Wait(after); _app.World.Cam.Render(); Debug.Log("[Tour] " + name + " " + UnityEngine.Object.FindObjectsByType<MeshRenderer>().Where(r => r.enabled && r.isVisible).Sum(r => (long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3) / 1000 + " thousand triangles"); yield return null; var a = Read(_cam); var b = Read(_ui); for (int i = 0; i < a.Length; i++) { Color x = ((Color)a[i]).linear, y = ((Color)b[i]).linear; float k = 1 - b[i].a / 255f; a[i] = new Color(x.r * k + y.r, x.g * k + y.g, x.b * k + y.b, 1).gamma; }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.SetPixels32(a); Directory.CreateDirectory("Builds/Shots"); File.WriteAllBytes("Builds/Shots/" + name + ".png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        }
        protected Color32[] Read(RenderTexture r) { var was = RenderTexture.active; RenderTexture.active = r; var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = was; var c = t.GetPixels32(); UnityEngine.Object.DestroyImmediate(t); return c; }

        protected VisualElement Root => _app.Doc.rootVisualElement;
        protected void Press(Button b) { Assert.IsTrue(b.enabledInHierarchy, "This button is off"); using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); } }
        protected void Press(string text) { var b = Root.Query<Button>().ToList().LastOrDefault(x => x.Query<Label>().ToList().Any(l => l.text == text)); Assert.IsNotNull(b, "No button '" + text + "' on " + _app.Screens.Now); Press(b); }
        protected IEnumerator Answer(bool right) { var s = _app.Screens.S; int i = right ? s.RightIndex : (s.RightIndex + 1) % s.Shown.Length; Press(Root.Query<Button>(null, "ans").ToList()[i]); yield return null; Assert.AreEqual(right, s.Log[s.Log.Count - 1]); }
        protected string Now => _app.Screens.Now;
    }
}
