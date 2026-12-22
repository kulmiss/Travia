using System.Collections.Generic;

namespace Travia.Core
{
    /// <summary>All text of the app, read from qoraallo.txt (lines of "key = text").</summary>
    public static class Words
    {
        static Dictionary<string, string> _d = new Dictionary<string, string>(); public static IReadOnlyDictionary<string, string> All => _d;
        public static void Read(string text)
        {
            _d = new Dictionary<string, string>(); foreach (var raw in (text ?? "").Replace("\r", "").Split('\n')) { string l = raw.Trim().Trim('\uFEFF'); int e = l.IndexOf('='); if (l.Length == 0 || l[0] == '/' || e < 1) continue; _d[l.Substring(0, e).Trim()] = l.Substring(e + 1).Trim(); }
        }
        public static string T(string key) => _d.TryGetValue(key, out var s) ? s : key;
        public static string T(string key, params object[] with) { string s = T(key); for (int i = 0; i < with.Length; i++) s = s.Replace("{" + i + "}", with[i]?.ToString()); return s; }
    }
}
