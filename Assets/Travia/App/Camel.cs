using System.Collections.Generic;
using UnityEngine;

namespace Travia
{
    public enum Mood { Idle, Cheer, Dance, Sad, Walk, Wave }

    /// <summary>Geelle the camel: body parts, outfits and movements.</summary>
    public sealed class Camel
    {
        public readonly Transform Root; readonly Transform _rig, _head, _tail; readonly Transform[] _legs = new Transform[4]; readonly GameObject _hair; readonly GameObject[] _lids = new GameObject[2]; readonly Dictionary<string, GameObject> _wear = new Dictionary<string, GameObject>();
        Mood _mood; float _since, _blink = 2, _t;

        public Camel(World w)
        {
            Root = new GameObject("Camel").transform; _rig = new GameObject("Rig").transform; _rig.SetParent(Root, false); Part("c_body", 0, 0, 0); _head = Part("c_head", 0, 1.95f, .42f); _hair = w.Prop("c_hair", _head); _tail = Part("c_tail", 0, 1.05f, -.92f);
            for (int i = 0; i < 4; i++) _legs[i] = Part("c_leg" + i, i % 2 == 0 ? .24f : -.24f, .85f, i < 2 ? .02f : -.7f);
            for (int i = 0; i < 2; i++) { _lids[i] = Put(_head, Shapes.Ball, "#e8a35c", .1f, (i == 0 ? 1 : -1) * .212f, .482f, .378f, .184f, .196f, .148f); _lids[i].SetActive(false); }
            var g = Fit("koofi"); Put(g, Shapes.Cylinder, "#ffffff", 0, 0, .82f, .02f, .36f, .3f, .36f, -.12f); Hoop(g, "#ffc629", 0, .7f, .035f, .355f, .2f); Hoop(g, "#1f86ea", 0, .81f, .02f, .355f, .16f); Hoop(g, "#ffc629", 0, .92f, .005f, .35f, .16f);
            g = Fit("shades"); foreach (int s in new[] { 1, -1 }) { Put(g, Shapes.Ball, "#0e1928", 1, s * .215f, .48f, .47f, .2f, .16f, .07f, 0, s * .28f); Put(g, Shapes.Box, "#ff7a1a", .2f, s * .425f, .53f, .22f, .035f, .045f, .46f); } Put(g, Shapes.Box, "#ff7a1a", .2f, 0, .53f, .51f, .18f, .04f, .04f);
            g = Fit("cap"); Put(g, Shapes.Dome, "#1f86ea", .1f, 0, .62f, .03f, .44f, .4f, .44f, -.1f); Put(g, Shapes.Cylinder, "#ffffff", .1f, 0, .655f, .43f, .32f, .045f, .3f, .12f); Put(g, Shapes.Ball, "#ffffff", .1f, 0, 1.02f, -.01f, .05f, .05f, .05f); Put(g, Shapes.Ball, "#ffffff", .1f, 0, .83f, .405f, .09f, .09f, .035f, -.4f);
            g = Fit("crown"); Put(g, Shapes.Cylinder, "#ffc629", .7f, 0, .82f, .02f, .32f, .18f, .32f); for (int i = 0; i < 7; i++) { float a = i * .8976f + 1.571f, x = Mathf.Cos(a) * .27f, z = .02f + Mathf.Sin(a) * .27f; Put(g, Shapes.Cone, "#ffc629", .7f, x, 1.01f, z, .105f, .26f, .105f); Put(g, Shapes.Ball, i % 2 == 1 ? "#ff5a3c" : "#4aaef5", .9f, x, 1.15f, z, .045f, .045f, .045f); }
            g = Fit("space"); Hoop(g, "#ffffff", 0, -.08f, .08f, .44f, .8f); Hoop(g, "#ff7a1a", 0, -.16f, .07f, .44f, .4f); Put(g, Shapes.Cylinder, "#ffffff", .2f, .72f, .62f, .1f, .025f, .5f, .025f); Put(g, Shapes.Ball, "#ff7a1a", .3f, .72f, .9f, .1f, .07f, .07f, .07f);
            var glass = w.Solid("Glass", Shapes.Ball, w.Light(new Color(.67f, .88f, 1, .1f), .75f), g, false); glass.transform.localPosition = Shapes.V(0, .5f, .2f); glass.transform.localScale = Vector3.one * .8f;

            Transform Part(string k, float x, float y, float z) { var o = w.Prop(k, _rig).transform; o.localPosition = Shapes.V(x, y, z); return o; }
            Transform Fit(string id) { var o = new GameObject(id); o.transform.SetParent(_head, false); o.SetActive(false); _wear[id] = o; return o.transform; }
            GameObject Put(Transform at, Mesh m, string c, float gloss, float x, float y, float z, float sx, float sy, float sz, float rx = 0, float ry = 0) { var o = w.Solid(m.name, m, w.Paint(c, gloss), at); o.transform.localPosition = Shapes.V(x, y, z); o.transform.localScale = new Vector3(sx, sy, sz); o.transform.localRotation = Shapes.Turn(rx, ry, 0); return o; }
            // The design's rings stand upright and are tipped by 1.45; here they lie flat, so only the small rest is left.
            void Hoop(Transform at, string c, float x, float y, float z, float size, float thick) => Put(at, Shapes.Ring, c, .2f, x, y, z, size, thick, size, -.12f);
        }

        public void Dress(string id) { foreach (var k in _wear) k.Value.SetActive(k.Key == id); _hair.SetActive(id != "koofi" && id != "cap" && id != "crown"); }
        public void Act(Mood m) { _mood = m; _since = 0; } public Mood Now => _mood;

        public void Tick(float dt)
        {
            _t += dt; _since += dt; float t = _t, s = _since, y = 0, sq = 1, hx = Mathf.Sin(t * 1.7f) * .03f, hz = 0, hy = Mathf.Sin(t * .6f) * .1f, ry = 0, step = 0;
            switch (_mood)
            {
                case Mood.Cheer: { float u = Mathf.Repeat(s, .62f) / .62f; if (s < 1.24f) { y = Mathf.Sin(u * Mathf.PI) * .5f; sq = 1 + Mathf.Sin(u * Mathf.PI * 2) * .07f; hx = -.14f; ry = s < .62f ? 0 : u * u * (3 - 2 * u) * Mathf.PI * 2; } else _mood = Mood.Idle; break; }
                case Mood.Dance: y = Mathf.Abs(Mathf.Sin(t * 5)) * .2f; sq = 1 + Mathf.Sin(t * 10) * .03f; hz = Mathf.Sin(t * 5) * .15f; ry = Mathf.Sin(t * 2.5f) * .35f; step = .4f; break;
                case Mood.Sad: hx = .22f * Mathf.Clamp01(Mathf.Min(s * 4, (2.6f - s) * 4)); hy = Mathf.Sin(s * 11) * .28f * Mathf.Max(0, 1 - s); if (s > 2.6f) _mood = Mood.Idle; break;
                case Mood.Walk: step = .5f; y = Mathf.Abs(Mathf.Sin(t * 9)) * .06f; hx = Mathf.Sin(t * 9) * .05f; hy = 0; break;
                case Mood.Wave: hz = Mathf.Sin(s * 5) * .12f; hx = -.05f; if (s > 2.5f) _mood = Mood.Idle; break;
            }
            float by = sq + Mathf.Sin(t * 1.7f) * .008f, bx = 1 / Mathf.Sqrt(by); _rig.localPosition = new Vector3(0, y, 0); _rig.localScale = new Vector3(bx, by, bx); _rig.localRotation = Shapes.Turn(0, ry, 0); _head.localRotation = Shapes.Turn(hx, hy, hz); _tail.localRotation = Shapes.Turn(Mathf.Sin(t * 2.1f) * .06f, 0, Mathf.Sin(t * 3) * .28f);
            for (int i = 0; i < 4; i++) _legs[i].localRotation = Shapes.Turn(Mathf.Sin(t * 9 + (i == 0 || i == 3 ? 0 : Mathf.PI)) * step, 0, 0);
            _blink -= dt; if (_blink < -.13f) _blink = 1.8f + Random.value * 3; foreach (var l in _lids) if (l.activeSelf != _blink < 0) l.SetActive(_blink < 0);
        }
    }
}
