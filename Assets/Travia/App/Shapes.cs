using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Travia
{
    /// <summary>Loads the packed Blender models and makes the simple shapes. The design was drawn with z towards the viewer; Unity has z going away, so z is turned here.</summary>
    public static class Shapes
    {
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, -z);
        /// <summary>A turn as the design writes it (radians, x then y then z).</summary>
        public static Quaternion Turn(float x, float y, float z) => Quaternion.AngleAxis(-x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(z * Mathf.Rad2Deg, Vector3.forward);

        public static Dictionary<string, Mesh> ReadModels(byte[] b, string only = null, bool keep = false)
        {
            var all = new Dictionary<string, Mesh>(); int at = 0, count = Int(); for (int k = 0; k < count; k++)
            {
                int len = b[at++]; string name = System.Text.Encoding.ASCII.GetString(b, at, len); at += len; float s = BitConverter.ToSingle(b, at); at += 4; int n = Int(), m = Int(); if (only != null && name != only) { at += n * 12 + m * 2; continue; } var p = new Vector3[n]; var r = new Vector3[n]; var c = new Color32[n]; var t = new int[m];
                for (int i = 0; i < n; i++, at += 6) p[i] = V(Short(at) * s / 32767, Short(at + 2) * s / 32767, Short(at + 4) * s / 32767);
                for (int i = 0; i < n; i++, at += 3) r[i] = V((sbyte)b[at] / 127f, (sbyte)b[at + 1] / 127f, (sbyte)b[at + 2] / 127f).normalized;
                for (int i = 0; i < n; i++, at += 3) c[i] = new Color32(b[at], b[at + 1], b[at + 2], 255);
                for (int i = 0; i < m; i += 3, at += 6) { t[i] = BitConverter.ToUInt16(b, at); t[i + 1] = BitConverter.ToUInt16(b, at + 4); t[i + 2] = BitConverter.ToUInt16(b, at + 2); }
                all[name] = Make(name, p, r, c, null, t, keep);
            }
            return all; int Int() { int v = BitConverter.ToInt32(b, at); at += 4; return v; } short Short(int i) => BitConverter.ToInt16(b, i);
        }

        public static Mesh Make(string name, Vector3[] p, Vector3[] n, Color32[] c, Vector2[] uv, int[] t, bool keep = false)
        {
            var m = new Mesh { name = name }; if (p.Length > 65000) m.indexFormat = IndexFormat.UInt32; m.vertices = p; if (c != null) m.colors32 = c; if (uv != null) m.uv = uv; m.triangles = t; if (n != null) m.normals = n; else m.RecalculateNormals();
            // The rolling horizon lowers far things in the shader, so give Unity room below when it decides what is in view.
            m.RecalculateBounds(); var o = m.bounds; o.Encapsulate(o.min + Vector3.down * 9); m.bounds = o; m.UploadMeshData(!keep); return m;
        }

        /// <summary>Turns a side view (distance from the middle, height) into a round body. Sharp corners need the point twice.</summary>
        public static Mesh Lathe(string name, int seg, bool smooth, params Vector2[] side)
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var nn = new List<Vector3>(); int rows = side.Length - 1; float wide = 0; foreach (var q in side) wide = Mathf.Max(wide, q.x); var face = new Vector2[rows]; for (int i = 0; i < rows; i++) { var d = side[i + 1] - side[i]; face[i] = new Vector2(d.y, -d.x).normalized; }
            for (int i = 0; i < rows; i++)
            {
                Vector2 a = face[i], b = face[i]; if (smooth) { if (i > 0 && Vector2.Dot(face[i], face[i - 1]) > .3f) a = (face[i] + face[i - 1]).normalized; if (i < rows - 1 && Vector2.Dot(face[i], face[i + 1]) > .3f) b = (face[i] + face[i + 1]).normalized; }
                int o = p.Count; for (int k = 0; k <= seg; k++) { float g = k * Mathf.PI * 2 / seg, x = Mathf.Cos(g), z = Mathf.Sin(g); for (int j = 0; j < 2; j++) { var q = side[i + j]; var h = j == 0 ? a : b; p.Add(new Vector3(x * q.x, q.y, z * q.x)); nn.Add(new Vector3(x * h.x, h.y, z * h.x)); uv.Add(new Vector2(x * q.x / wide * .5f + .5f, z * q.x / wide * .5f + .5f)); } }
                for (int k = 0; k < seg; k++) { int q = o + k * 2; if (side[i].x > 0) { t.Add(q); t.Add(q + 1); t.Add(q + 2); } if (side[i + 1].x > 0) { t.Add(q + 1); t.Add(q + 3); t.Add(q + 2); } }
            }
            return Make(name, p.ToArray(), nn.ToArray(), null, uv.ToArray(), t.ToArray());
        }
        static Vector2[] Arc(int n, float from) { var a = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float g = Mathf.Lerp(from, Mathf.PI / 2, i / (float)n); a[i] = new Vector2(i == n ? 0 : Mathf.Cos(g), Mathf.Sin(g)); } if (from < -1.5f) a[0].x = 0; return a; }
        static Mesh _ball, _dome, _cyl, _cone, _ring, _box, _star;
        public static Mesh Ball => _ball ? _ball : _ball = Lathe("ball", 28, true, Arc(18, -Mathf.PI / 2)); public static Mesh Dome => _dome ? _dome : _dome = Lathe("dome", 36, true, Arc(12, 0));
        public static Mesh Cylinder => _cyl ? _cyl : _cyl = Lathe("cylinder", 40, false, new Vector2(0, -.5f), new Vector2(1, -.5f), new Vector2(1, .5f), new Vector2(0, .5f)); public static Mesh Cone => _cone ? _cone : _cone = Lathe("cone", 20, false, new Vector2(1, -.5f), new Vector2(0, .5f));
        public static Mesh Ring { get { if (_ring) return _ring; var s = new Vector2[13]; for (int i = 0; i <= 12; i++) { float g = i * Mathf.PI / 6; s[i] = new Vector2(1 + .14f * Mathf.Cos(g), .14f * Mathf.Sin(g)); } _ring = Lathe("ring", 40, true, s); return _ring; } }
        /// <summary>A cube with sides of one unit. Made here: Unity's own CreatePrimitive needs BoxCollider, which Unity may leave out of the phone build when no script names it.</summary>
        public static Mesh Box { get { if (_box) return _box; var p = new Vector3[24]; var t = new int[36]; for (int i = 0; i < 6; i++) { Vector3 n = Vector3.zero, u = Vector3.zero; n[i % 3] = i < 3 ? .5f : -.5f; u[(i + 1) % 3] = .5f; var v = Vector3.Cross(n, u) * 2; int q = i * 4, k = i * 6; p[q] = n - u - v; p[q + 1] = n + u - v; p[q + 2] = n + u + v; p[q + 3] = n - u + v; t[k] = t[k + 3] = q; t[k + 1] = q + 1; t[k + 2] = t[k + 4] = q + 2; t[k + 5] = q + 3; } return _box = Make("box", p, null, null, null, t); } }
        /// <summary>A flat star that lies on the ground, one unit from the middle to a point, the first point away from the viewer.</summary>
        public static Mesh Star { get { if (_star) return _star; var p = new Vector3[11]; var n = new Vector3[11]; var t = new int[30]; n[10] = Vector3.up; for (int i = 0; i < 10; i++) { float g = i * Mathf.PI / 5, r = i % 2 == 0 ? 1 : .46f; p[i] = new Vector3(Mathf.Sin(g) * r, 0, Mathf.Cos(g) * r); n[i] = Vector3.up; t[i * 3] = 10; t[i * 3 + 1] = i; t[i * 3 + 2] = (i + 1) % 10; } return _star = Make("star", p, n, null, null, t); } }

        /// <summary>Draws a flag from its short description (see Pictures.Flags).</summary>
        public static Texture2D Flag(string spec)
        {
            const int W = 384, H = 256; var px = new Color32[W * H]; foreach (var part in spec.Split('|'))
            {
                var a = part.Split(' '); var f = new float[a.Length]; for (int i = 1; i < a.Length - 1; i++) f[i] = float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture); ColorUtility.TryParseHtmlString("#" + a[a.Length - 1], out var col); Color32 c = col;
                int x0 = 0, x1 = W, y0 = 0, y1 = H; if (a[0] == "s" || a[0] == "c") { x0 = Mathf.Max(0, (int)((f[1] - f[3]) * W / 30) - 1); x1 = Mathf.Min(W, (int)((f[1] + f[3]) * W / 30) + 2); y0 = Mathf.Max(0, (int)((f[2] - f[3]) * H / 20) - 1); y1 = Mathf.Min(H, (int)((f[2] + f[3]) * H / 20) + 2); } // looking only where the shape is saves a short freeze on slow phones
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int hit = 0; for (int s = 0; s < 4; s++)
                    {
                        float u = (x + .25f + .5f * (s & 1)) * 30 / W, v = (y + .25f + .5f * (s >> 1)) * 20 / H; bool on;
                        if (a[0] == "r") on = u >= f[1] - .01f && u < f[1] + f[3] + .01f && v >= f[2] - .01f && v < f[2] + f[4] + .01f; else if (a[0] == "c") on = (u - f[1]) * (u - f[1]) + (v - f[2]) * (v - f[2]) < f[3] * f[3]; else if (a[0] == "t") on = u / f[1] < 1 - Mathf.Abs(v - 10) / 10;
                        else { float dx = u - f[1], dy = f[2] - v, g = Mathf.Repeat(Mathf.Atan2(dx, dy), Mathf.PI * .4f); if (g > Mathf.PI * .2f) g = Mathf.PI * .4f - g; float d = Mathf.Sqrt(dx * dx + dy * dy), px1 = d * Mathf.Cos(g), py1 = d * Mathf.Sin(g), ix = .382f * Mathf.Cos(Mathf.PI * .2f), iy = .382f * Mathf.Sin(Mathf.PI * .2f); on = (ix - 1) * py1 - iy * (px1 / f[3] - 1) * f[3] > 0; }
                        if (on) hit++;
                    }
                    if (hit > 0) { int k = (H - 1 - y) * W + x; px[k] = Color32.Lerp(px[k], c, hit / 4f); }
                }
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}
