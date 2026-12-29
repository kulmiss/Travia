using System;
using System.Collections.Generic;

namespace Travia.Core
{
    public sealed class Region { public int Index, From, To; public Subject Subject; public string Icon; public string Key => "region." + Index; public int Count => To - From; }

    /// <summary>The 30 levels, and which questions belong to each.</summary>
    public static class Journey
    {
        public const int Levels = 30, PerLevel = 10, PerDay = 5;
        public static readonly Region[] Regions = {
            new Region { Index = 0, From = 0, To = 8, Subject = Subject.Juqraafi, Icon = "boat" }, new Region { Index = 1, From = 8, To = 15, Subject = Subject.Islaam, Icon = "sun" },
            new Region { Index = 2, From = 15, To = 23, Subject = Subject.Adduunka, Icon = "city" }, new Region { Index = 3, From = 23, To = 30, Subject = Subject.Dhaqan, Icon = "tree" } };
        public static Region RegionOf(int level) { foreach (var r in Regions) if (level < r.To) return r; return Regions[Regions.Length - 1]; }

        /// <summary>Each level owns a slice of its subject, in the order of the file. So the file runs from easy to hard, and questions can be added or removed freely.</summary>
        public static List<Question> ForLevel(QuestionBank b, int level, Rng rng)
        {
            var r = RegionOf(level); var all = b.Of(r.Subject); int k = level - r.From, a = k * all.Count / r.Count, z = (k + 1) * all.Count / r.Count; var own = new List<Question>(); for (int i = a; i < z; i++) own.Add(all[i]);
            var list = rng.Mix(own); if (list.Count > PerLevel) list.RemoveRange(PerLevel, list.Count - PerLevel);
            if (list.Count < PerLevel) foreach (var q in rng.Mix(b.All)) { if (list.Count >= PerLevel) break; if (!list.Contains(q)) list.Add(q); }
            // Start gently: a question with four answers comes before a picture or true and false.
            int first = list.FindIndex(q => !q.TrueFalse && q.Picture == null); if (first > 0) (list[0], list[first]) = (list[first], list[0]);
            return list;
        }

        /// <summary>
        /// The same five questions for everybody on one day: one from each subject, and a second one from a subject that changes every day.
        /// Each subject is walked through in a mixed order, so a question comes back only after all others of its subject.
        /// </summary>
        public static List<Question> ForDay(QuestionBank b, int day)
        {
            var rng = new Rng(day); var list = new List<Question>(); int d = Math.Abs(day); foreach (Subject s in Enum.GetValues(typeof(Subject)))
            {
                var of = new Rng(7919 + (int)s).Mix(b.Of(s)); if (of.Count == 0) continue; int used = d + (d + 3 - (int)s) / 4; list.Add(of[used % of.Count]); if (d % 4 == (int)s && of.Count > 1) list.Add(of[(used + 1) % of.Count]);
            }
            for (int i = 0; i < 200 && list.Count < PerDay && b.All.Count > 0; i++) { var q = b.All[rng.Below(b.All.Count)]; if (!list.Contains(q)) list.Add(q); }
            return rng.Mix(list);
        }

        /// <summary>Easy questions for the first start: the first ones of the file that have four answers.</summary>
        public static List<Question> ForGuide(QuestionBank b)
        {
            var list = new List<Question>(); foreach (var s in new[] { Subject.Islaam, Subject.Juqraafi }) foreach (var q in b.Of(s)) if (!q.TrueFalse && q.Picture == null) { list.Add(q); break; }
            foreach (var q in b.Of(Subject.Adduunka)) if (q.TrueFalse) { list.Add(q); break; } return list;
        }
        public static int DayNumber(DateTime local) => (int)(local.Date - new DateTime(2020, 1, 1)).TotalDays;
    }
}
