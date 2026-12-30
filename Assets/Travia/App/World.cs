using System;
using System.Collections.Generic;
using System.Globalization;
using Travia.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Travia
{
    /// <summary>What a screen wants to see behind it.</summary>
    public struct StageView { public float Focus, Size; public int Region; public string Show; public float Turn; public Mood Mood; public bool Podium; }

    /// <summary>The 3D side of the game: the journey map and one small place for each region.</summary>
    public sealed class World : MonoBehaviour
    {
        public const float Gap = 3.2f, Home = -2.1f; const float Curve = .0042f; const int N = Journey.Levels;
        static readonly string[] Places = { "coast", "desert", "city", "countryside" };
        Dictionary<string, Mesh> _models; Material _matte, _shiny, _puff, _sea; readonly Dictionary<string, Material> _paint = new Dictionary<string, Material>(); Shader _world, _light; Texture2D _numbers;
        public Camera Cam { get; private set; } public Camel Camel { get; private set; }
        Transform _map, _stage, _scroller, _podium; readonly Transform[] _places = new Transform[4]; readonly Dictionary<string, Transform> _shows = new Dictionary<string, Transform>(); Transform _show; string _showName;
        sealed class Item { public Transform T; public float Z, Reach; public bool On = true, Near = true; public Renderer[] R; } readonly List<Item> _items = new List<Item>(); sealed class Float { public Transform T; public Vector3 P; } readonly List<Float> _clouds = new List<Float>(), _boats = new List<Float>();
        sealed class Node { public Transform T; public Material Rim, Top; public GameObject[] Stars; public int State = -1; } readonly Node[] _nodes = new Node[N]; Transform _pulse; Material _pulseMat;
        public bool OnMap { get; private set; } int _level; float _scroll, _speed; bool _drag; (int a, int b, float k)? _walk; StageView _view; float _focus = .4f, _size = .4f, _spin, _time; Mesh _confetti; GameObject _confettiObject; Bit[] _bits; float _partyEnd = -99;
        struct Bit { public Vector3 P, V; public float R; public Color32 C; } readonly Vector3[] _cv = new Vector3[Bits * 4]; const int Bits = 170; int _w, _h; float _k;

        // ---------- making things ----------
        public void Build()
        {
            _world = Resources.Load<Shader>("Shaders/World"); _light = Resources.Load<Shader>("Shaders/Light"); _numbers = Resources.Load<Texture2D>("Models/numbers"); _models = Shapes.ReadModels(Resources.Load<TextAsset>("Models/models").bytes);
            _matte = Mat(0); _shiny = Mat(.9f); _puff = Paint("#ffffff", 0); _puff = new Material(_puff); _puff.SetColor("_Emit", new Color(.62f, .8f, .93f) * .42f); _sea = Mat(.35f); _sea.SetFloat("_Wave", 1);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(transform, false); sun.transform.forward = new Vector3(-9, -13, 9); sun.color = Color.white; sun.intensity = 1; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; sun.shadowNormalBias = .5f; sun.shadowBias = .3f; RenderSettings.sun = sun; RenderSettings.fog = false;
            Cam = new GameObject("Camera").AddComponent<Camera>(); Cam.transform.SetParent(transform, false); Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color32(143, 210, 255, 255); Cam.nearClipPlane = .3f; Cam.farClipPlane = 90; Cam.allowHDR = false;
            var sky = Shapes.Make("sky", new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) }, null, null, null, new[] { 0, 1, 2, 0, 2, 3 }, true); sky.bounds = new Bounds(Vector3.zero, Vector3.one * 9999); var skyObject = Solid("Sky", sky, new Material(Resources.Load<Shader>("Shaders/Sky")), transform, false); skyObject.GetComponent<Renderer>().receiveShadows = false;
            _map = Child("Map", transform); _stage = Child("Stage", transform); ReadLayout(); BuildNodes(); BuildStage(); Camel = new Camel(this); BuildConfetti(); _map.gameObject.SetActive(false); _stage.gameObject.SetActive(false);
        }
        static Transform Child(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
        Material Mat(float gloss) { var m = new Material(_world); m.SetFloat("_Gloss", gloss); return m; }
        public Material Paint(string colour, float gloss) { string k = colour + gloss; if (_paint.TryGetValue(k, out var m)) return m; ColorUtility.TryParseHtmlString(colour, out var c); m = Mat(gloss); m.SetFloat("_UseVertex", 0); m.SetColor("_Color", c); return _paint[k] = m; }
        public Material Light(Color c, float gloss, bool vertex = false) { var m = new Material(_light); m.SetColor("_Color", c); m.SetFloat("_Gloss", gloss); m.SetFloat("_UseVertex", vertex ? 1 : 0); return m; }
        public GameObject Solid(string n, Mesh m, Material mat, Transform at, bool cast = true)
        {
            var o = new GameObject(n); o.transform.SetParent(at, false); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return o;
        }
        public GameObject Prop(string k, Transform at)
        {
            bool cloud = k.StartsWith("cloud"); var o = Solid(k, _models[k + ".m"], cloud ? _puff : _matte, at, !cloud); if (_models.TryGetValue(k + ".g", out var g)) Solid(k + " shine", g, _shiny, o.transform); return o;
        }

        // ---------- the land ----------
        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static float Noise(float x, float z) => .5f + .25f * (Mathf.Sin(x * .9f - z * .55f) + Mathf.Cos(-z * .42f - x * .7f + 2));
        static readonly float[] Rough = { .5f, 1.5f, .1f, .9f }; static readonly Color[] LandA = Colours("#ffe2a0", "#f9bb68", "#f1e3c8", "#93d868"), LandB = Colours("#ffd07c", "#eda04e", "#e2d0ae", "#6fc452"); static readonly Color Wet = Colours("#dfae66")[0], Foam = Color.white, Aqua = Colours("#58e0dc")[0], Deep = Colours("#1597df")[0];
        static Color[] Colours(params string[] s) => Array.ConvertAll(s, x => { ColorUtility.TryParseHtmlString(x, out var c); return c; });
        static Vector4 Weight(float z) { float i = z / Gap + .5f, a = Step(7.5f, 8.7f, i), b = Step(14.5f, 15.7f, i), c = Step(22.5f, 23.7f, i); return new Vector4(1 - a, a - b, b - c, c); }
        static float Shore(float z) => 2.15f - Mathf.Sin(z * .5f) * .3f + 14 * (1 - Weight(z).x);
        static float MapHeight(float x, float z) { var g = Weight(z); return Step(2.6f, 8, Mathf.Abs(x)) * Noise(x, z) * (g.x * .5f + g.y * 1.5f + g.z * .1f + g.w * .9f) - Step(0, 1.3f, x - Shore(z)) * 1.3f; }
        static Color MapColour(float x, float z, float y) { var g = Weight(z); float m = Noise(x * 1.7f, z * 1.6f); var c = new Color(0, 0, 0, 1); for (int j = 0; j < 4; j++) c += g[j] * Color.Lerp(LandB[j], LandA[j], m); if (g.x > .5f && x > 0) c = Color.Lerp(c, Wet, Step(.02f, -.14f, y)); c.a = 1; return c; }
        static float StageShore(float z) => 2 - .2f * Mathf.Sin(z * .6f) + Mathf.Max(-z, -30) * .045f;
        static Color Water(float x, float z, float shore) { float d = x - shore - .1f * Mathf.Sin(z * 2.3f); return Color.Lerp(Color.Lerp(Aqua, Deep, Step(.6f, 5, d)), Foam, 1 - Step(.3f, .42f, d)); }
        void Ground(Transform at, string name, float x0, float x1, float z0, float z1, int nx, int nz, Func<float, float, float> height, Func<float, float, float, Color> colour, Material mat)
        {
            var p = new Vector3[(nx + 1) * (nz + 1)]; var n = new Vector3[p.Length]; var c = new Color32[p.Length]; var t = new int[nx * nz * 6]; const float e = .05f; int k = 0;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz), y = height(x, z); int q = j * (nx + 1) + i; p[q] = new Vector3(x, y, z); n[q] = new Vector3(height(x - e, z) - height(x + e, z), 2 * e, height(x, z - e) - height(x, z + e)).normalized; c[q] = colour(x, z, y); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int q = j * (nx + 1) + i; t[k++] = q; t[k++] = q + nx + 1; t[k++] = q + 1; t[k++] = q + 1; t[k++] = q + nx + 1; t[k++] = q + nx + 2; }
            var o = Solid(name, Shapes.Make(name, p, n, c, null, t), mat, at, false); if (at == _scroller) Add(o.transform, (z0 + z1) / 2 , (z1 - z0) / 2);
        }
        void Add(Transform t, float z, float reach = 0) { _items.Add(new Item { T = t, Z = z, R = t.GetComponentsInChildren<Renderer>(true), Near = true, On = true, Reach = reach }); }

        // ---------- places from layout.txt ----------
        void ReadLayout()
        {
            Transform at = null; bool map = false; var stones = new List<(Vector3 p, float r, Color32 c)>(); _scroller = Child("Scroller", _map); var stone = _models["stone.m"]; Vector3[] sp; Vector3[] sn; int[] st;
            { var keep = Shapes.ReadModels(Resources.Load<TextAsset>("Models/models").bytes, "stone.m", true)["stone.m"]; sp = keep.vertices; sn = keep.normals; st = keep.triangles; Destroy(keep); }
            for (int k = 0; k * 32 < (N + 9) * Gap + 12; k++) { float z0 = -12 + k * 32, z1 = Mathf.Min(z0 + 32, (N + 9) * Gap); Ground(_scroller, "Land", -20, 20, z0, z1, 74, Mathf.CeilToInt((z1 - z0) / .42f), MapHeight, MapColour, _matte); }
            Ground(_scroller, "Sea", 1, 26, -14, 9.5f * Gap, 60, 90, (x, z) => -.17f, (x, z, y) => Water(x, z, Shore(z)), _sea);
            foreach (var line in Resources.Load<TextAsset>("Models/layout").text.Split('\n'))
            {
                var a = line.Trim().Split(' '); if (a.Length < 2) continue;
                if (a[0] == "=") { Pave(); map = a[1] == "map"; if (map) at = _scroller; else { int i = Array.IndexOf(Places, a[1]); at = _places[i] = Child(a[1], _stage); StageGround(i, at); } continue; }
                if (a[0] == "s") { ColorUtility.TryParseHtmlString(a[5], out var c); stones.Add((new Vector3(F(a[1]), F(a[2]), F(a[3])), F(a[4]), c)); if (map && stones.Count == 160) Pave(); continue; }
                var o = Prop(a[1], at).transform; o.localPosition = new Vector3(F(a[2]), F(a[3]), F(a[4])); o.localRotation = Quaternion.Euler(0, F(a[5]), 0); o.localScale = Vector3.one * F(a[6]); if (a[1] == "dhow") _boats.Add(new Float { T = o, P = o.localPosition }); if (a[1].StartsWith("cloud")) _clouds.Add(new Float { T = o, P = o.localPosition }); if (map) Add(o, F(a[4]));
            }
            Pave();
            void Pave()
            {
                if (stones.Count == 0) return; int n = sp.Length, m = st.Length; var p = new Vector3[n * stones.Count]; var q = new Vector3[p.Length]; var c = new Color32[p.Length]; var t = new int[m * stones.Count];
                for (int i = 0; i < stones.Count; i++) { var r = Quaternion.Euler(0, stones[i].r, 0); for (int j = 0; j < n; j++) { p[i * n + j] = stones[i].p + r * sp[j]; q[i * n + j] = r * sn[j]; c[i * n + j] = stones[i].c; } for (int j = 0; j < m; j++) t[i * m + j] = st[j] + i * n; }
                var o = Solid("Stones", Shapes.Make("stones", p, q, c, null, t), _matte, at, false); if (map) Add(o.transform, stones[stones.Count / 2].p.z, 5); stones.Clear();
            }
            static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        }
        void StageGround(int i, Transform at)
        {
            float rough = i == 0 ? .5f : i == 1 ? 1.6f : i == 2 ? .1f : 1; Ground(at, "Land", -26, 26, -20, 40, 70, 75, (x, z) => Step(3.5f, 14, Mathf.Abs(x)) * Noise(x, z) * rough - (i == 0 ? Step(0, 1.3f, x - StageShore(z)) * 1.2f : 0), (x, z, y) => { var c = Color.Lerp(LandB[i], LandA[i], Noise(x * 1.7f, z * 1.6f)); return i == 0 && x > 0 ? Color.Lerp(c, Wet, Step(.02f, -.14f, y)) : c; }, _matte);
            if (i == 0) Ground(at, "Sea", .2f, 30, -20, 44, 60, 74, (x, z) => -.17f, (x, z, y) => Water(x, z, StageShore(z)), _sea);
        }

        // ---------- level buttons ----------
        void BuildNodes()
        {
            var rim = Shapes.Lathe("rim", 48, true, new Vector2(0, 0), new Vector2(.6f, 0), new Vector2(.7f, .05f), new Vector2(.74f, .14f), new Vector2(.7f, .23f), new Vector2(.63f, .27f), new Vector2(.6f, .25f)); var top = Shapes.Lathe("top", 48, false, new Vector2(.61f, .235f), new Vector2(.6f, .285f), new Vector2(0, .285f));
            for (int i = 0; i < N; i++)
            {
                var n = new Node { T = Child("Level " + (i + 1), _scroller), Rim = Mat(.25f), Top = Mat(.12f), Stars = new GameObject[3] }; n.T.localPosition = new Vector3(PathX(i), .24f, i * Gap); n.T.localRotation = Quaternion.Euler(-24, 0, 0); n.Rim.SetFloat("_UseVertex", 0); n.Top.SetFloat("_UseVertex", 0); n.Top.SetTexture("_MainTex", _numbers); n.Top.SetVector("_Cell", new Vector4(i % 6, 4 - i / 6, 0, .75f)); Solid("Rim", rim, n.Rim, n.T); Solid("Top", top, n.Top, n.T);
                for (int s = 0; s < 3; s++) { n.Stars[s] = Solid("Star", Shapes.Star, _matte, n.T, false); n.Stars[s].transform.localPosition = new Vector3(-.26f + s * .26f, .292f, -.33f); n.Stars[s].transform.localScale = Vector3.one * .125f; } _nodes[i] = n; Add(n.T, i * Gap);
            }
            const int Seg = 44; var p = new Vector3[Seg * 2]; var t = new int[Seg * 6]; for (int i = 0; i < Seg; i++) { float g = i * Mathf.PI * 2 / Seg; p[i * 2] = new Vector3(Mathf.Cos(g) * .78f, 0, Mathf.Sin(g) * .78f); p[i * 2 + 1] = p[i * 2] * (.92f / .78f); int a = i * 2, b = (i + 1) % Seg * 2; t[i * 6] = a; t[i * 6 + 1] = b; t[i * 6 + 2] = a + 1; t[i * 6 + 3] = a + 1; t[i * 6 + 4] = b; t[i * 6 + 5] = b + 1; }
            _pulseMat = Light(Color.white, 0); _pulse = Solid("Pulse", Shapes.Make("pulse", p, null, null, null, t), _pulseMat, _scroller, false).transform;
        }
        void PaintNodes(IReadOnlyList<int> stars)
        {
            for (int i = 0; i < N; i++)
            {
                var n = _nodes[i]; int kind = i < _level ? 0 : i == _level ? 1 : 2, st = i < stars.Count ? stars[i] : 0, key = kind * 10 + st; if (n.State == key) continue; n.State = key; n.Rim.SetColor("_Color", Hex(kind == 0 ? "#f09a00" : kind == 1 ? "#f57600" : "#a7c9e6")); n.Top.SetColor("_Color", Hex(kind == 2 ? "#ffffff" : "#ffb81e")); n.Top.SetColor("_Ink", Hex(kind == 0 ? "#7a3f00" : kind == 1 ? "#7a3500" : "#2f5f92"));
                var c = n.Top.GetVector("_Cell"); c.z = kind == 0 ? -.1f : 0; c.w = kind == 0 ? .62f : .75f; n.Top.SetVector("_Cell", c); n.T.localScale = Vector3.one * (kind == 1 ? 1.12f : 1); for (int s = 0; s < 3; s++) { n.Stars[s].SetActive(kind == 0); n.Stars[s].GetComponent<Renderer>().sharedMaterial = Paint(s < st ? "#ffffff" : "#d99400", 0); }
            }
        }
        static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
        static float PathX(int i) => Mathf.Sin(i * 1.02f + .4f) * 1.05f; static Vector3 StandAt(int i) => new Vector3(PathX(i) + (PathX(i) > 0 ? -1.25f : 1.25f), 0, i * Gap - .8f); static float Rest(int i) => PathX(i) > 0 ? -.75f : .75f;

        // ---------- the stage ----------
        void BuildStage()
        {
            _podium = Child("Podium", _stage); Solid("White", Shapes.Lathe("podium", 56, false, new Vector2(1.27f, .03f), new Vector2(1.27f, .2f), new Vector2(1.2f, .24f), new Vector2(0, .24f)), Paint("#ffffff", .2f), _podium); Solid("Gold", Shapes.Lathe("podium2", 56, false, new Vector2(1.47f, 0), new Vector2(1.47f, .08f), new Vector2(1.42f, .13f), new Vector2(1.2f, .13f)), Paint("#ffc629", .4f), _podium);
            var clouds = new[] { (-3.6f, 4.6f, 13f, 1.1f), (4.4f, 3.6f, 16f, 1.2f), (-6f, 7.6f, 18f, 1.7f), (6.5f, 3.9f, 20f, 1.4f), (1.2f, 11.5f, 20f, 1.5f) }; for (int i = 0; i < clouds.Length; i++) { var (x, y, z, s) = clouds[i]; var c = Prop(i % 2 == 0 ? "cloud2" : "cloud", _stage).transform; c.localPosition = new Vector3(x, y, z); c.localScale = Vector3.one * s; _clouds.Add(new Float { T = c, P = c.localPosition }); }
        }
        Transform MakeShow(string name)
        {
            var root = Child("Show " + name, _stage); if (name == "medal") { var m = Prop("medal", root).transform; m.localPosition = Vector3.up * 1.85f; return root; }
            if (Pictures.Models.TryGetValue(name, out var p)) { var m = Prop(p.model, root).transform; m.localScale = Vector3.one * p.size; if (name == "daruur") m.localPosition = Vector3.up * 1.7f; return root; }
            if (!Pictures.Flags.TryGetValue(name, out var spec)) return root;
            const int X = 28, Y = 10; var v = new Vector3[(X + 1) * (Y + 1)]; var uv = new Vector2[v.Length]; var t = new int[X * Y * 6]; int k = 0; for (int j = 0; j <= Y; j++) for (int i = 0; i <= X; i++) { uv[j * (X + 1) + i] = new Vector2(i / (float)X, j / (float)Y); v[j * (X + 1) + i] = new Vector3(i * 2.4f / X, j * 1.6f / Y, 0); }
            for (int j = 0; j < Y; j++) for (int i = 0; i < X; i++) { int q = j * (X + 1) + i; t[k++] = q; t[k++] = q + X + 1; t[k++] = q + 1; t[k++] = q + 1; t[k++] = q + X + 1; t[k++] = q + X + 2; }
            var mat = Mat(0); mat.SetFloat("_UseVertex", 0); mat.SetFloat("_Wave", 2); mat.SetFloat("_Cull", 0); mat.SetTexture("_MainTex", Shapes.Flag(spec)); Solid("Cloth", Shapes.Make("flag", v, null, null, uv, t), mat, root).transform.localPosition = new Vector3(-1.15f, 1.25f, 0);
            var pole = Solid("Pole", Shapes.Cylinder, Paint("#ffffff", .3f), root).transform; pole.localScale = new Vector3(.05f, 3, .05f); pole.localPosition = new Vector3(-1.2f, 1.5f, 0); var knob = Solid("Knob", Shapes.Ball, Paint("#ffc629", .6f), root).transform; knob.localScale = Vector3.one * .1f; knob.localPosition = new Vector3(-1.2f, 3.05f, 0); return root;
        }
        void BuildConfetti()
        {
            var t = new int[Bits * 6]; for (int i = 0; i < Bits; i++) { int q = i * 4, k = i * 6; t[k] = q; t[k + 1] = q + 1; t[k + 2] = q + 2; t[k + 3] = q + 2; t[k + 4] = q + 1; t[k + 5] = q + 3; }
            _confetti = new Mesh { name = "confetti" }; _confetti.MarkDynamic(); _confetti.vertices = _cv; _confetti.triangles = t; var pal = new Color32[] { Hex("#ffc629"), Hex("#ff7a1a"), Hex("#ffffff"), Hex("#1f7fe0"), Hex("#ff5a7a") }; var c = new Color32[Bits * 4]; for (int i = 0; i < c.Length; i++) c[i] = pal[i / 4 % 5]; _confetti.colors32 = c; _confetti.bounds = new Bounds(Vector3.up * 2, Vector3.one * 30); _bits = new Bit[Bits]; _confettiObject = Solid("Confetti", _confetti, Light(Color.white, 0, true), _stage, false); _confettiObject.SetActive(false);
        }

        // ---------- what the screens ask for ----------
        public void ShowMap(int level, IReadOnlyList<int> stars, int from = -1)
        {
            bool was = OnMap; OnMap = true; _level = level; PaintNodes(stars); _map.gameObject.SetActive(true); _stage.gameObject.SetActive(false); Shader.SetGlobalVector("_TraviaFog", new Vector4(24, 50, Curve, 0)); Camel.Root.gameObject.SetActive(true); Camel.Root.SetParent(_scroller, false); Camel.Root.localScale = Vector3.one * .8f; int i = Mathf.Min(level, N - 1);
            if (from >= 0 && from < i) { _walk = (from, i, 0); Camel.Act(Mood.Walk); } else { _walk = null; Camel.Root.localPosition = StandAt(i); Camel.Root.localRotation = Shapes.Turn(0, -Rest(i), 0); if (!was) _scroll = i * Gap + Home; Camel.Act(Mood.Idle); } _speed = 0; Ready();
        }
        public void ShowStage(StageView v)
        {
            bool jump = OnMap || !_stage.gameObject.activeSelf || v.Region != _view.Region; OnMap = false; _view = v; _spin = v.Turn; _map.gameObject.SetActive(false); _stage.gameObject.SetActive(true); Shader.SetGlobalVector("_TraviaFog", new Vector4(24, 60, Curve, 0)); Camel.Root.SetParent(_stage, false); Camel.Root.localScale = Vector3.one; Camel.Root.localPosition = new Vector3(0, v.Podium ? .24f : .05f, 0); Camel.Root.gameObject.SetActive(v.Show == null);
            _podium.gameObject.SetActive(v.Podium); for (int i = 0; i < 4; i++) _places[i].gameObject.SetActive(i == v.Region);
            if (_showName != v.Show) { if (_show) { foreach (var f in _show.GetComponentsInChildren<Renderer>()) if (f.sharedMaterial.GetFloat("_Wave") > 1.5f) { Destroy(f.sharedMaterial.GetTexture("_MainTex")); Destroy(f.sharedMaterial); Destroy(f.GetComponent<MeshFilter>().sharedMesh); } Destroy(_show.gameObject); } _show = null; _showName = v.Show; if (v.Show != null) _show = MakeShow(v.Show); }
            _partyEnd = Mathf.Min(_partyEnd, _time - 99); _confettiObject.SetActive(false); Camel.Act(v.Mood); if (jump) { _focus = v.Focus; _size = v.Size; } Ready();
        }
        /// <summary>Sets the camera at once. The screens change after Update, so the first picture would still use the old one.</summary>
        void Ready() { _w = 0; Frame(0); if (OnMap) TickMap(0); else TickStage(0); }
        /// <summary>Puts the subject in the free space of the screen: middle at `focus` of the height, filling `size` of it.</summary>
        public void Fit(float focus, float size, bool now = false) { _view.Focus = focus; _view.Size = size; if (now) { _focus = focus; _size = size; _w = 0; } }
        public void ScrollTo(int level) { _scroll = level * Gap + Home; _speed = 0; }
        public int At => Mathf.Clamp(Mathf.RoundToInt((_scroll - Home) / Gap), 0, N - 1); public bool Walking => OnMap && _walk != null;
        public void Party() { _confettiObject.SetActive(true); _partyEnd = _time + 3; for (int i = 0; i < Bits; i++) _bits[i] = new Bit { P = new Vector3((UnityEngine.Random.value - .5f) * 1.5f, 1.6f, .4f - UnityEngine.Random.value * 2), V = new Vector3((UnityEngine.Random.value - .5f) * 5, 3 + UnityEngine.Random.value * 5, UnityEngine.Random.value - .5f), R = 2 + UnityEngine.Random.value * 5 }; }
        /// <summary>A small burst for a right answer.</summary>
        public void Sparkle() { if (OnMap) return; Party(); _partyEnd = _time - 4.4f; for (int i = 0; i < Bits; i++) if (i % 3 != 0) _bits[i].P.y = -50; else _bits[i].V *= .7f; }

        public void Drag(bool on, bool rested = false) { _drag = on; if (on || rested) _speed = 0; }
        /// <summary>Moves with the finger. Distances are parts of the screen height, seconds since the last move.</summary>
        public void Pull(float dx, float dy, float dt) { if (OnMap) { if (_walk != null) return; _scroll += dy * 15; if (dt > 0) _speed = Mathf.Lerp(_speed, dy * 15 / dt, .5f); } else _spin -= dx * 9; }
        /// <summary>The level button at a point (0 to 1 from the bottom left), or -1.</summary>
        public int Pick(Vector2 at)
        {
            if (!OnMap) return -1; int best = -1; float bd = .058f, aspect = Cam.aspect; for (int i = 0; i < N; i++) { var p = _nodes[i].T.position + Vector3.up * .11f; if (p.z < -7 || p.z > 40) continue; float f = Mathf.Max(0, p.z - 2); p.y -= Curve * f * f; var s = Cam.WorldToViewportPoint(p); if (s.z <= 0) continue; float d = new Vector2((s.x - at.x) * aspect, s.y - at.y).magnitude; if (d < bd) { bd = d; best = i; } } return best;
        }

        // ---------- every frame ----------
        public void Tick(float dt)
        {
            dt = Mathf.Min(dt, .05f); _time += dt; Camel.Tick(dt); Frame(dt);
            foreach (var c in _clouds) if (c.T.gameObject.activeInHierarchy) c.T.localPosition = c.P + Vector3.right * Mathf.Sin(_time * .2f + c.P.z) * .5f; foreach (var b in _boats) if (b.T.gameObject.activeInHierarchy) { b.T.localPosition = new Vector3(b.P.x, -.12f + Mathf.Sin(_time * 1.6f + b.P.z) * .05f, b.P.z); var e = b.T.localEulerAngles; b.T.localRotation = Quaternion.Euler(0, e.y, Mathf.Sin(_time * 1.3f + b.P.z) * 2.9f); }
            if (OnMap) TickMap(dt); else TickStage(dt);
        }
        void TickMap(float dt)
        {
            if (!_drag) { _scroll += _speed * dt; _speed *= Mathf.Exp(-4 * dt); }
            if (_walk is (int a, int b, float k)) { k = Mathf.Min(1, k + dt / 2); var p = StandAt(a); var q = StandAt(b); Camel.Root.localPosition = new Vector3(Mathf.Lerp(p.x, q.x, Step(.1f, .9f, k)), 0, Mathf.Lerp(p.z, q.z, k)); Camel.Root.localRotation = Quaternion.LookRotation(new Vector3(p.x - q.x, 0, p.z - q.z)); _scroll = Mathf.Lerp(a, b, k) * Gap + Home; _walk = (a, b, k); if (k >= 1) { _walk = null; Camel.Root.localRotation = Shapes.Turn(0, -Rest(b), 0); Camel.Act(Mood.Cheer); } }
            _scroll = Mathf.Clamp(_scroll, -1, (N - 1) * Gap); _scroller.localPosition = new Vector3(0, 0, -_scroll);
            foreach (var i in _items) { float z = i.Z - _scroll; bool on = z - i.Reach < 42 && z + i.Reach > -9, near = z < 17; if (on != i.On) { i.On = on; i.T.gameObject.SetActive(on); } if (near != i.Near && i.Reach == 0) { i.Near = near; foreach (var r in i.R) if (r.sharedMaterial != _puff) r.shadowCastingMode = near ? ShadowCastingMode.On : ShadowCastingMode.Off; } }
            float u = Mathf.Repeat(_time, 1.6f) / 1.6f; int at = Mathf.Min(_level, N - 1); _pulse.localPosition = new Vector3(PathX(at), .07f, at * Gap); _pulse.localScale = Vector3.one * (1.1f + u * .5f); _pulseMat.SetColor("_Color", new Color(1, 1, 1, 1 - u));
        }
        void TickStage(float dt)
        {
            Camel.Root.localRotation = Shapes.Turn(0, _spin, 0);
            if (_show) { bool flag = Pictures.Flags.ContainsKey(_showName), medal = _showName == "medal"; if (!flag) _show.localRotation = Quaternion.Euler(0, Mathf.Sin(_time * (medal ? 1.4f : .8f)) * (medal ? 34 : 28), 0); _show.localPosition = Vector3.up * (medal ? Mathf.Sin(_time * 2) * .07f : 0); }
            if (!_confettiObject.activeSelf) return; if (_time > _partyEnd + 6) { _confettiObject.SetActive(false); return; }
            for (int i = 0; i < Bits; i++)
            {
                ref var b = ref _bits[i]; b.V.y = Mathf.Max(b.V.y - 5 * dt, -1.3f); b.V.x *= 1 - .9f * dt; b.P += b.V * dt; if (b.P.y < -.2f && b.P.y > -9 && _time < _partyEnd) { b.P.y = 5.5f; b.P.x = (UnityEngine.Random.value - .5f) * 4.5f; }
                var r = Quaternion.Euler(_time * b.R * 57, _time * b.R * 40, i * 57); var at = b.P + Vector3.right * Mathf.Sin(_time * 2 + i) * .08f; Vector3 x = r * new Vector3(.055f, 0, 0), y = r * new Vector3(0, .085f, 0); _cv[i * 4] = at - x - y; _cv[i * 4 + 1] = at - x + y; _cv[i * 4 + 2] = at + x - y; _cv[i * 4 + 3] = at + x + y;
            }
            _confetti.vertices = _cv;
        }
        void Frame(float dt)
        {
            int w = Cam.pixelWidth, h = Cam.pixelHeight; if (w < 1 || h < 1) return; float k = 1 - Mathf.Exp(-9 * dt); bool still = Mathf.Abs(_view.Focus - _focus) + Mathf.Abs(_view.Size - _size) < .0005f; if (w == _w && h == _h && (OnMap || still)) return; _w = w; _h = h; if (!still && !OnMap) { _focus = Mathf.Lerp(_focus, _view.Focus, k); _size = Mathf.Lerp(_size, _view.Size, k); }
            float up; Cam.aspect = w / (float)h; if (OnMap) { Cam.fieldOfView = 43; Cam.transform.localPosition = new Vector3(0, 6.3f, -8.4f); Cam.transform.LookAt(transform.TransformPoint(new Vector3(0, .7f, 4.6f))); up = .075f; }
            else { Cam.fieldOfView = 32; float q = 2 * Mathf.Tan(16 * Mathf.Deg2Rad), d = Mathf.Max(3.3f / Mathf.Max(.1f, _size) / q, 3 / Cam.aspect / q); Cam.transform.localPosition = new Vector3(0, 1.5f + d * .13f, -d); Cam.transform.LookAt(transform.TransformPoint(new Vector3(0, 1.45f, 0))); up = .5f - _focus; }
            Cam.ResetProjectionMatrix(); var m = Cam.projectionMatrix; m.m12 = -2 * up; Cam.projectionMatrix = m;
        }
    }
}
