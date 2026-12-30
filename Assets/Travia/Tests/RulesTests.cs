using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Travia.Core;

namespace Travia.Tests
{
    public sealed class RulesTests
    {
        static QuestionBank Bank(int perSubject = 30)
        {
            var t = new System.Text.StringBuilder(); foreach (Subject s in Enum.GetValues(typeof(Subject))) { t.Append("== " + s + " ==\n"); for (int i = 0; i < perSubject; i++) t.Append(i % 5 == 4 ? $"* {s} {i}\n+ Been\n- Run\n\n" : $"* {s} {i}\n+ a{i}\n- b\n- c\n- d\n\n"); }
            var b = QuestionBank.Read(t.ToString()); Assert.IsEmpty(b.Problems); return b;
        }
        static void Right(Session s) { s.Answer(s.RightIndex); s.Next(); } static void Wrong(Session s) { s.Answer(1 - Math.Min(1, s.RightIndex)); s.Next(); }

        // ---------- reading the question file ----------
        [Test] public void ReadsAllKindsOfQuestions()
        {
            var b = QuestionBank.Read("\uFEFF// note\r\n== Juqraafi ==\r\n* One?\r\n+ yes\r\n- a\r\n- b\r\n- c\r\n@ aqal\r\n? check\r\n# book\r\n\r\n* Two.\r\n+ Been\r\n- Run\r\n* Three.\n+ Run\n- Been", new[] { "aqal" }); Assert.IsEmpty(b.Problems); Assert.AreEqual(3, b.All.Count);
            Assert.AreEqual("yes", b.All[0].Right); Assert.AreEqual("aqal", b.All[0].Picture); Assert.AreEqual("check", b.All[0].Check); Assert.AreEqual("book", b.All[0].Source); Assert.IsFalse(b.All[0].TrueFalse); Assert.IsTrue(b.All[1].TrueFalse); Assert.AreEqual("Been", b.All[1].Right);
        }
        [TestCase("* A\n+ x\n- y", 2)] [TestCase("* A\n- x\n- y\n- z", 2)] [TestCase("* A\n+ x\n+ y\n- z\n- w", 4)] [TestCase("* A\n+ x\n- X\n- z\n- w", 2)] [TestCase("* A\n+ x\n- y\n- z\n- w\n@ nothing", 2)] [TestCase("- lost", 2)]
        public void MistakesAreNamedAndLeftOut(string text, int line)
        {
            var b = QuestionBank.Read("== Islaam ==\n" + text + "\n\n* Good\n+ Run\n- Been", new string[0]); Assert.AreEqual(1, b.All.Count); Assert.That(b.Problems.Any(p => p.StartsWith("Line " + line + ":")), string.Join("; ", b.Problems));
        }

        // ---------- levels ----------
        [Test] public void RegionsCoverAllLevels() { Assert.AreEqual(0, Journey.Regions[0].From); for (int i = 1; i < 4; i++) Assert.AreEqual(Journey.Regions[i - 1].To, Journey.Regions[i].From); Assert.AreEqual(Journey.Levels, Journey.Regions[3].To); }
        [Test] public void EveryLevelHasTenDifferentQuestions()
        {
            foreach (int n in new[] { 4, 30, 80, 97 }) { var b = Bank(n); for (int l = 0; l < Journey.Levels; l++) { var q = Journey.ForLevel(b, l, new Rng(l)); Assert.AreEqual(10, q.Count); Assert.AreEqual(10, q.Distinct().Count()); Assert.IsFalse(q[0].TrueFalse); if (n >= 80) Assert.IsTrue(q.All(x => x.Subject == Journey.RegionOf(l).Subject)); } }
        }
        [Test] public void DailyQuizIsTheSameForEverybodyAndChanges()
        {
            var b = Bank(); var a = Journey.ForDay(b, 2500); CollectionAssert.AreEqual(a, Journey.ForDay(b, 2500)); Assert.AreEqual(5, a.Distinct().Count()); Assert.AreEqual(4, a.Select(q => q.Subject).Distinct().Count());
            int same = 0; for (int d = 0; d < 50; d++) if (Journey.ForDay(b, d).SequenceEqual(Journey.ForDay(b, d + 1))) same++; Assert.AreEqual(0, same);
        }
        [Test] public void DailyQuestionsAreNewForManyDays()
        {
            var b = Bank(70); var last = new Dictionary<Question, int>(); for (int d = 2550; d < 3300; d++) { var a = Journey.ForDay(b, d); Assert.AreEqual(5, a.Distinct().Count()); foreach (var q in a) { if (last.TryGetValue(q, out int was)) Assert.Greater(d - was, 50); last[q] = d; } } Assert.AreEqual(280, last.Count);
            foreach (int n in new[] { 2, 3, 5 }) for (int d = -30; d < 60; d++) Assert.AreEqual(5, Journey.ForDay(Bank(n), d).Distinct().Count());
        }
        [Test] public void GuideHasThreeQuestions() { var s = new Session(Mode.Guide, Bank(), 1); Assert.AreEqual(3, s.Total); Assert.IsFalse(s.Tick(999)); for (int i = 0; i < 3; i++) Right(s); Assert.IsTrue(s.Finished); }

        // ---------- a round ----------
        [Test] public void LevelIsWonWithStarsForHearts()
        {
            var s = new Session(Mode.Level, Bank(), 5, 3); Wrong(s); Assert.AreEqual(2, s.Hearts); for (int i = 0; i < 9; i++) { Assert.IsFalse(s.Finished); Right(s); } Assert.IsTrue(s.Finished); Assert.IsFalse(s.Lost); Assert.AreEqual(2, s.Stars); Assert.AreEqual(9, s.Score);
        }
        [Test] public void LevelIsLostAfterThreeMistakes() { var s = new Session(Mode.Level, Bank(), 5); for (int i = 0; i < 3; i++) Wrong(s); Assert.IsTrue(s.Lost && s.Finished); Assert.AreEqual(0, s.Stars); }
        [Test] public void TimeOutCostsAHeartOnce() { var s = new Session(Mode.Level, Bank(), 5); Assert.IsFalse(s.Tick(19.9f)); Assert.IsTrue(s.Tick(.2f)); Assert.IsFalse(s.Tick(5)); Assert.AreEqual(2, s.Hearts); Assert.IsTrue(s.Locked); Assert.AreEqual(-1, s.Picked); s.Next(); Assert.AreEqual(20, s.Left); }
        [Test] public void OnlyTheFirstAnswerCounts() { var s = new Session(Mode.Level, Bank(), 5); Assert.IsTrue(s.Answer(s.RightIndex)); Assert.IsFalse(s.Answer(s.RightIndex)); Assert.AreEqual(1, s.Score); }
        [Test] public void RushRunsOnOneClock() { var s = new Session(Mode.Rush, Bank(5), 5); for (int i = 0; i < 50; i++) { Right(s); s.Tick(1); } Assert.AreEqual(50, s.Score); Assert.IsFalse(s.Finished); s.Answer(9); Assert.AreEqual(3, s.Hearts); Assert.IsTrue(s.Tick(10.1f)); Assert.IsTrue(s.Finished); }
        [Test] public void EndlessGoesOnUntilThreeMistakes() { var s = new Session(Mode.Endless, Bank(5), 5); Question last = null; for (int i = 0; i < 100; i++) { Assert.AreNotSame(last, s.Now); last = s.Now; Right(s); } Assert.IsFalse(s.Finished); for (int i = 0; i < 3; i++) Wrong(s); Assert.IsTrue(s.Finished); }
        [Test] public void AnswersAreMixedButTheRightOneIsKnown() { var at = new HashSet<int>(); for (int i = 0; i < 60; i++) { var s = new Session(Mode.Level, Bank(), i); Assert.AreEqual(s.Now.Right, s.Shown[s.RightIndex]); if (!s.Now.TrueFalse) at.Add(s.RightIndex); } Assert.AreEqual(4, at.Count); }

        // ---------- helpers ----------
        [Test] public void HelpersWorkOnceAndCostCoins()
        {
            var s = new Session(Mode.Level, Bank(), 5); var p = new Progress(new PlayerData { coins = 95 }); Assert.IsTrue(p.Use(s, Helper.Half)); Assert.AreEqual(2, s.Gone.Count); CollectionAssert.DoesNotContain(s.Gone, s.RightIndex); Assert.IsFalse(p.Use(s, Helper.Half));
            Assert.IsTrue(p.Use(s, Helper.Time)); Assert.AreEqual(30, s.Left); var q = s.Now; Assert.IsTrue(p.Use(s, Helper.Skip)); Assert.AreNotSame(q, s.Now); Assert.AreEqual(5, p.D.coins); Assert.AreEqual(3, s.Hearts); Assert.AreEqual(0, s.Score); Assert.IsFalse(p.Use(s, Helper.Time));
        }
        [Test] public void SkippingTheLastQuestionEndsTheLevel() { var s = new Session(Mode.Level, Bank(), 5); for (int i = 0; i < 9; i++) Right(s); Assert.IsTrue(s.Use(Helper.Skip)); Assert.IsTrue(s.Finished); Assert.IsFalse(s.Lost); }
        [Test] public void HalfIsNotForTrueOrFalse() { for (int i = 0; i < 20; i++) { var s = new Session(Mode.Endless, Bank(), i); Assert.AreEqual(!s.Now.TrueFalse, s.Can(Helper.Half)); } }

        // ---------- rewards ----------
        static Session Win(int level, int mistakes = 0) { var s = new Session(Mode.Level, Bank(), 5, level); for (int i = 0; i < 10; i++) if (i < mistakes) Wrong(s); else Right(s); return s; }
        [Test] public void WinningOpensTheNextLevelAndPaysStarsOnce()
        {
            var p = new Progress(new PlayerData { coins = 0 }); var r = p.Finish(Win(0, 1), 1); Assert.IsTrue(r.Won && r.NewLevel); Assert.AreEqual(1, p.D.level); Assert.AreEqual(9 * 5 + 20, r.Coins); Assert.AreEqual(90, r.Xp);
            r = p.Finish(Win(0), 1); Assert.IsFalse(r.NewLevel); Assert.AreEqual(1, p.D.level); Assert.AreEqual(50 + 10, r.Coins); r = p.Finish(Win(0, 2), 1); Assert.AreEqual(3, p.D.stars[0]); Assert.AreEqual(40, r.Coins);
        }
        [Test] public void LosingPaysNothingButKeepsPoints() { var s = new Session(Mode.Level, Bank(), 5); Right(s); for (int i = 0; i < 3; i++) Wrong(s); var p = new Progress(new PlayerData { coins = 7 }); var r = p.Finish(s, 1); Assert.IsFalse(r.Won); Assert.AreEqual(7, p.D.coins); Assert.AreEqual(0, p.D.level); Assert.AreEqual(10, p.D.xp); }
        [Test] public void AllThirtyLevelsCanBeFinished() { var p = new Progress(new PlayerData()); for (int i = 0; i < 30; i++) p.Finish(Win(i), 1); Assert.IsTrue(p.Finished); Assert.AreEqual(29, p.Current); Assert.AreEqual(90, p.TotalStars); foreach (var id in new[] { "coast", "desert", "city", "country", "perfect", "stars3", "first", "right100" }) Assert.That(p.NewBadges().Concat(Progress.Badges.Where(b => p.D.badges.Contains(b.Id))).Any(b => b.Id == id), id); Assert.IsEmpty(p.NewBadges()); }
        [Test] public void PlayerLevelsGrow() { Assert.AreEqual((1, 0, 200), Progress.PlayerLevel(0)); Assert.AreEqual((2, 0, 300), Progress.PlayerLevel(200)); Assert.AreEqual((3, 10, 400), Progress.PlayerLevel(510)); Assert.AreEqual(1000, Progress.XpFor(50)); }

        // ---------- days in a row ----------
        static void Day(Progress p, int day) { var s = new Session(Mode.Daily, Bank(), 5, 0, day); while (!s.Finished) Right(s); p.Finish(s, day); }
        [Test] public void ADailyQuizPlayedOverMidnightCountsForItsOwnDay()
        {
            var p = new Progress(new PlayerData()); Day(p, 10); var s = new Session(Mode.Daily, Bank(), 1, 0, 11); while (!s.Finished) Right(s); p.Finish(s, 12); p.CheckStreak(12); Assert.AreEqual(2, p.D.streak); Assert.AreEqual(11, p.D.lastDay); Assert.IsFalse(p.DoneToday(12));
        }
        [Test] public void StoppingEndlessKeepsTheRecord() { var s = new Session(Mode.Endless, Bank(), 5); for (int i = 0; i < 4; i++) Right(s); s.Stop(); Assert.IsTrue(s.Finished); var p = new Progress(new PlayerData()); Assert.IsTrue(p.Finish(s, 1).Record); Assert.AreEqual(4, p.D.bestEndless); var l = new Session(Mode.Level, Bank(), 5); l.Stop(); Assert.IsFalse(l.Finished); }
        [Test] public void SmallLettersInTrueOrFalseAreFine() { var b = QuestionBank.Read("== Islaam ==\n* A\n+ been\n- RUN"); Assert.IsEmpty(b.Problems); Assert.IsTrue(b.All[0].TrueFalse); Assert.AreEqual("Been", b.All[0].Right); }
        [Test] public void OddNumbersInASaveAreRepaired() { var p = new Progress(new PlayerData { level = 2, savers = 99, streak = -4, stars = new List<int> { 9, -3 } }); Assert.AreEqual(Progress.MaxSavers, p.D.savers); Assert.AreEqual(0, p.D.streak); CollectionAssert.AreEqual(new[] { 3, 0 }, p.D.stars); }
        [Test] public void ALongNameWithAnEmojiIsNotCutInHalf() { string n = Progress.CleanName("abcdefghijklm\U0001F42A"); Assert.AreEqual("abcdefghijklm", n); Assert.AreEqual("abcdefghijklm", Progress.CleanName("abcdefghijklm\uD83D"), "The text field may already have cut it"); Assert.AreEqual("Ali\U0001F42A", Progress.CleanName(" Ali\U0001F42A")); }
        /// <summary>Thousands of random moves in all modes: the numbers must always make sense.</summary>
        [Test] public void RandomPlayNeverBreaksTheRules()
        {
            var r = new Random(3); var bank = Bank(); for (int run = 0; run < 40; run++)
            {
                var p = new Progress(new PlayerData()); int day = 1; for (int round = 0; round < 60; round++)
                {
                    day += r.Next(3); p.CheckStreak(day); var mode = (Mode)r.Next(4); var s = new Session(mode, bank, r.Next(), r.Next(p.Current + 1), day); int guard = 0, coins; while (!s.Finished && guard++ < 400)
                    {
                        int k = r.Next(10); if (k == 0) s.Tick((float)r.NextDouble() * 30); else if (k == 1) { coins = p.D.coins; var h = (Helper)r.Next(3); bool used = p.Use(s, h); Assert.AreEqual(coins - (used ? Session.Price(h) : 0), p.D.coins); } else if (k < 7) s.Answer(r.Next(3) > 0 ? s.RightIndex : r.Next(s.Shown.Length)); else s.Next(); if (guard > 300) s.Stop();
                        Assert.That(s.Left >= 0 && s.Hearts >= 0 && s.Hearts <= 3 && s.Score <= s.Log.Count && !s.Gone.Contains(s.RightIndex)); if (s.Total > 0) Assert.LessOrEqual(s.Index, s.Total);
                    }
                    if (!s.Finished) continue; int was = p.D.coins, xp = p.D.xp, level = p.D.level; var e = p.Finish(s, day); Assert.That(p.D.coins >= was && p.D.xp >= xp && p.D.level - level <= 1 && p.D.level <= 30 && p.D.stars.All(x => x >= 0 && x <= 3) && p.D.streak <= p.D.bestStreak); foreach (var b in p.NewBadges()) Assert.IsNotEmpty(b.Id); Assert.IsEmpty(p.NewBadges());
                }
            }
        }
        [Test] public void EveryNewPlayerLevelIsPaid() { var s = new Session(Mode.Endless, Bank(), 5); for (int i = 0; i < 60; i++) Right(s); s.Stop(); var p = new Progress(new PlayerData { coins = 0 }); var r = p.Finish(s, 1); Assert.AreEqual(2, r.LevelsUp); Assert.AreEqual(3, Progress.PlayerLevel(600).level); Assert.AreEqual(120 + 2 * Progress.CoinsLevelUp, p.D.coins); }
        [Test] public void FlyingWestDoesNotCountADayTwice() { var p = new Progress(new PlayerData()); Day(p, 10); Assert.IsTrue(p.DoneToday(9)); Day(p, 9); Assert.AreEqual(1, p.D.streak); Assert.AreEqual(10, p.D.lastDay); Day(p, 11); Assert.AreEqual(2, p.D.streak); }
        [Test] public void AWrongClockDoesNotLockTheDailyQuiz() { var p = new Progress(new PlayerData()); Day(p, 4000); p.CheckStreak(100); Assert.IsFalse(p.DoneToday(100)); Day(p, 100); Assert.AreEqual(2, p.D.streak); Assert.AreEqual(100, p.D.lastDay); }
        [Test] public void AClockThatWasWrongForAMomentDoesNotEndTheRow() { var p = new Progress(new PlayerData()); Day(p, 2500); Day(p, 2501); Assert.AreEqual(0, p.CheckStreak(400)); Assert.IsFalse(p.DoneToday(400)); Assert.AreEqual(0, p.CheckStreak(2502)); Assert.AreEqual(2, p.D.streak); Day(p, 2502); Assert.AreEqual(3, p.D.streak); }
        [Test] public void AClockThatWasAFewDaysFastDoesNotTakeDaysAway() { var p = new Progress(new PlayerData()); Day(p, 2503); p.CheckStreak(2500); for (int d = 2500; d < 2505; d++) { p.CheckStreak(d); Assert.IsFalse(p.DoneToday(d), "day " + d); Day(p, d); Assert.AreEqual(d - 2498, p.D.streak); } }
        [Test] public void ASlowClockForAMomentDoesNotEndTheRow([Values(2, 3, 10, 59, 60, 61, 400)] int slow) { var p = new Progress(new PlayerData()); Day(p, 2500); Day(p, 2501); Assert.AreEqual(0, p.CheckStreak(2501 - slow)); Assert.IsFalse(p.DoneToday(2501 - slow)); p.CheckStreak(2502); Assert.AreEqual(2, p.D.streak); Day(p, 2502); Assert.AreEqual(3, p.D.streak); }
        [Test] public void AfterAFastClockEveryDayCanBePlayed() { for (int first = 2500; first < 2504; first++) { var p = new Progress(new PlayerData()); Day(p, 2503); for (int d = 2500; d < 2505; d++) { p.CheckStreak(d); if (d < first) continue; Assert.IsFalse(p.DoneToday(d), first + " " + d); Day(p, d); Assert.IsTrue(p.DoneToday(d)); } } }
        [Test] public void DaysInARowCount() { var p = new Progress(new PlayerData { coins = 0 }); Day(p, 10); Day(p, 11); Assert.AreEqual(2, p.D.streak); Assert.IsTrue(p.DoneToday(11)); int c = p.D.coins; Day(p, 11); Assert.AreEqual(2, p.D.streak); Assert.AreEqual(c, p.D.coins); }
        [Test] public void AMissedDayEndsTheRow() { var p = new Progress(new PlayerData()); Day(p, 10); Assert.AreEqual(0, p.CheckStreak(11)); Assert.AreEqual(1, p.D.streak); p.CheckStreak(12); Assert.AreEqual(0, p.D.streak); Day(p, 12); Assert.AreEqual(1, p.D.streak); }
        [Test] public void ASaverKeepsTheRow() { var p = new Progress(new PlayerData { savers = 1 }); Day(p, 10); Assert.AreEqual(1, p.CheckStreak(12)); Assert.AreEqual(0, p.CheckStreak(12)); Day(p, 12); Assert.AreEqual(2, p.D.streak); Assert.AreEqual(0, p.D.savers); }
        [Test] public void TurningTheClockBackChangesNothing() { var p = new Progress(new PlayerData()); Day(p, 10); Assert.AreEqual(0, p.CheckStreak(5)); Assert.AreEqual(1, p.D.streak); }

        // ---------- shop ----------
        [Test] public void OutfitsAreBoughtOnce() { var p = new Progress(new PlayerData { coins = 250 }); var cap = Progress.Outfits.First(o => o.Id == "cap"); Assert.AreEqual(Buy.Done, p.BuyOutfit(cap)); Assert.AreEqual("cap", p.D.outfit); Assert.AreEqual(50, p.D.coins); Assert.AreEqual(Buy.Owned, p.BuyOutfit(cap)); Assert.AreEqual(Buy.TooFewCoins, p.BuyOutfit(Progress.Outfits.First(o => o.Id == "crown"))); Assert.IsFalse(p.Wear("crown")); Assert.IsTrue(p.Wear("none")); }
        [Test] public void SaversHaveALimit() { var p = new Progress(new PlayerData { coins = 5000 }); for (int i = 0; i < 5; i++) Assert.AreEqual(Buy.Done, p.BuySaver()); Assert.AreEqual(Buy.Owned, p.BuySaver()); Assert.AreEqual(5000 - 750, p.D.coins); }
        [Test] public void AnUnknownOutfitIsTakenOff() { var p = new Progress(new PlayerData { own = new List<string> { "hat" }, outfit = "hat" }); Assert.AreEqual("none", p.D.outfit); }
        [Test] public void OddHeadingsNeverStopTheGame() { foreach (var h in new[] { "-1", "+2", "7", "", "Dhaqann" }) { var b = QuestionBank.Read("== " + h + " ==\n* A\n+ Run\n- Been\n== Islaam ==\n* B\n+ Run\n- Been"); Assert.AreEqual(1, b.All.Count, h); Assert.AreEqual(2, b.Problems.Count, h); } }
        [Test] public void DamagedSaveIsRepaired() { var p = new Progress(new PlayerData { level = 99, coins = -5, stars = null, own = null, outfit = "x", name = null }); Assert.AreEqual(30, p.D.level); Assert.AreEqual(0, p.D.coins); Assert.AreEqual("none", p.D.outfit); Assert.AreEqual(30, p.D.stars.Count); }
        [TestCase("  Hodan ", "Hodan")] [TestCase("<b>Ali</b>", "bAli/b")] [TestCase("abcdefghijklmnopqrs", "abcdefghijklmn")] [TestCase(null, "")] [TestCase("< >", "")] [TestCase("< Ali >", "Ali")] [TestCase("\u200B\u200E", "")] public void NamesAreCleaned(string a, string b) => Assert.AreEqual(b, Progress.CleanName(a));

        // ---------- found by breaking the rules on purpose: these changes went unnoticed before ----------
        [Test] public void ANewPlayerHasEverythingSwitchedOn() { var d = new PlayerData(); Assert.IsTrue(d.sound && d.music && d.buzz && d.bell); Assert.IsFalse(d.bellAsked); }
        [TestCase(7, "")] [TestCase(8, "coast")] [TestCase(14, "coast")] [TestCase(15, "coast desert")] [TestCase(23, "coast desert city")] [TestCase(29, "coast desert city")] [TestCase(30, "coast desert city country")]
        public void ARegionBadgeComesWithItsLastLevel(int level, string badges) { var p = new Progress(new PlayerData { level = level }); var got = p.NewBadges().Select(b => b.Id).Where(b => badges.Contains(b) || b == "coast" || b == "desert" || b == "city" || b == "country"); Assert.AreEqual(badges, string.Join(" ", got)); }
        [Test] public void ABadgeNeverShowsMoreThanItsGoal() { foreach (var b in Progress.Badges) { Assert.AreEqual(0, b.Now(new PlayerData()), b.Id); Assert.LessOrEqual(b.Now(new PlayerData { level = 30, bestStreak = 999, right = 9999, bestRush = 99, bestEndless = 999, perfect = 99, stars = new List<int> { 3 } }), b.Goal); } }
        [TestCase(Mode.Rush)] [TestCase(Mode.Endless)] public void OnlyABetterRoundIsARecord(Mode mode)
        {
            var p = new Progress(new PlayerData()); RoundResult Round(int right) { var s = new Session(mode, Bank(), 5); for (int i = 0; i < right; i++) Right(s); s.Stop(); return p.Finish(s, 10); }
            Assert.IsTrue(Round(4).Record); Assert.IsFalse(Round(4).Record); Assert.IsFalse(Round(2).Record); var r = Round(5); Assert.IsTrue(r.Record && r.Won); Assert.AreEqual(10, r.Coins); Assert.AreEqual(5, mode == Mode.Rush ? p.D.bestRush : p.D.bestEndless); Assert.AreEqual(4, p.D.played); Assert.AreEqual(15, p.D.right);
        }
        [Test] public void PlayingTheDailyQuizAgainGivesNothing()
        {
            var p = new Progress(new PlayerData()); Day(p, 10); int coins = p.D.coins, xp = p.D.xp, right = p.D.right; Assert.AreEqual(5, right); var s = new Session(Mode.Daily, Bank(), 5, 0, 10); while (!s.Finished) Right(s); var r = p.Finish(s, 10);
            Assert.IsTrue(r.AlreadyDone); Assert.IsFalse(r.LevelUp); Assert.AreEqual((coins, xp, right, 1), (p.D.coins, p.D.xp, p.D.right, p.D.streak));
        }
        [TestCase(Helper.Half, 30)] [TestCase(Helper.Time, 20)] [TestCase(Helper.Skip, 40)] public void TheLastCoinsBuyAHelper(Helper h, int price)
        {
            Session New() { var s = new Session(Mode.Endless, Bank(), 5); while (s.Now.TrueFalse) Right(s); return s; } Assert.AreEqual(price, Session.Price(h)); var poor = new Progress(new PlayerData { coins = price - 1 }); Assert.IsFalse(poor.Use(New(), h)); Assert.AreEqual(price - 1, poor.D.coins);
            var p = new Progress(new PlayerData { coins = price }); Assert.IsTrue(p.Use(New(), h)); Assert.AreEqual(0, p.D.coins);
        }
        [Test] public void HelpersDoWhatTheySay()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var s = new Session(Mode.Endless, Bank(), seed); while (s.Now.TrueFalse) Right(s); Assert.IsTrue(s.Use(Helper.Half)); Assert.AreEqual(2, s.Gone.Distinct().Count()); Assert.That(s.Gone.All(i => i >= 0 && i < 4 && i != s.RightIndex)); Assert.IsFalse(s.Use(Helper.Half));
                s.Tick(3); Assert.IsTrue(s.Use(Helper.Time)); Assert.AreEqual(27, s.Left, .001f); Assert.AreEqual(27, s.Max, .001f); s.Tick(20); Assert.AreEqual(27, s.Max, .001f);
            }
        }
        [Test] public void ALongRushNeverAsksTheSameQuestionTwiceInARow() { for (int seed = 0; seed < 50; seed++) { var s = new Session(Mode.Rush, Bank(1), seed); for (int i = 0; i < 40; i++) { var was = s.Now; Right(s); Assert.AreNotSame(was, s.Now, seed + " " + i); } } }
        [Test] public void AnUnansweredQuestionStays() { var s = new Session(Mode.Level, Bank(), 5); var q = s.Now; s.Next(); Assert.AreSame(q, s.Now); Assert.AreEqual(0, s.Index); }
        [Test] public void AGoodSaveIsNotChanged() { var p = new Progress(new PlayerData { level = 30, xp = 777, streak = 4, bestStreak = 9, stars = Enumerable.Repeat(2, 34).ToList() }); Assert.AreEqual((777, 4, 9, 30, 60), (p.D.xp, p.D.streak, p.D.bestStreak, p.D.stars.Count, p.TotalStars)); Assert.AreEqual(6, new Progress(new PlayerData { streak = 6 }).D.bestStreak); }
        [Test] public void TheListOfDaysStaysShort() { var p = new Progress(new PlayerData()); for (int d = 1; d <= 70; d++) Day(p, d); Assert.AreEqual(60, p.D.days.Count); Assert.AreEqual(11, p.D.days[0]); Assert.AreEqual(70, p.D.streak); }
        [Test] public void ASlowClockDoesNotOpenTheDailyQuizAgain() { var p = new Progress(new PlayerData()); Day(p, 2501); p.CheckStreak(2498); p.CheckStreak(2501); Assert.IsTrue(p.DoneToday(2501)); Assert.AreEqual(1, p.D.streak); }
        [Test] public void ALevelWithFewQuestionsIsFilledUp() { for (int level = 0; level < 30; level++) { var l = Journey.ForLevel(Bank(12), level, new Rng(level)); Assert.AreEqual(10, l.Distinct().Count()); Assert.AreEqual(10, l.Count); } Assert.AreEqual(3, Journey.RegionOf(99).Index); }
        [Test] public void TheFirstQuestionsAreTheEasyOnes() { var l = Journey.ForGuide(QuestionBank.Read("== Islaam ==\n* A\n+ Run\n- Been\n* B\n+ x\n- y\n- z\n- w\n== Juqraafi ==\n* C\n+ x\n- y\n- z\n- w\n@ aqal\n* D\n+ x\n- y\n- z\n- w\n== Adduunka ==\n* E\n+ x\n- y\n- z\n- w\n* F\n+ Run\n- Been")); Assert.AreEqual("B D F", string.Join(" ", l.Select(q => q.Text))); }
        [Test] public void TheRightButtonIsTheRightAnswer() { int tf = 0; for (int seed = 0; seed < 100; seed++) { var s = new Session(Mode.Endless, Bank(), seed); for (int i = 0; i < 10; i++) { Assert.AreEqual(s.Now.Right, s.Shown[s.RightIndex]); if (s.Now.TrueFalse) { tf++; Assert.AreEqual(new[] { "Run", "Been" }, s.Shown); } Right(s); } } Assert.Greater(tf, 50); }
        [Test] public void NoSaverIsUsedWithoutARow() { var p = new Progress(new PlayerData { savers = 5, lastDay = 10 }); Assert.AreEqual(0, p.CheckStreak(13)); Assert.AreEqual(5, p.D.savers); p = new Progress(new PlayerData { savers = 5, streak = 3 }); Assert.AreEqual(0, p.CheckStreak(3)); Assert.AreEqual(5, p.D.savers); }
        [Test] public void ADayHasFiveQuestionsEvenFromASmallFile() { for (int day = 0; day < 40; day++) Assert.AreEqual(5, Journey.ForDay(QuestionBank.Read("== Islaam ==\n" + string.Concat(Enumerable.Range(0, 5).Select(i => "* Q" + i + "\n+ Run\n- Been\n"))), day).Distinct().Count()); }
        [Test] public void HeadingsMayBeWrittenSmall() { var b = QuestionBank.Read("== islaam ==\n* A\n+ Run\n- Been\n\nhello\n\n* B\n+ Been\n- Maya\n"); Assert.AreEqual(1, b.All.Count); Assert.AreEqual(Subject.Islaam, b.All[0].Subject); Assert.That(b.Problems.Any(p => p.StartsWith("Line 6:"))); Assert.That(b.Problems.Any(p => p.StartsWith("Line 8:"))); }
    }
}
