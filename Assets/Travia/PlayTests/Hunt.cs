using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Travia.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Travia.PlayTests
{
    /// <summary>Robots that look for bugs: one presses anything it finds, one looks for text that does not fit on small and large screens.</summary>
    public sealed class Hunt : Robot
    {
        readonly List<string> _found = new List<string>(); void Listen(string text, string stack, LogType type) { if (type != LogType.Log && !_found.Contains(text)) _found.Add(text); }
        [SetUp] public void Fresh() => _found.Clear(); [TearDown] public void Quiet() => Application.logMessageReceived -= Listen;
        List<Button> Buttons() { var over = _app.Screens.HasSheet; return Root.Query<Button>().ToList().Where(b => b.enabledInHierarchy && b.pickingMode == PickingMode.Position && b.resolvedStyle.display != DisplayStyle.None && (!over || b.GetFirstAncestorWithClass("veil") != null)).ToList(); }

        [UnityTest, Timeout(200000)] public IEnumerator PressingAnythingNeverBreaksTheApp([Values(1, 2, 3)] int seed)
        {
            var r = new System.Random(seed); Application.logMessageReceived += Listen; var day = new DateTime(2026, 12, 23, 23, 50, 0); App.Clock = () => day; var d = _app.P.D; var seen = new HashSet<string>(); if (seed > 1) { d.started = true; d.level = seed == 2 ? 29 : 7; d.coins = 3000; while (d.stars.Count < d.level) d.stars.Add(r.Next(1, 4)); _app.Screens.Map(); }
            float end = Time.realtimeSinceStartup + 22; int steps = 0; while (Time.realtimeSinceStartup < end)
            {
                steps++; var sc = _app.Screens; seen.Add(Now); int k = r.Next(100); string before = Now;
                if (k < 4) sc.Back(); else if (k < 6) { day = day.AddHours(r.Next(1, 40)); _app.SendMessage("OnApplicationPause", true); _app.SendMessage("OnApplicationPause", false); } else if (k < 10 && Now == "quiz") sc.S.Tick(Mathf.Min((float)r.NextDouble() * 25, sc.S.Left - .01f)); else if (k < 12) { _app.World.Pull((float)r.NextDouble() - .5f, (float)r.NextDouble() - .5f, .02f); }
                else { var b = Buttons(); if (Now == "quiz" && !sc.HasSheet && r.Next(3) > 0 && !sc.S.Locked) { var right = Root.Query<Button>(null, "ans").ToList(); Press(right[sc.S.RightIndex]); } else if (b.Count > 0) Press(b[r.Next(b.Count)]); else Assert.That(sc.S != null && Now == "quiz", "No button on " + Now); }
                var p = _app.P; Assert.That(d.coins >= 0 && d.level <= 30 && d.stars.Count <= 30 && d.savers <= 5, "Numbers are wrong after " + before); Assert.AreEqual(1, new[] { _app.World.transform.Find("Map").gameObject.activeSelf, _app.World.transform.Find("Stage").gameObject.activeSelf }.Count(x => x)); if (Now == "map") Assert.IsTrue(_app.World.Camel.Root.gameObject.activeInHierarchy, "The camel is missing on the map");
                if (r.Next(3) == 0) yield return null; Assert.IsEmpty(_found, "After " + before + " > " + Now);
            }
            for (int i = 0; i < 90; i++) yield return null; Application.logMessageReceived -= Listen; Debug.Log("[Hunt] seed " + seed + ": " + steps + " steps, level " + d.level + ", screens " + string.Join(" ", seen)); Assert.IsEmpty(_found);
        }

        // ---------- does everything fit? ----------
        void Look(string where)
        {
            var all = Root.worldBound; foreach (var l in Root.Query<Label>().ToList())
            {
                if (string.IsNullOrEmpty(l.text) || l.resolvedStyle.display == DisplayStyle.None || l.ClassListContains("toast") || l.ClassListContains("fly")) continue; bool list = l.GetFirstAncestorOfType<ScrollView>() != null; var w = l.worldBound; var c = l.contentRect; bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var need = l.MeasureTextSize(l.text, wraps ? c.width + .5f : 0, wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); string bad = null;
                if (!list && (w.xMin < all.xMin - 1 || w.xMax > all.xMax + 1 || w.yMin < all.yMin - 1 || w.yMax > all.yMax + 1)) bad = "is outside the screen"; else if (need.x > c.width + 2 || need.y > c.height + 3) bad = "does not fit (" + need + " in " + c.size + ")";
                var b = l.GetFirstAncestorOfType<Button>(); if (bad == null && b != null && (w.xMin < b.worldBound.xMin - 1 || w.xMax > b.worldBound.xMax + 1 || w.yMax > b.worldBound.yMax + 2)) bad = "runs out of its button";
                if (wraps && bad == null) foreach (var word in l.text.Split(' ', '\u00a0', '-')) if (l.MeasureTextSize(word, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > c.width + 1) bad = "has a word that is too wide";
                if (bad != null) _found.Add(where + ": '" + l.text + "' " + bad);
            }
            foreach (var b in Root.Query<Button>().ToList()) if (b.worldBound.height > 0 && b.GetFirstAncestorOfType<ScrollView>() == null && (Mathf.Min(b.worldBound.height, b.worldBound.width) < 40 || b.worldBound.yMax > all.yMax + 1)) _found.Add(where + ": a button is too small or cut off, " + b.worldBound);
            var panel = Root.Q(null, "panel"); var head = Root.Q(null, "title") ?? Root.Q(null, "rnd"); if (panel != null && head != null && !_app.Screens.HasSheet && panel.worldBound.yMin - head.worldBound.yMax < 90) _found.Add(where + ": only " + (panel.worldBound.yMin - head.worldBound.yMax) + " left for the 3D picture");
        }
        IEnumerator Settle(int frames = 4) { for (int i = 0; i < frames; i++) yield return null; for (int i = 0; i < 300 && Root.Query<VisualElement>().Where(e => e.ClassListContains("panel") || e.ClassListContains("card")).ToList().Any(e => Mathf.Abs(e.resolvedStyle.translate.y) > .3f); i++) yield return null; }

        [UnityTest, Timeout(300000)] public IEnumerator EverythingFitsOnEveryScreen([Values("720x1280", "1080x2400", "1600x2560")] string size)
        {
            var wh = size.Split('x').Select(int.Parse).ToArray(); W = wh[0]; H = wh[1]; UnityEngine.Object.DestroyImmediate(_app.gameObject); yield return StartApp(); yield return Settle(8); var sc = _app.Screens; var d = _app.P.D; d.started = true; d.name = "MWMWMWMWMWMWMW"; d.coins = 98765; d.xp = 123456; d.streak = 365; d.bestStreak = 365; d.savers = 5; d.right = 12345; d.level = 30; while (d.stars.Count < 30) d.stars.Add(3); d.bestRush = 88; d.bestEndless = 1234; d.lastDay = App.Today - 1;
            void Go(string name, Action a) { a(); } string p = size + " ";
            foreach (var (name, open) in new (string, Action)[] { ("splash", sc.Splash), ("hello", sc.Hello), ("name", sc.Name), ("map", sc.Map), ("daily", sc.Daily), ("rush", sc.Rush), ("endless", sc.Endless), ("shop", sc.Shop), ("badges", sc.Badges), ("profile", sc.Profile), ("options", () => sc.Options(sc.Map)) }) { Go(name, open); yield return Settle(5); Look(p + name); if (name == "splash" || name == "shop" || name == "profile" || name == "badges" || name == "name") yield return Shot("50-" + size + "-" + name, .5f); }
            sc.Badges(); foreach (var b in Progress.Badges) { yield return null; Press(Words.T(b.Key)); yield return Settle(); Look(p + b.Id); sc.Back(); }
            sc.Map(); yield return Settle(); Press(Words.T("common.level", 30)); yield return Settle(); Look(p + "level sheet");
            // all questions of all levels, with an open and an answered look
            int seen = 0; for (int level = 0; level < Journey.Levels; level++)
            {
                sc.Play(Mode.Level, level); while (Now == "quiz") { yield return Settle(3); string q = sc.S.Now.Text; seen++; Look(p + "line " + sc.S.Now.Line); if (seen % 60 == 1) yield return Shot("51-" + size + "-quiz-" + seen, .3f); sc.S.Tick(.01f); Press(Root.Query<Button>(null, "ans").ToList()[sc.S.RightIndex]); if (seen % 10 == 0) { yield return Settle(2); Look(p + "answered " + sc.S.Now.Line); } Press(Words.T("common.continue")); }
                if (level % 8 == 0) { yield return Settle(); Look(p + "done " + level); Press(Words.T("done.share")); yield return Settle(6); Look(p + "share"); if (level == 0) yield return Shot("52-" + size + "-share", .6f); }
            }
            Assert.AreEqual(300, seen); foreach (var m in new[] { Mode.Rush, Mode.Endless }) { sc.Play(m); yield return Settle(); Press(Root.Query<Button>(null, "ans").ToList()[sc.S.RightIndex]); sc.Back(); yield return Settle(); Look(p + "stop " + m); Press(Words.T("quiz.leave")); Assert.AreEqual("tally", Now); yield return Settle(); Look(p + "tally " + m); }
            foreach (var f in _found) Debug.Log("[Fit] " + f); Assert.IsEmpty(_found);
        }
    }

    static class Up { public static VisualElement GetFirstAncestorWithClass(this VisualElement e, string css) { for (var p = e.hierarchy.parent; p != null; p = p.hierarchy.parent) if (p.ClassListContains(css)) return p; return null; } }
}
