using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Travia
{
    /// <summary>Draws an icon from icons.txt (a small part of SVG). Its colour is the text colour, and it stays sharp at any size.</summary>
    public sealed class Icon : VisualElement
    {
        sealed class Shape { public List<Vector2[]> Subs = new List<Vector2[]>(); public List<bool> Closed = new List<bool>(); public Color? Fill; public bool HasFill = true, EvenOdd, HasStroke, Round; public Color? Stroke; public float Width = 1; }
        static Dictionary<string, List<Shape>> _all; readonly List<Shape> _shapes;
        public Icon(string name, float size = 24, string css = null) { AddToClassList("icon"); if (css != null) foreach (var c in css.Split(' ')) AddToClassList(c); style.width = size; style.height = size; pickingMode = PickingMode.Ignore; _all ??= Read(); _all.TryGetValue(name, out _shapes); if (_shapes == null) Debug.LogWarning("No icon called " + name); generateVisualContent += Draw; schedule.Execute(() => { if (resolvedStyle.color != _drawn) MarkDirtyRepaint(); }).Every(50); }
        Color _drawn; // a colour that changes slowly must be drawn again

        void Draw(MeshGenerationContext c)
        {
            if (_shapes == null) return; var p = c.painter2D; float k = contentRect.width / 24; if (!(k > 0)) return; var now = _drawn = resolvedStyle.color;
            foreach (var s in _shapes)
            {
                void Path() { p.BeginPath(); for (int i = 0; i < s.Subs.Count; i++) { var a = s.Subs[i]; p.MoveTo(a[0] * k); for (int j = 1; j + 2 < a.Length; j += 3) p.BezierCurveTo(a[j] * k, a[j + 1] * k, a[j + 2] * k); if (s.Closed[i]) p.ClosePath(); } }
                if (s.HasFill) { Path(); p.fillColor = s.Fill ?? now; p.Fill(s.EvenOdd ? FillRule.OddEven : FillRule.NonZero); }
                if (s.HasStroke) { Path(); p.strokeColor = s.Stroke ?? now; p.lineWidth = s.Width * k; p.lineCap = s.Round ? LineCap.Round : LineCap.Butt; p.lineJoin = LineJoin.Round; p.Stroke(); }
            }
        }

        static Dictionary<string, List<Shape>> Read()
        {
            var all = new Dictionary<string, List<Shape>>(); foreach (var line in Resources.Load<TextAsset>("Ui/icons").text.Split('\n'))
            {
                int bar = line.IndexOf('|'); if (bar < 1) continue; var list = new List<Shape>(); foreach (Match m in Regex.Matches(line, "<(path|circle|ellipse|rect)([^>]*?)/?>"))
                {
                    var a = new Dictionary<string, string>(); foreach (Match q in Regex.Matches(m.Groups[2].Value, "([a-z-]+)=\"([^\"]*)\"")) a[q.Groups[1].Value] = q.Groups[2].Value; float N(string n, float d = 0) => a.TryGetValue(n, out var v) ? float.Parse(v, CultureInfo.InvariantCulture) : d;
                    var s = new Shape(); if (a.TryGetValue("fill", out var f)) { if (f == "none") s.HasFill = false; else s.Fill = Hex(f); } if (a.TryGetValue("stroke", out var st)) { s.HasStroke = true; s.Stroke = st == "currentColor" ? (Color?)null : Hex(st); } s.Width = N("stroke-width", 1); s.EvenOdd = a.ContainsKey("fill-rule"); s.Round = a.ContainsKey("stroke-linecap");
                    if (m.Groups[1].Value == "path") Parse(a["d"], s); else if (m.Groups[1].Value == "rect") { float x = N("x"), y = N("y"), w = N("width"), h = N("height"), r = N("rx"); Parse(FormattableString.Invariant($"M{x + r} {y}H{x + w - r}A{r} {r} 0 0 1 {x + w} {y + r}V{y + h - r}A{r} {r} 0 0 1 {x + w - r} {y + h}H{x + r}A{r} {r} 0 0 1 {x} {y + h - r}V{y + r}A{r} {r} 0 0 1 {x + r} {y}Z"), s); }
                    else { float x = N("cx"), y = N("cy"), rx = N("rx", N("r")), ry = N("ry", N("r")); Parse(FormattableString.Invariant($"M{x - rx} {y}A{rx} {ry} 0 0 1 {x + rx} {y}A{rx} {ry} 0 0 1 {x - rx} {y}Z"), s); }
                    list.Add(s);
                }
                all[line.Substring(0, bar)] = list;
            }
            return all; static Color Hex(string h) => ColorUtility.TryParseHtmlString(h == "#fff" ? "#ffffff" : h, out var c) ? c : Color.magenta;
        }

        static void Parse(string d, Shape s)
        {
            var tok = Regex.Matches(d, "[a-zA-Z]|[-+]?(?:\\d+\\.\\d+|\\.\\d+|\\d+)"); int i = 0; char cmd = 'M'; Vector2 at = default, start = default, ctrl = default; List<Vector2> cur = null; float F() => float.Parse(tok[i++].Value, CultureInfo.InvariantCulture); bool More() => i < tok.Count && !char.IsLetter(tok[i].Value[0]);
            void Curve(Vector2 a, Vector2 b, Vector2 c) { if (cur == null) { cur = new List<Vector2> { at }; start = at; } cur.Add(a); cur.Add(b); cur.Add(c); ctrl = b; at = c; } void Line(Vector2 b) { Curve(Vector2.Lerp(at, b, 1 / 3f), Vector2.Lerp(at, b, 2 / 3f), b); ctrl = at; } void End(bool closed) { if (cur != null && cur.Count > 1) { s.Subs.Add(cur.ToArray()); s.Closed.Add(closed); } cur = null; }
            while (i < tok.Count)
            {
                if (char.IsLetter(tok[i].Value[0])) cmd = tok[i++].Value[0]; bool rel = char.IsLower(cmd); var o = rel ? at : Vector2.zero; Vector2 P() { float x = F(), y = F(); return o + new Vector2(x, y); }
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M': End(false); at = P(); start = ctrl = at; cur = new List<Vector2> { at }; cmd = rel ? 'l' : 'L'; break;
                    case 'L': Line(P()); break; case 'H': Line(new Vector2(o.x + F(), at.y)); break; case 'V': Line(new Vector2(at.x, o.y + F())); break;
                    case 'C': { var a = P(); var b = P(); Curve(a, b, P()); break; } case 'S': { var a = at * 2 - ctrl; var b = P(); Curve(a, b, P()); break; }
                    case 'A': { float rx = F(), ry = F(); F(); bool large = F() > 0, sweep = F() > 0; Arc(rx, ry, large, sweep, P()); break; }
                    case 'Z': End(true); at = start; ctrl = at; if (More()) return; break; default: Debug.LogWarning("Icon path: " + cmd); return;
                }
            }
            End(false);
            void Arc(float rx, float ry, bool large, bool sweep, Vector2 to)
            {
                if (rx < 1e-4f || ry < 1e-4f || (to - at).sqrMagnitude < 1e-8f) { Line(to); return; } var from = at; var h = (from - to) / 2; float q = h.x * h.x / (rx * rx) + h.y * h.y / (ry * ry); if (q > 1) { rx *= Mathf.Sqrt(q); ry *= Mathf.Sqrt(q); q = 1; }
                float g = Mathf.Sqrt(Mathf.Max(0, 1 / q - 1)) * (large == sweep ? -1 : 1); var m = new Vector2(g * rx * h.y / ry, -g * ry * h.x / rx); var c = (from + to) / 2 + m; float a0 = Mathf.Atan2((from.y - c.y) / ry, (from.x - c.x) / rx), a1 = Mathf.Atan2((to.y - c.y) / ry, (to.x - c.x) / rx), da = a1 - a0; if (sweep && da < 0) da += Mathf.PI * 2; if (!sweep && da > 0) da -= Mathf.PI * 2;
                int n = Mathf.CeilToInt(Mathf.Abs(da) / 1.6f); float e = da / n, l = 4 / 3f * Mathf.Tan(e / 4); for (int k = 0; k < n; k++) { float u = a0 + e * k, v = u + e; Vector2 On(float w) => c + new Vector2(Mathf.Cos(w) * rx, Mathf.Sin(w) * ry); Vector2 To(float w) => new Vector2(-Mathf.Sin(w) * rx, Mathf.Cos(w) * ry) * l; Curve(On(u) + To(u), On(v) - To(v), k == n - 1 ? to : On(v)); }
            }
        }
    }

    /// <summary>The round clock of a question.</summary>
    public sealed class Clock : VisualElement
    {
        readonly Label _n = new Label(); float _part = 1; bool _low; int _shown = -1;
        public Clock() { AddToClassList("clock"); pickingMode = PickingMode.Ignore; Add(_n); generateVisualContent += c => { var p = c.painter2D; var r = contentRect; p.lineWidth = 6; p.lineCap = LineCap.Round; p.strokeColor = _low ? new Color32(255, 75, 85, 255) : new Color32(28, 127, 224, 255); if (_part <= .002f) return; p.BeginPath(); p.Arc(r.center, r.width / 2 - 7, -90, -90 + 359.9f * _part); p.Stroke(); }; }
        /// <summary>Returns true when a new second below five begins.</summary>
        public bool Show(float left, float max) { int s = Mathf.Max(0, Mathf.CeilToInt(left)); _part = Mathf.Clamp01(left / max); bool was = _low; _low = s <= 5; if (was != _low) EnableInClassList("low", _low); MarkDirtyRepaint(); if (s == _shown) return false; bool tick = _shown > s && s <= 5 && s > 0; _shown = s; _n.text = s.ToString(); return tick; }
    }

    /// <summary>Short ways to make screen parts.</summary>
    public static class Kit
    {
        public static VisualElement Box(string css, params VisualElement[] kids) { var e = new VisualElement(); Css(e, css); foreach (var k in kids) if (k != null) e.Add(k); return e; }
        public static T Css<T>(T e, string css) where T : VisualElement { if (!string.IsNullOrEmpty(css)) foreach (var c in css.Split(' ')) e.AddToClassList(c); if (!(e is Button) && !(e is ScrollView)) e.pickingMode = PickingMode.Ignore; return e; }
        public static Label Text(string s, string css = null) => Css(new Label(Joined(s, css)) { enableRichText = false }, css);
        /// <summary>Keeps the last two words of a longer text together, so that no short word stands alone on the last line.</summary>
        static string Joined(string s, string css) { if (css == null || s == null || s.Length < 24) return s; string c = css.Split(' ')[0]; int i = s.LastIndexOf(' '); return (c == "q" || c == "p" || c == "title" || c == "say") && i > 0 && s.Length - i < 10 ? s.Substring(0, i) + "\u00a0" + s.Substring(i + 1) : s; }
        public static Button Tap(string css, Action act, params VisualElement[] kids) { var b = new Button { text = "" }; b.ClearClassList(); Css(b, css); foreach (var k in kids) if (k != null) b.Add(k); if (act != null) b.clicked += act; b.focusable = false; return b; }
        public static Button Big(string s, Action act, string css = null, string icon = null) => Tap("big " + css, act, icon == null ? null : new Icon(icon, 24), Text(s));
        public static VisualElement Gap(float grow = 1) { var e = Box(null); e.style.flexGrow = grow; return e; }
    }
}
