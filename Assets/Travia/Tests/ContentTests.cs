using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Travia.Core;

namespace Travia.Tests
{
    /// <summary>Checks the real questions and texts of the app.</summary>
    public sealed class ContentTests
    {
        static string Root() { var d = new DirectoryInfo(Directory.GetCurrentDirectory()); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets/Travia"))) d = d.Parent; Assert.IsNotNull(d, "Travia folder not found"); return Path.Combine(d.FullName, "Assets/Travia"); }
        static QuestionBank Bank() => QuestionBank.Read(File.ReadAllText(Root() + "/Resources/Text/suaalo.txt"), Pictures.Names());

        [Test] public void TheQuestionFileHasNoMistakes() { var b = Bank(); Assert.IsEmpty(b.Problems, string.Join("\n", b.Problems)); }
        [Test] public void EveryLevelHasEnoughQuestionsOfItsOwn() { var b = Bank(); foreach (var r in Journey.Regions) Assert.GreaterOrEqual(b.Of(r.Subject).Count, r.Count * Journey.PerLevel, r.Subject.ToString()); }
        [Test] public void EverySubjectHasAllKindsOfQuestions() { var b = Bank(); foreach (Subject s in Enum.GetValues(typeof(Subject))) { Assert.That(b.Of(s).Any(q => q.TrueFalse), s + " true or false"); Assert.That(b.Of(s).Any(q => q.Picture != null), s + " picture"); } }
        [Test] public void TrueAndFalseAreBalanced() { var t = Bank().All.Where(q => q.TrueFalse).ToList(); Assert.That(t.Count(q => q.Right == QuestionBank.Yes) / (float)t.Count, Is.InRange(.35f, .65f)); }
        [Test] public void TextsFitOnTheScreen() { foreach (var q in Bank().All) { Assert.LessOrEqual(q.Text.Length, 110, "Line " + q.Line); foreach (var a in q.Answers) Assert.LessOrEqual(a.Length, 34, "Line " + q.Line + ": " + a); } }
        [Test] public void OnlyLettersOfTheFont() { string all = File.ReadAllText(Root() + "/Resources/Text/suaalo.txt") + File.ReadAllText(Root() + "/Resources/Text/qoraallo.txt"); foreach (char c in all.Trim('\uFEFF')) Assert.That(c == '\n' || c == '\r' || (c >= ' ' && c <= '~') || (c >= '\u00A0' && c <= '\u017F') || (c >= '\u2010' && c <= '\u2026'), "Letter not in the font: " + c + " U+" + ((int)c).ToString("X4")); }
        [Test] public void AllTextsOfTheAppExist()
        {
            Words.Read(File.ReadAllText(Root() + "/Resources/Text/qoraallo.txt")); var need = new HashSet<string>(); foreach (var f in Directory.GetFiles(Root() + "/App", "*.cs")) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\\bT\\(\"([a-z0-9.]*[a-z0-9])\"")) need.Add(m.Groups[1].Value);
            foreach (var o in Progress.Outfits) need.Add(o.Key); foreach (var b in Progress.Badges) { need.Add(b.Key); need.Add(b.Key + ".info"); } for (int i = 0; i < 4; i++) { need.Add("region." + i); need.Add("subject." + i); } for (int i = 0; i < 7; i++) need.Add("day." + i);
            var missing = need.Where(k => !Words.All.ContainsKey(k)).ToList(); Assert.IsEmpty(missing, string.Join(", ", missing));
        }
    }
}
