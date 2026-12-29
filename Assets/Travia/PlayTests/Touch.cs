using System.Collections;
using System.Linq;
using NUnit.Framework;
using Travia.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Travia.PlayTests
{
    /// <summary>Real touches at a place on the screen, the back button, and what stays in memory after long play.</summary>
    public sealed class Touch : Robot
    {
        Event At(EventType t, Vector2 p, Vector2 d = default) => new Event { type = t, mousePosition = p, delta = d, button = 0, clickCount = 1 };
        void Down(Vector2 p) { using (var e = PointerDownEvent.GetPooled(At(EventType.MouseDown, p))) Root.panel.visualTree.SendEvent(e); }
        void Move(Vector2 p, Vector2 d) { using (var e = PointerMoveEvent.GetPooled(At(EventType.MouseDrag, p, d))) Root.panel.visualTree.SendEvent(e); }
        void Up(Vector2 p) { using (var e = PointerUpEvent.GetPooled(At(EventType.MouseUp, p))) Root.panel.visualTree.SendEvent(e); }
        IEnumerator Tap(Vector2 p) { Down(p); yield return null; Up(p); yield return null; }
        Vector2 Middle(string text) => Root.Query<Button>().ToList().Last(b => b.Query<Label>().ToList().Any(l => l.text == text)).worldBound.center;
        void Begin() { _app.P.D.started = true; _app.P.D.coins = 1000; _app.Screens.Map(); }

        [UnityTest] public IEnumerator AFastDoubleTapPressesOnlyOnce()
        {
            Begin(); yield return Wait(.5f); _app.Screens.Endless(); yield return Wait(.8f); var at = Middle(Words.T("common.play")); Down(at); yield return null; Up(at); Assert.AreEqual("quiz", Now); var s = _app.Screens.S; int coins = _app.P.D.coins;
            foreach (var b in Root.Query<Button>().ToList().Where(b => b.enabledInHierarchy)) { Down(b.worldBound.center); Up(b.worldBound.center); } yield return null; foreach (var b in Root.Query<Button>().ToList().Where(b => b.enabledInHierarchy)) { Down(b.worldBound.center); Up(b.worldBound.center); }
            Assert.AreEqual("quiz", Now); Assert.IsFalse(s.Locked, "The second tap answered the question"); Assert.AreEqual(coins, _app.P.D.coins, "The second tap bought a helper"); Assert.IsFalse(_app.Screens.HasSheet);
            yield return Wait(.8f); yield return Tap(Root.Query<Button>(null, "ans").ToList()[s.RightIndex].worldBound.center); Assert.IsTrue(s.Locked, "A normal tap must work"); Assert.AreEqual(1, s.Score);
        }

        [UnityTest] public IEnumerator AFastDoubleTapDoesNotGoThroughACard()
        {
            Begin(); yield return Wait(.5f); yield return Tap(Middle(Words.T("common.level", 1))); Assert.IsTrue(_app.Screens.HasSheet); yield return Tap(Middle(Words.T("common.play"))); Assert.AreEqual("map", Now, "The second tap started the level"); Assert.IsTrue(_app.Screens.HasSheet);
            _app.Screens.Play(Mode.Daily); yield return Wait(.5f); var s = _app.Screens.S; yield return Tap(Root.Query<Button>(null, "ans").ToList()[s.RightIndex].worldBound.center); Assert.IsTrue(s.Locked); yield return Tap(Middle(Words.T("common.continue"))); Assert.AreEqual(0, s.Index, "The second tap skipped the result"); yield return Wait(.5f); yield return Tap(Middle(Words.T("common.continue"))); Assert.AreEqual(1, s.Index);
        }

        [UnityTest] public IEnumerator TheMapFollowsTheFinger()
        {
            Begin(); yield return Wait(.6f); var w = _app.World; int from = w.At; var p = Root.worldBound.center; Down(p); for (int i = 0; i < 12; i++) { p.y += 25; Move(p, new Vector2(0, 25)); yield return null; } Up(p); yield return null; Assert.Greater(w.At, from, "Dragging down shows later levels"); Assert.AreEqual("map", Now); Assert.IsFalse(_app.Screens.HasSheet, "Dragging must not open a level");
            // Lift the finger only after holding still: the map stays where it is.
            yield return Wait(1.5f); p = Root.worldBound.center; Down(p); for (int i = 0; i < 4; i++) { p.y += 20; Move(p, new Vector2(0, 20)); yield return null; } yield return Wait(.3f); int held = w.At; Up(p); yield return Wait(.8f); Assert.AreEqual(held, w.At);
            // A touch that the phone takes away must not block the next one.
            Down(p); yield return null; using (var e = PointerCancelEvent.GetPooled(At(EventType.MouseUp, p))) Root.panel.visualTree.SendEvent(e); yield return null; int before = w.At; p = Root.worldBound.center; Down(p); for (int i = 0; i < 12; i++) { p.y -= 25; Move(p, new Vector2(0, -25)); yield return null; } Up(p); yield return null; Assert.Less(w.At, before, "The map is stuck after a cancelled touch");
        }

        [UnityTest] public IEnumerator TheFirstBackPressCounts()
        {
            Begin(); yield return Wait(.4f); _app.Screens.Shop(); yield return null; var was = InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var game = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var k = InputSystem.AddDevice<Keyboard>();
            try
            {
                // The back gesture: down and up arrive together, from a device that was silent until now.
                InputSystem.QueueStateEvent(k, new KeyboardState(Key.Escape)); InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null; Assert.AreEqual("map", Now, "The first back press was lost");
                _app.Screens.Play(Mode.Level, 0); yield return Wait(.4f); InputSystem.QueueStateEvent(k, new KeyboardState(Key.Escape)); yield return null; yield return null; yield return null; Assert.IsTrue(_app.Screens.HasSheet, "Back asks before leaving a quiz, and holding it does not close the question again");
                InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null;
                float left = _app.Screens.S.Left; yield return Wait(.6f); Assert.AreEqual(left, _app.Screens.S.Left, "The clock must stand still"); Assert.AreEqual(1f, Root.Q(null, "veil").resolvedStyle.backgroundColor.a, "The question must be hidden while the clock stands still");
            }
            finally { InputSystem.settings.backgroundBehavior = was; InputSystem.settings.editorInputBehaviorInPlayMode = game; InputSystem.RemoveDevice(k); }
        }

        [UnityTest] public IEnumerator TheFirstPictureOfAScreenIsRight()
        {
            Begin(); yield return Wait(.5f); var c = _app.World.Cam; (Vector3, float, Matrix4x4) Look() => (c.transform.position, c.fieldOfView, c.projectionMatrix); var map = Look(); _app.Screens.Shop(); yield return Wait(1.5f); var shop = Look(); Assert.AreNotEqual(map.Item1, shop.Item1);
            _app.Screens.Map(); Assert.AreEqual(map, Look(), "The map starts with the camera of the last screen"); Assert.IsNotEmpty(Root.Query<Label>().ToList().First(l => l.parent.ClassListContains("region")).text); yield return null; Assert.AreEqual(map, Look());
        }

        static int Count<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
        [UnityTest, Timeout(300000)] public IEnumerator LongPlayDoesNotFillTheMemory()
        {
            Begin(); var d = _app.P.D; var sc = _app.Screens; d.level = 29; while (d.stars.Count < 29) d.stars.Add(2); d.own.AddRange(Progress.Outfits.Select(o => o.Id)); var shows = Pictures.Names().Append("medal").ToArray();
            var old = new System.Collections.Generic.List<System.WeakReference>(); IEnumerator Round(int i)
            {
                sc.Map(); yield return null; foreach (var s in shows) { _app.World.ShowStage(new StageView { Focus = .4f, Size = .3f, Region = i % 4, Show = s }); yield return null; }
                foreach (var o in Progress.Outfits) { _app.World.Camel.Dress(o.Id); yield return null; } foreach (var m in new[] { Mode.Rush, Mode.Endless, Mode.Level }) { sc.Play(m, i); for (int q = 0; q < 10 && Now == "quiz"; q++) { yield return Answer(true); if (m == Mode.Rush) break; Press(Words.T("common.continue")); yield return null; } }
                foreach (var open in new System.Action[] { sc.Shop, sc.Badges, sc.Profile }) { open(); old.Add(new System.WeakReference(Root.Q(null, "ui").Children().Last())); yield return null; } sc.Options(sc.Map); yield return null; yield return null;
            }
            (int o, int m, int g, int t) Now4() => (Count<GameObject>(), Count<Material>(), Count<Mesh>(), Count<Texture>()); for (int i = 0; i < 3; i++) yield return Round(i); System.GC.Collect(); var a = Now4(); long ram = System.GC.GetTotalMemory(true); for (int i = 0; i < 20; i++) yield return Round(i % 29); var b = Now4(); long ram2 = System.GC.GetTotalMemory(true);
            Debug.Log("[Memory] before " + a + " " + ram / 1024 + " KB, after 20 more rounds " + b + " " + ram2 / 1024 + " KB"); Assert.LessOrEqual(b.o, a.o + 5, "Objects are left over"); Assert.LessOrEqual(b.m, a.m + 5, "Materials are left over"); Assert.LessOrEqual(b.g, a.g + 5, "Meshes are left over"); Assert.LessOrEqual(b.t, a.t + 5, "Textures are left over"); Assert.LessOrEqual(old.Count(o => o.IsAlive), 4, "Old screens are never freed"); // the reserves of UI Toolkit grow at first and level off, so the number of bytes says little
        }
    }
}
