using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Travia.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static Travia.Core.Words;
using static Travia.Kit;

namespace Travia
{
    /// <summary>All screens and what their buttons do.</summary>
    public sealed class Screens
    {
        readonly App _app; readonly VisualElement _root, _ui, _over, _safe; readonly Label _toast; Progress P => _app.P; PlayerData D => _app.P.D; World W => _app.World;
        public string Now { get; private set; } = ""; public Session S { get; private set; } RoundResult _last; string _trying; int _walkFrom = -1, _shownRegion = -1, _dayShown; float _nextIn = -1; readonly Queue<Badge> _badges = new Queue<Badge>(); VisualElement _panel, _head; Clock _clock; VisualElement _regionTag; Vector2 _finger; int _fingerId = -1; float _moved, _fingerTime; float _top, _bottom; Action _back;

        public Screens(App app, VisualElement root)
        {
            _app = app; _root = root; root.styleSheets.Add(Resources.Load<StyleSheet>("Ui/travia")); root.AddToClassList("root"); root.style.position = Position.Absolute; root.style.left = root.style.right = root.style.top = root.style.bottom = 0;
            var touch = new VisualElement { name = "touch" }; touch.AddToClassList("fill"); root.Add(touch); _safe = Box("safe"); root.Add(_safe); _ui = Box("ui"); root.Add(_ui); _over = Box("fill"); root.Add(_over); _toast = Text("", "toast"); root.Add(_toast);
            touch.RegisterCallback<PointerDownEvent>(e => { if (_fingerId >= 0) return; _fingerId = e.pointerId; touch.CapturePointer(e.pointerId); _finger = e.position; _moved = 0; _fingerTime = Time.unscaledTime; W.Drag(true); });
            touch.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId != _fingerId) return; var d = (Vector2)e.position - _finger; _finger = e.position; _moved += d.magnitude; float h = _root.layout.height, t = Time.unscaledTime; W.Pull(d.x / h, d.y / h, t - _fingerTime); _fingerTime = t; });
            touch.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId != _fingerId) return; Let(touch); if (_moved < 12) Touched(e.position); }); touch.RegisterCallback<PointerCancelEvent>(e => Let(touch)); touch.RegisterCallback<PointerCaptureOutEvent>(e => Let(touch));
            // A quick double tap must not press a button of the next screen.
            root.RegisterCallback<PointerDownEvent>(e => { if (Time.unscaledTime - _shownAt < .25f || Time.frameCount - _shownFrame < 3) e.StopImmediatePropagation(); }, TrickleDown.TrickleDown); touch.RegisterCallback<WheelEvent>(e => W.Pull(0, -e.delta.y * .02f, 0)); root.RegisterCallback<GeometryChangedEvent>(e => { Margins(); Settle(true); });
        }
        void Let(VisualElement touch) { if (_fingerId < 0) return; int id = _fingerId; _fingerId = -1; if (touch.HasPointerCapture(id)) touch.ReleasePointer(id); W.Drag(false, Time.unscaledTime - _fingerTime > .08f); } float _shownAt = -9; int _shownFrame = -9; /* on a slow phone one picture can take longer than the double tap */ void Changed() { _shownAt = Time.unscaledTime; _shownFrame = Time.frameCount; } Rect _safeArea;
        void Touched(Vector2 at) { if (W.OnMap) { int i = W.Pick(new Vector2(at.x / _root.layout.width, 1 - at.y / _root.layout.height)); if (i >= 0) OpenLevel(i); } else if (Now != "quiz" && W.Camel.Root.gameObject.activeSelf) W.Camel.Act(Mood.Cheer); }
        /// <summary>Keeps everything clear of the camera hole and the edges of the phone, and not too wide on tablets.</summary>
        void Margins()
        {
            float h = _root.layout.height, w = _root.layout.width; if (!(h > 0) || Screen.height < 1) return; var s = _safeArea = Screen.safeArea; _top = (Screen.height - s.yMax) / Screen.height * h; _bottom = s.yMin / Screen.height * h; if (Application.isEditor) _top = _bottom = 0; _ui.style.top = _top; _ui.style.bottom = _bottom; _over.style.paddingBottom = 0; _toast.style.top = _top + 74; float side = Mathf.Max(0, (w - 520) / 2); _ui.style.left = _ui.style.right = side; _over.style.left = _over.style.right = 0;
        }

        // ---------- moving between screens ----------
        public void Start() { _dayShown = App.Today; if (D.started) Map(); else Splash(); }
        void Show(string name, bool music = true)
        {
            Now = name; Changed(); _toast.EnableInClassList("side", name == "quiz"); _toast.RemoveFromClassList("on"); _nextIn = -1; _ui.Clear(); _panel = null; _head = null; _clock = null; _regionTag = null; _back = null; Close(); if (name != "shop" && _trying != null) { _trying = null; W.Camel.Dress(D.outfit); } bool calm = name == "quiz"; _app.Sound.Music("music", calm ? .16f : .32f);
        }
        VisualElement Panel(params VisualElement[] kids) { var p = Box("panel", kids); p.style.paddingBottom = 20; if (_panel == null) { _panel = p; p.RegisterCallback<GeometryChangedEvent>(e => Settle(Now != "quiz")); } _safe.style.height = _bottom + 1; return p; }
        void Rise(VisualElement e) { e.AddToClassList("rise"); e.schedule.Execute(() => e.RemoveFromClassList("rise")).StartingIn(16); }
        /// <summary>Puts the 3D subject in the middle of the space above the white panel.</summary>
        void Settle(bool now)
        {
            bool nav = Now == "map" || Now == "shop" || Now == "badges" || Now == "profile"; _safe.style.display = _panel != null || nav ? DisplayStyle.Flex : DisplayStyle.None; if (_panel == null || Now == "map") return; float h = _root.layout.height; if (!(h > 0) || !(_panel.layout.height > 0)) return;
            float a = _head != null ? _head.worldBound.yMax : _top, b = _ui.layout.y + _panel.layout.y - 14; if (float.IsNaN(a)) return; W.Fit((a + b) / 2 / h, Mathf.Clamp((b - a) / h * .76f, .16f, .38f), now);
        }
        VisualElement Chip(string icon, object text, string css) => Box("chip", new Icon(icon, 22, css), Text(text.ToString()));
        VisualElement Head(string title, Action back) { _back = back; return _head = Box("row", Round("back", back), Text(title, "tag"), Gap(), Chip("coin", D.coins, "coin").With("last")); }
        Button Round(string icon, Action a) => Tap("rnd", () => { Click(); a(); }, new Icon(icon));
        void Click() => _app.Sound.Play("tap", .5f);
        Button Main(string text, Action a, string css = null, string icon = null) => Big(text, () => { Click(); a(); }, css, icon);
        VisualElement Nav(string now)
        {
            var n = Box("nav"); void Item(string k, string icon, string text, Action a) { var b = Tap("n" + (k == now ? " on" : ""), () => { if (k == now) return; Click(); a(); }, new Icon(icon, 27), Text(text)); n.Add(b); } Item("map", "map", T("nav.map"), Map); Item("shop", "shop", T("nav.shop"), Shop); Item("badges", "medal", T("nav.badges"), Badges); Item("profile", "me", T("nav.profile"), Profile); _safe.style.height = _bottom + 1; return n;
        }
        public void Toast(string s) { _toast.text = s; _toast.AddToClassList("on"); int run = ++_toastRun; _toast.schedule.Execute(() => { if (run == _toastRun) _toast.RemoveFromClassList("on"); }).StartingIn(2400); } int _toastRun;
        void Sheet(params VisualElement[] kids)
        {
            Changed(); _over.Clear(); var card = Box("card", kids); card.pickingMode = PickingMode.Position; card.style.paddingBottom = 24 + _bottom; float side = Mathf.Max(0, (_root.layout.width - 520) / 2); card.style.marginLeft = card.style.marginRight = side; var veil = Box("veil fill hide", card); veil.pickingMode = PickingMode.Position; veil.RegisterCallback<ClickEvent>(e => { if (e.target == veil) Close(); }); _over.Add(veil); veil.schedule.Execute(() => veil.RemoveFromClassList("hide")).StartingIn(16);
        }
        public bool HasSheet => _over.childCount > 0; public void Close() { if (HasSheet) Changed(); _over.Clear(); }
        /// <summary>The back button of the phone.</summary>
        public void Back() { if (HasSheet) { Close(); return; } if (_back != null) { _back(); return; } if (Now == "map" || Now == "splash") { _app.Save(); Application.Quit(); } }

        // ---------- first start ----------
        public void Splash() { Show("splash"); W.ShowStage(new StageView { Focus = .56f, Size = .42f, Turn = -.4f, Mood = Mood.Wave }); _ui.Add(Text(T("app.name"), "logo")); _ui.Add(Gap()); _ui.Add(Main(T("splash.start"), Hello, null, "play")); }
        public void Hello() { Show("hello"); _back = Splash; W.ShowStage(new StageView { Focus = .56f, Size = .4f, Turn = -.45f, Mood = Mood.Wave }); _ui.Add(Gap(.35f)); _ui.Add(Text(T("guide.hello"), "say")); _ui.Add(Gap()); _ui.Add(Main(T("guide.start"), () => Play(Mode.Guide))); }
        public void Name()
        {
            Show("name"); W.ShowStage(new StageView { Focus = .36f, Size = .38f, Mood = Mood.Cheer }); var f = Field(); _ui.Add(Gap()); _ui.Add(Panel(Text(T("name.title"), "q"), f, Main(T("name.start"), () => { D.name = Named(f); D.started = true; Phone.AskForReminders(D); _app.Save(); Phone.Remind(D, App.Today); Map(); })));
        }
        TextField Field() { var f = new TextField { maxLength = 14, value = D.name }; f.AddToClassList("name"); f.textEdition.placeholder = T("name.default"); bool typing = false; string old = null, typed = null; int at = -1; f.RegisterValueChangedCallback(e => { typed = e.previousValue; at = Time.frameCount; }); f.RegisterCallback<FocusInEvent>(e => { typing = true; old = f.value; at = -1; Lift(f.parent); }); f.RegisterCallback<FocusOutEvent>(e => { typing = false; if (at == Time.frameCount && f.value == old && !string.IsNullOrEmpty(typed)) f.value = typed; /* the back button closes the keyboard, and Unity then puts the old name back at once */ f.schedule.Execute(() => { if (typing || f.parent == null) return; f.parent.RemoveFromClassList("typing"); f.parent.style.translate = new StyleTranslate(StyleKeyword.Null); }).StartingIn(400); /* not at once, or the button would slip away under the finger */ }); return f; }
        /// <summary>The keyboard covers the lower half of the phone and shows no text of its own, so the part with the text field moves above it.</summary>
        void Lift(VisualElement part) { float h = _root.layout.height; if (part?.parent == null || !(h > 0) || !(part.layout.height > 0)) return; float top = part.parent.worldBound.y + part.layout.y, up = Mathf.Min(top + part.layout.height - h * .48f, top - _top - 8); if (up <= 0) return; part.AddToClassList("typing"); part.style.translate = new Translate(0, -up); }
        static string Named(TextField f) { string n = Progress.CleanName(f.value); return n.Length > 0 ? n : T("name.default"); }

        // ---------- journey ----------
        public void Map()
        {
            Show("map"); if (_badges.Count > 0) { NewBadge(_badges.Dequeue()); return; } W.ShowMap(D.level, D.stars, _walkFrom); _walkFrom = -1; _shownRegion = -1; int l = P.Current;
            _ui.Add(Box("row", Chip("fire", D.streak, "fire"), Chip("coin", D.coins, "coin"), Gap(), Round("gear", () => Options(Map)))); _ui.Add(_regionTag = Box("region", Text("", "a"), Text("", "b")));
            var m = Box("modes"); m.Add(ModeButton("m0", "bolt", T("rush.short"), Rush)); var day = ModeButton("m1", "day", T("daily.short"), Daily); if (!P.DoneToday(App.Today)) day.Add(Box("dot")); m.Add(day); m.Add(ModeButton("m2", "inf", T("endless.short"), Endless)); _ui.Add(m); _ui.Add(Gap()); _ui.Add(Main(T("common.level", l + 1), () => OpenLevel(l), null, "play")); _ui.Add(Nav("map")); NameRegion(); Settle(true);
        }
        void NameRegion() { var r = Journey.RegionOf(W.At); if (r.Index == _shownRegion) return; _shownRegion = r.Index; ((Label)_regionTag[0]).text = T(r.Key); ((Label)_regionTag[1]).text = T("subject." + (int)r.Subject); }
        Button ModeButton(string css, string icon, string text, Action a) => Tap("mode " + css, () => { Click(); a(); }, new Icon(icon, 28), Text(text));
        void OpenLevel(int i)
        {
            if (i > D.level) { _app.Sound.Play("wrong", .4f); Toast(T("level.locked", D.level + 1)); return; } Click(); var r = Journey.RegionOf(i);
            Sheet(Box("md", new Icon(r.Icon, 38)), Text(T("common.level", i + 1), "h1"), Text(T(r.Key) + " · " + T("subject." + (int)r.Subject), "p sub"), Trio((Journey.PerLevel, T("level.questions")), (Session.MaxHearts, T("level.hearts")), ((int)Session.PerQuestion, T("level.seconds"))), Main(T("common.play"), () => Play(Mode.Level, i), null, "play"));
        }
        VisualElement Trio(params (object v, string k)[] a) { var t = Box("trio"); foreach (var (v, k) in a) t.Add(Box("cell", Text(v.ToString(), "v"), Text(k, "k"))); return t; }

        // ---------- other modes ----------
        void Intro(string name, string icon, string title, string info, string best, Mode mode, int region)
        {
            Show(name); W.ShowStage(new StageView { Focus = .33f, Size = .34f, Region = region, Mood = Mood.Cheer }); _back = Map; _ui.Add(_head = Box("row", Round("back", Map))); _ui.Add(Gap()); var md = Box("md", new Icon(icon, 38)); md.style.marginTop = -58; var info2 = Text(info, "p"); info2.style.marginTop = 4; info2.style.marginBottom = 6; _ui.Add(Panel(md, Text(title, "h1"), info2, Text(best, "hotp mid"), Main(T("common.play"), () => Play(mode), null, "play"))); Rise(_panel);
        }
        public void Rush() => Intro("rush", "bolt", T("rush.title"), T("rush.info"), T("mode.best", D.bestRush), Mode.Rush, 0);
        public void Daily() => Intro("daily", "day", T("daily.title"), T("daily.info"), P.DoneToday(App.Today) ? T("daily.done") : T("daily.reward", Progress.CoinsDaily), Mode.Daily, 2);
        public void Endless() => Intro("endless", "inf", T("endless.title"), T("endless.info"), T("mode.best", D.bestEndless), Mode.Endless, 1);

        // ---------- a round ----------
        public void Play(Mode mode, int level = 0) { S = new Session(mode, _app.Bank, Environment.TickCount ^ UnityEngine.Random.Range(1, 1 << 30), level, App.Today); Quiz(); }
        int RegionNow => S == null ? 0 : S.Mode == Mode.Level ? Journey.RegionOf(S.Level).Index : S.Mode == Mode.Daily ? 2 : S.Mode == Mode.Endless ? 1 : 0;
        VisualElement _pips, _hearts, _foot, _answers; Label _score;
        void Quiz()
        {
            bool fresh = Now != "quiz"; Show("quiz"); var q = S.Now; W.ShowStage(new StageView { Focus = .285f, Size = .285f, Region = RegionNow, Show = q.Picture, Turn = -.55f, Mood = fresh ? Mood.Wave : Mood.Idle }); _back = Quit;
            var top = Box("row", Round("x", Quit)); if (S.Total > 0) { _pips = Box("pips"); for (int i = 0; i < S.Total; i++) _pips.Add(Box("pip" + (i == S.Index ? " c" : i >= S.Log.Count ? "" : S.Log[i] == false ? " n" : S.Log[i] == true ? " y" : ""))); top.Add(_pips); } else { _pips = null; top.Add(Gap()); }
            _score = null; if (S.Total == 0) { var c = Chip("star", S.Score, "coin"); _score = c.Q<Label>(); if (!S.HasHearts) c.AddToClassList("last"); top.Add(c); } _hearts = null; if (S.HasHearts) { _hearts = Box("chip hearts"); for (int i = 0; i < Session.MaxHearts; i++) _hearts.Add(new Icon("heart", 22, "heart" + (i < S.Hearts ? "" : " off"))); top.Add(_hearts); }
            _ui.Add(_head = top); if (S.Timed) { _ui.Add(_clock = new Clock()); _clock.Show(S.Left, S.Max); } _ui.Add(Gap()); _answers = Box(q.TrueFalse ? "tf" : null);
            for (int i = 0; i < S.Shown.Length; i++) { int k = i; var mark = q.TrueFalse ? (VisualElement)new Icon(i == 0 ? "ok" : "x", 24) : Box("key", Text("ABCD"[i].ToString())); _answers.Add(Tap("ans" + (q.TrueFalse && i == 1 ? " b" : ""), () => Pick(k), mark, Text(S.Shown[i]))); }
            _foot = Box(null); _ui.Add(Panel(Text(T("subject." + (int)q.Subject), "cat"), Text(q.Text, q.Text.Length > 70 ? "q long" : "q"), _answers, _foot)); Helpers(); if (fresh) Rise(_panel);
        }
        void Helpers()
        {
            _foot.Clear(); if (!S.HasHelpers) return; var row = Box("help"); foreach (var (h, text) in new[] { (Helper.Half, T("quiz.half")), (Helper.Time, T("quiz.time")), (Helper.Skip, T("quiz.skip")) }) { int price = Session.Price(h); var b = Tap("hb", () => Help(h), Text(text), Box("price", new Icon("coin", 15, "coin"), Text(price.ToString()))); b.SetEnabled(S.Can(h) && D.coins >= price); row.Add(b); } _foot.Add(row);
        }
        void Help(Helper h)
        {
            if (!P.Use(S, h)) return; _app.Sound.Play("buy"); if (h == Helper.Skip) { if (S.Finished) Finish(); else Quiz(); Toast(T("shop.left", D.coins)); return; } foreach (int i in S.Gone) { _answers[i].AddToClassList("gone"); _answers[i].SetEnabled(false); } Helpers(); Toast(T("shop.left", D.coins));
        }
        void Pick(int i) { if (S == null || S.Locked || S.Finished || HasSheet) return; Answered(S.Answer(i)); }
        void Answered(bool ok)
        {
            Changed(); // the button to go on appears where an answer was
            for (int i = 0; i < _answers.childCount; i++) { var b = _answers[i]; b.pickingMode = PickingMode.Ignore; if (i == S.RightIndex) { b.AddToClassList("ok"); Mark(b, "ok"); } else if (i == S.Picked) { b.AddToClassList("no"); Mark(b, "x"); Shake(b); } else if (!S.Gone.Contains(i)) b.AddToClassList("dim"); }
            if (_pips != null) { var p = _pips[S.Index]; p.RemoveFromClassList("c"); p.AddToClassList(ok ? "y" : "n"); } if (_score != null) _score.text = S.Score.ToString();
            if (ok) { W.Camel.Act(Mood.Cheer); W.Sparkle(); _app.Sound.Play("correct"); Phone.Buzz(D, false); if (S.Mode != Mode.Daily || !P.DoneToday(S.Day)) Fly("+" + Progress.XpRight + " XP"); } else { W.Camel.Act(Mood.Sad); _app.Sound.Play("wrong"); Phone.Buzz(D, true); if (_hearts != null && S.Hearts < _hearts.childCount) _hearts[S.Hearts].AddToClassList("off"); }
            if (S.Mode == Mode.Rush) { _nextIn = ok ? .65f : 1.2f; return; }
            _foot.Clear(); _foot.Add(Text(ok ? T("quiz.right") : S.Picked < 0 ? T("quiz.timeout") : T("quiz.wrong"), "res " + (ok ? "good" : "bad"))); _foot.Add(Main(T("common.continue"), Next));
        }
        static void Mark(VisualElement b, string icon) { var k = b.Q(null, "key"); if (k == null) return; k.Clear(); k.Add(new Icon(icon, 22)); }
        static void Shake(VisualElement b) { int n = 0; b.schedule.Execute(() => { n++; b.style.translate = n > 6 ? new StyleTranslate(StyleKeyword.Null) : new Translate(n % 2 == 0 ? 6 : -6, 0); }).Every(55).Until(() => n > 6); }
        void Fly(string s) { var l = Text(s, "fly"); _root.Add(l); l.schedule.Execute(() => l.AddToClassList("go")).StartingIn(30); l.schedule.Execute(() => l.RemoveFromHierarchy()).StartingIn(1000); }
        void Next() { if (S == null || !S.Locked) return; S.Next(); if (S.Finished) Finish(); else Quiz(); }
        void Quit() { if (S == null || S.Finished) return; if (S.Mode == Mode.Guide) { S = null; Splash(); return; } if (S.Locked && (S.Lost || S.Total > 0 && S.Index + 1 >= S.Total)) { Next(); return; /* everything is answered, so there is nothing to give up */ } bool counts = S.Mode == Mode.Endless || S.Mode == Mode.Rush; Sheet(Text(T("quiz.quit"), "h1"), Text(T(counts ? "quiz.stop.info" : "quiz.quit.info"), "p sub"), Main(T("quiz.stay"), Close), Main(T("quiz.leave"), () => { if (counts && S != null && S.Score > 0) { S.Stop(); Finish(); return; } Leave(); }, "w")); _over[0].AddToClassList("dark"); /* the clock stands still, so the question is hidden */ }
        /// <summary>Gives up a round. A daily quiz may have been left open over midnight, so the days in a row are looked at again.</summary>
        void Leave() { S = null; int saved = P.CheckStreak(App.Today); _app.Save(); Phone.Remind(D, App.Today); Map(); if (saved > 0) Toast(T("streak.saved")); }
        /// <summary>The player comes back to the app, perhaps on another day.</summary>
        public void Returned()
        {
            if (Now == "quiz" && S != null && !S.Finished && S.Mode == Mode.Daily) return; int today = App.Today, saved = P.CheckStreak(today); _app.Save(); Phone.Remind(D, today); if (_dayShown != today && !HasSheet) { _dayShown = today; if (Now == "map") Map(); else if (Now == "daily") Daily(); else if (Now == "profile") Profile(); else if (Now == "shop") Shop(); } if (saved > 0) Toast(T("streak.saved"));
        }
        public void Tick(float dt)
        {
            if (Screen.safeArea != _safeArea) { Margins(); Settle(true); }
            if (Now != "quiz" && !HasSheet && _dayShown != App.Today && !W.Walking) Returned(); // midnight, while the app stays open, on any screen
            if (Now == "map" && _regionTag != null) NameRegion();
            if (Now != "quiz" || S == null || S.Finished || HasSheet) return; bool ended = S.Tick(dt); if (_clock != null && _clock.Show(S.Left, S.Max) && !S.Locked) _app.Sound.Play("tap", .35f, 1.5f); if (ended) { if (S.Finished) Finish(); else Answered(false); return; } if (_nextIn > 0 && (_nextIn -= dt) <= 0) Next();
        }

        // ---------- results ----------
        void Finish()
        {
            int today = App.Today; _last = P.Finish(S, today); P.CheckStreak(today); foreach (var b in P.NewBadges()) _badges.Enqueue(b); _app.Save(); if (S.Mode == Mode.Guide) { Name(); return; } if (S.Mode == Mode.Daily) Phone.Remind(D, today); if (S.Mode == Mode.Level) { if (_last.NewLevel) _walkFrom = S.Level; if (_last.Won) Done(); else Over(); } else Tally();
            if (_last.LevelUp) _root.schedule.Execute(() => Toast(T("done.levelup", Progress.PlayerLevel(D.xp).level, Progress.CoinsLevelUp * _last.LevelsUp))).StartingIn(_last.NewLevel && P.Finished ? 2900 : 1200);
        }
        VisualElement XpBar() { var (l, into, need) = Progress.PlayerLevel(D.xp); var fill = Box("in"); fill.style.width = Length.Percent(0); fill.schedule.Execute(() => fill.style.width = Length.Percent(100f * into / need)).StartingIn(60); return Box(null, Box("xp", Text(T("player.level", l)), Text(T("player.xp", into, need), "sub")), Box("bar", fill)); }
        void Cheer() { W.Party(); _app.Sound.Play("win"); Phone.Buzz(D, false); }
        void Done()
        {
            Show("done"); W.ShowStage(new StageView { Focus = .37f, Size = .33f, Region = Journey.RegionOf(_last.Level).Index, Turn = -.5f, Mood = Mood.Dance }); _back = Map; var stars = Box("stars"); for (int i = 0; i < 3; i++) { var s = new Icon("star", i == 1 ? 84 : 62, "star wait" + (i < _last.Stars ? "" : " off")); stars.Add(s); s.schedule.Execute(() => s.RemoveFromClassList("wait")).StartingIn(150 + i * 200); }
            _ui.Add(_head = Box(null, Text(T("done.title", _last.Level + 1), "title"), stars)); _ui.Add(Gap()); _ui.Add(Panel(Trio((_last.Score + "/" + _last.Total, T("done.right")), ("+" + _last.Xp, T("done.xp")), ("+" + _last.Coins, T("done.coins"))), XpBar(), Main(T("common.continue"), Map), Main(T("done.share"), ShareScreen, "w", "share"))); Rise(_panel); Cheer(); if (_last.NewLevel && P.Finished) Toast(T("level.finished"));
        }
        void Over() { Show("over"); int level = S.Level; _back = Map; W.ShowStage(new StageView { Focus = .34f, Size = .36f, Region = RegionNow, Mood = Mood.Sad }); _app.Sound.Play("wrong", .5f, .8f); _ui.Add(_head = Text(T("over.title"), "title")); _ui.Add(Gap()); _ui.Add(Panel(Text(T("over.right", _last.Score), "q"), Main(T("common.retry"), () => Play(Mode.Level, level)), Main(T("common.tomap"), Map, "w"))); Rise(_panel); }
        void Tally()
        {
            Show("tally"); var mode = _last.Mode; _back = Map; W.ShowStage(new StageView { Focus = .36f, Size = .36f, Region = mode == Mode.Rush ? 0 : mode == Mode.Daily ? 2 : 1, Mood = Mood.Dance }); _ui.Add(_head = Text(mode == Mode.Daily ? T("tally.daily") : _last.Record ? T("tally.record") : T("tally.good"), "title")); _ui.Add(Gap());
            var p = Panel(Trio((_last.Score, T("tally.right")), ("+" + _last.Coins, T("done.coins")))); if (mode == Mode.Daily) { var r = Box("row", new Icon("fire", 32, "fire"), Text(T("streak.row", D.streak), "p x8")); r.style.justifyContent = Justify.Center; r.style.marginTop = 6; p.Add(r); } else p.Add(XpBar()); p.Add(Main(T("common.tomap"), Map)); if (mode != Mode.Daily) p.Add(Main(T("common.again"), () => Play(mode), "w")); _ui.Add(p); Rise(p); Cheer();
        }
        void NewBadge(Badge b) { Show("badge"); _back = Map; W.ShowStage(new StageView { Focus = .44f, Size = .42f, Show = "medal" }); _ui.Add(_head = Text(T("badge.new"), "title")); _ui.Add(Gap()); _ui.Add(Panel(Text(T(b.Key), "h1"), Text(T(b.Key + ".info"), "p sub"), Main(T("common.okay"), Map))); Rise(_panel); Cheer(); }
        void ShareScreen()
        {
            Show("share"); W.ShowStage(new StageView { Focus = .45f, Size = .3f, Region = Journey.RegionOf(_last.Level).Index, Turn = -.4f }); _ui.Add(Head(T("share.title"), Map)); var stars = Box("row"); for (int i = 0; i < 3; i++) stars.Add(new Icon("star", 26, i < _last.Stars ? "coin" : "off7"));
            var shot = Box("shot", Text(T("app.name"), "t"), Gap(), Box("c", Text(_last.Score + "/" + _last.Total, "s"), stars, Text(D.name + " · " + T("common.level", _last.Level + 1), "p"))); _ui.Add(shot); float w = Mathf.Min(_ui.layout.width - 60, (_ui.layout.height - 220) * .72f); if (!(w > 100)) w = 300; shot.style.width = w; shot.style.height = w / .72f; _ui.Add(Gap()); _ui.Add(Main(T("done.share"), () => { if (!_sending) _app.StartCoroutine(Send(shot)); }, null, "share"));
            shot.RegisterCallback<GeometryChangedEvent>(e => { float h = _root.layout.height; var r = shot.worldBound; W.Fit((r.yMin + 70 + r.yMax - 130) / 2 / h, (r.height - 220) / h * .92f, true); });
        }
        bool _sending;
        IEnumerator Send(VisualElement shot)
        {
            _sending = true; _toast.style.display = DisplayStyle.None; /* no message on the picture */ try {
            yield return new WaitForSecondsRealtime(.12f); yield return new WaitForEndOfFrame(); if (shot.panel == null) yield break; var full = ScreenCapture.CaptureScreenshotAsTexture(); _toast.style.display = DisplayStyle.Flex; var r = shot.worldBound; float kx = full.width / _root.layout.width, ky = full.height / _root.layout.height; int x = Mathf.RoundToInt((r.x + 5) * kx), w = Mathf.RoundToInt((r.width - 10) * kx), h = Mathf.RoundToInt((r.height - 10) * ky), y = full.height - Mathf.RoundToInt((r.y + 5) * ky) - h; x = Mathf.Clamp(x, 0, full.width - 1); y = Mathf.Clamp(y, 0, full.height - 1); w = Mathf.Min(w, full.width - x); h = Mathf.Min(h, full.height - y);
            var cut = new Texture2D(w, h, TextureFormat.RGB24, false); cut.SetPixels(full.GetPixels(x, y, w, h)); cut.Apply(); byte[] png = cut.EncodeToPNG(); UnityEngine.Object.Destroy(full); UnityEngine.Object.Destroy(cut); Phone.Share(png, T("share.text")); yield return new WaitForSecondsRealtime(.6f); /* a second tap must not open the list of apps twice */
            } finally { _sending = false; _toast.style.display = DisplayStyle.Flex; }
        }

        // ---------- shop, badges, profile, options ----------
        public void Shop() { string keep = Now == "shop" ? _trying : null; bool fresh = Now != "shop"; Vector2 at = _fits?.scrollOffset ?? default; Show("shop"); _trying = keep ?? D.outfit; if (fresh) { at = default; W.ShowStage(new StageView { Focus = .33f, Size = .31f, Region = 2, Turn = -.35f, Podium = true }); } W.Camel.Dress(_trying); _ui.Add(Head(T("nav.shop"), Map)); _ui.Add(Gap()); var p = Panel(); p.style.marginBottom = 0; p.style.paddingBottom = 12;
            _fits = new ScrollView(ScrollViewMode.Horizontal) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic }; _fits.AddToClassList("fits");
            foreach (var o in Progress.Outfits) { var ic = new Icon(o.Icon, 44); ColorUtility.TryParseHtmlString(o.Tint, out var tint); ic.style.color = tint; _fits.Add(Tap("fit" + (o.Id == _trying ? " on" : ""), () => { _trying = o.Id; Click(); Shop(); W.Camel.Act(Mood.Cheer); }, ic, Text(T(o.Key)), P.Owns(o.Id) ? Text(o.Id == D.outfit ? T("shop.worn") : T("shop.owned"), "own") : Box("price", new Icon("coin", 18, "coin"), Text(o.Price.ToString())))); }
            p.Add(_fits); if (!fresh) { var f = _fits; f.schedule.Execute(() => f.scrollOffset = at).StartingIn(20); f.scrollOffset = at; } var fits = _fits; fits.schedule.Execute(() => { var on = fits.Q(null, "on"); if (on != null) fits.ScrollTo(on); }).StartingIn(40); var now = Progress.Outfits.First(o => o.Id == _trying); bool own = P.Owns(now.Id), worn = now.Id == D.outfit; Button b = own ? Main(worn ? T("shop.isworn") : T("shop.wear"), () => { P.Wear(now.Id); _app.Save(); Shop(); W.Camel.Act(Mood.Cheer); }) : Big(T("shop.buy", now.Price), () => BuyOutfit(now), null, "coin"); if (worn) b.SetEnabled(false); p.Add(b);
            p.Add(Box("row line", new Icon("shield", 36).Tint("#1c7fe0"), Box("grow", Text(T("shop.saver"), "x8"), Text(T("shop.saver.have", D.savers), "sub")).Pad(10), Tap("chip last", BuySaver, new Icon("coin", 22, "coin"), Text(Progress.SaverPrice.ToString())))); _ui.Add(p); var n = Nav("shop"); n.AddToClassList("flat"); _ui.Add(n); if (fresh) Rise(p);
        }
        ScrollView _fits;
        void Short(int price) { _app.Sound.Play("wrong", .5f); W.Camel.Act(Mood.Sad); Toast(T("shop.short", price - D.coins)); }
        void BuyOutfit(Outfit o) { if (P.BuyOutfit(o) != Buy.Done) { Short(o.Price); return; } _app.Save(); _app.Sound.Play("buy"); Phone.Buzz(D, false); Shop(); W.Camel.Act(Mood.Cheer); W.Party(); }
        void BuySaver() { var r = P.BuySaver(); if (r == Buy.Owned) { Toast(T("shop.saver.full")); return; } if (r == Buy.TooFewCoins) { Short(Progress.SaverPrice); return; } _app.Save(); _app.Sound.Play("buy"); Shop(); }

        ScrollView List() { var s = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden }; s.AddToClassList("sheet"); return s; }
        VisualElement Space(float part) { var e = Box(null); e.style.height = Length.Percent(part); e.style.flexShrink = 0; return e; }
        public void Badges()
        {
            Show("badges"); W.ShowStage(new StageView { Focus = .17f, Size = .2f, Turn = .3f }); _ui.Add(Head(T("nav.badges"), Map)); _ui.Add(Space(18)); var list = List(); list.Add(Text(T("badges.have", Progress.Badges.Count(b => D.badges.Contains(b.Id)), Progress.Badges.Length), "q")); var grid = Box("badges");
            foreach (var b in Progress.Badges) grid.Add(Tap("bt", () => { Click(); OneBadge(b); }, Box("md" + (D.badges.Contains(b.Id) ? "" : " off"), new Icon(b.Icon, 38)), Text(T(b.Key)))); list.Add(grid); _ui.Add(list); var n = Nav("badges"); n.AddToClassList("flat"); _ui.Add(n); Settle(true);
        }
        void OneBadge(Badge b) { int have = b.Now(D); var fill = Box("in"); fill.style.width = Length.Percent(100f * have / b.Goal); var bar = Box("bar", fill); bar.style.marginTop = 12; Sheet(Box("md" + (D.badges.Contains(b.Id) ? "" : " off"), new Icon(b.Icon, 38)), Text(T(b.Key), "h1"), Text(T(b.Key + ".info"), "p"), bar, Text(have + " / " + b.Goal, "p sub"), Main(T("common.close"), Close, "w")); }
        public void Profile()
        {
            Show("profile"); W.ShowStage(new StageView { Focus = .2f, Size = .23f, Region = 3, Turn = -.3f, Mood = Mood.Wave }); _back = Map; var tag = Text(T("nav.profile"), "tag"); tag.style.marginLeft = 0; _ui.Add(Box("row", tag, Gap(), Round("gear", () => Options(Profile)))); _ui.Add(Space(23)); var list = List(); var name = Text(D.name, "h1 grow"); name.style.unityTextAlign = TextAnchor.MiddleLeft; if (D.name.Length > 9) name.style.fontSize = 20; list.Add(Box("row", name, Tap("chip last", Rename, Text(T("common.change"))).Pad(8))); list.Add(XpBar());
            var week = Box("week"); int today = App.Today, wd = ((int)App.Clock().DayOfWeek + 1) % 7; for (int i = 0; i < 7; i++) week.Add(Box("wd", new Icon("fire", 32, D.days.Contains(today - wd + i) ? "fire" : "off7"), Text(T("day." + i)))); list.Add(Box("streak", Box("row", new Icon("fire", 36, "fire"), Box("grow", Text(T("streak.row", D.streak), "p x8 left"), Text(T("streak.savers", D.savers), "sub")).Pad(10)), week));
            list.Add(Trio((D.level, T("profile.levels")), (D.right, T("profile.right")), (P.TotalStars, T("profile.stars")), (D.bestRush, T("rush.title")), (D.bestEndless, T("endless.title")), (D.badges.Count, T("profile.badges")))); _ui.Add(list); var n = Nav("profile"); n.AddToClassList("flat"); _ui.Add(n); Settle(true);
        }
        void Rename() { Click(); var f = Field(); Sheet(Text(T("name.edit"), "h1"), f, Main(T("common.save"), () => { D.name = Named(f); _app.Save(); Profile(); })); }
        public void Options(Action back)
        {
            Show("options"); W.ShowStage(new StageView { Focus = .3f, Size = .32f, Region = 1, Turn = .35f }); _ui.Add(Head(T("options.title"), back)); _ui.Add(Gap()); _ui.Add(Panel(Switch("sound", T("options.sound"), () => D.sound, v => D.sound = v), Switch("note", T("options.music"), () => D.music, v => D.music = v), Switch("buzz", T("options.buzz"), () => D.buzz, v => { D.buzz = v; Phone.Buzz(D, false); }), Switch("bell", T("options.bell"), () => D.bell, v => { D.bell = v; if (v) { D.bellAsked = false; Phone.AskForReminders(D, true); } Phone.Remind(D, App.Today); }))); Rise(_panel);
        }
        Button Switch(string icon, string text, Func<bool> get, Action<bool> set) { Button b = null; b = Tap("sw" + (get() ? " on" : ""), () => { set(!get()); b.EnableInClassList("on", get()); _app.Sound.Set(D); Click(); _app.Save(); }, new Icon(icon, 28), Text(text, "grow"), Box("knob", Box("in"))); return b; }
    }

    static class More
    {
        public static T With<T>(this T e, string css) where T : VisualElement { e.AddToClassList(css); return e; }
        public static T Pad<T>(this T e, float side) where T : VisualElement { e.style.marginLeft = side; e.style.marginRight = side; return e; }
        public static T Tint<T>(this T e, string c) where T : VisualElement { ColorUtility.TryParseHtmlString(c, out var x); e.style.color = x; return e; }
    }
}
