using System;
using System.Collections.Generic;

namespace Travia.Core
{
    /// <summary>The four subjects. Each one fills a region of the journey, in this order.</summary>
    public enum Subject { Juqraafi, Islaam, Adduunka, Dhaqan }

    public sealed class Question
    {
        public string Text; public string[] Answers; public bool TrueFalse; public Subject Subject;
        /// <summary>Name of a 3D picture (see Pictures), or null.</summary>
        public string Picture;
        /// <summary>Why somebody should check this question, or null.</summary>
        public string Check;
        public string Source; public int Line;
        /// <summary>The right answer is always the first one. Screens mix them.</summary>
        public string Right => Answers[0];
    }

    public sealed class QuestionBank
    {
        public const string Yes = "Run", No = "Been";
        public readonly List<Question> All = new List<Question>(); public readonly List<string> Problems = new List<string>();
        readonly List<Question>[] _by = { new List<Question>(), new List<Question>(), new List<Question>(), new List<Question>() };
        public IReadOnlyList<Question> Of(Subject s) => _by[(int)s];

        /// <summary>Reads suaalo.txt. A question with a mistake is left out and named in Problems, so one typing error never breaks the game.</summary>
        public static QuestionBank Read(string text, ICollection<string> pictures = null)
        {
            var b = new QuestionBank(); var lines = (text ?? "").Replace("\r", "").Split('\n'); Subject? subject = null; Question q = null; string right = null; var wrong = new List<string>(); var seen = new Dictionary<string, int>();
            for (int i = 0; i <= lines.Length; i++)
            {
                string l = i < lines.Length ? lines[i].Trim().Trim('\uFEFF') : "", v = l.Length > 1 ? l.Substring(1).Trim() : ""; if (l.StartsWith("//")) continue;
                if (l.StartsWith("==")) { Close(); string n = l.Trim('=', ' '); if (Enum.TryParse<Subject>(n, true, out var s) && char.IsLetter(n[0]) && Enum.IsDefined(typeof(Subject), s)) subject = s; else b.Problems.Add("Line " + (i + 1) + ": unknown subject '" + n + "'"); continue; }
                if (l.Length == 0) { Close(); continue; }
                if (l[0] == '*') { Close(); q = new Question { Text = v, Line = i + 1 }; continue; }
                if (q == null) { b.Problems.Add("Line " + (i + 1) + ": this line belongs to no question"); continue; }
                switch (l[0])
                {
                    case '+': if (right != null) { b.Problems.Add("Line " + (i + 1) + ": a second right answer"); q.Text = ""; } right = v; break;
                    case '-': wrong.Add(v); break;
                    case '@': q.Picture = v; break;
                    case '?': q.Check = v; break;
                    case '#': q.Source = v; break;
                    default: b.Problems.Add("Line " + (i + 1) + ": a line must start with * + - @ ? or #"); break;
                }
            }
            return b;

            string YesNo(string s) => string.Equals(s, Yes, StringComparison.OrdinalIgnoreCase) ? Yes : string.Equals(s, No, StringComparison.OrdinalIgnoreCase) ? No : s;
            void Close()
            {
                if (q == null) return; string bad = null; if (wrong.Count == 1) { right = YesNo(right); wrong[0] = YesNo(wrong[0]); } bool tf = wrong.Count == 1 && ((right == Yes && wrong[0] == No) || (right == No && wrong[0] == Yes));
                if (string.IsNullOrEmpty(q.Text)) bad = "the question is empty or has two right answers"; else if (subject == null) bad = "it stands before the first subject"; else if (string.IsNullOrEmpty(right)) bad = "the right answer (+) is missing";
                else if (!tf && wrong.Count != 3) bad = "it needs three wrong answers (-), or + Run / - Been"; else if (wrong.Exists(string.IsNullOrEmpty)) bad = "an answer is empty";
                else { var all = new HashSet<string>(wrong, StringComparer.OrdinalIgnoreCase) { right }; if (all.Count != wrong.Count + 1) bad = "two answers are the same"; }
                if (bad == null && q.Picture != null && pictures != null && !pictures.Contains(q.Picture)) bad = "there is no picture called '" + q.Picture + "'";
                string key = (q.Text + "|" + q.Picture).ToLowerInvariant(); if (bad == null && seen.TryGetValue(key, out int first)) bad = "the same question is on line " + first;
                if (bad != null) b.Problems.Add("Line " + q.Line + ": " + bad);
                else { seen[key] = q.Line; q.TrueFalse = tf; q.Subject = subject.Value; wrong.Insert(0, right); q.Answers = wrong.ToArray(); b.All.Add(q); b._by[(int)q.Subject].Add(q); }
                q = null; right = null; wrong = new List<string>();
            }
        }
    }

    /// <summary>Random numbers that are the same on every phone, so everybody gets the same daily quiz.</summary>
    public sealed class Rng
    {
        uint _s; public Rng(int seed) { _s = (uint)seed * 2654435769u + 1013904223u; if (_s == 0) _s = 1; Next(); Next(); }
        uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
        public int Below(int n) => (int)(Next() % (uint)n);
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public List<T> Mix<T>(IEnumerable<T> items) { var a = new List<T>(items); for (int i = a.Count - 1; i > 0; i--) { int j = Below(i + 1); (a[i], a[j]) = (a[j], a[i]); } return a; }
    }
}
