using System;
using System.Collections.Generic;

namespace Travia.Core
{
    /// <summary>Everything that is saved on the phone.</summary>
    [Serializable]
    public sealed class PlayerData
    {
        public int version = 1; public string name = ""; public bool started; public int level; public List<int> stars = new List<int>(); public int coins = 100, xp;
        public int streak, bestStreak, savers, lastDay = -1, behind = -1; public List<int> days = new List<int>(); public List<string> own = new List<string> { "none", "koofi" }; public string outfit = "none";
        public int bestRush, bestEndless, right, played, perfect; public List<string> badges = new List<string>(); public bool sound = true, music = true, buzz = true, bell = true, bellAsked;
    }

    public sealed class Outfit { public string Id, Icon, Tint; public int Price; public string Key => "outfit." + Id; }
    public sealed class Badge { public string Id, Icon; public int Goal; public Func<PlayerData, int> Have; public string Key => "badge." + Id; public int Now(PlayerData d) => Math.Max(0, Math.Min(Goal, Have(d))); }
    public struct RoundResult { public Mode Mode; public int Level, Score, Total, Xp, Coins, Stars, Streak, LevelsUp; public bool Won, Record, NewLevel, AlreadyDone; public bool LevelUp => LevelsUp > 0; }
    public enum Buy { Done, TooFewCoins, Owned }

    /// <summary>Coins, points, days in a row, badges and outfits.</summary>
    public sealed class Progress
    {
        public const int XpRight = 10, CoinsRight = 5, CoinsStar = 10, CoinsDaily = 50, CoinsLevelUp = 50, SaverPrice = 150, MaxSavers = 5;
        public readonly PlayerData D; public Progress(PlayerData d) { D = d ?? new PlayerData(); Repair(); }

        public static readonly Outfit[] Outfits = {
            new Outfit { Id = "none", Icon = "camel", Tint = "#e39a3c" }, new Outfit { Id = "koofi", Icon = "koofi", Tint = "#1c7fe0" }, new Outfit { Id = "cap", Price = 200, Icon = "cap", Tint = "#1c7fe0" },
            new Outfit { Id = "shades", Price = 350, Icon = "shades", Tint = "#0c2c55" }, new Outfit { Id = "crown", Price = 800, Icon = "crown", Tint = "#f0a400" }, new Outfit { Id = "space", Price = 1200, Icon = "space", Tint = "#8aa6c0" } };
        public static readonly Badge[] Badges = {
            new Badge { Id = "first", Icon = "foot", Goal = 1, Have = d => d.level }, new Badge { Id = "streak5", Icon = "fire", Goal = 5, Have = d => d.bestStreak }, new Badge { Id = "stars3", Icon = "star", Goal = 1, Have = d => d.stars.Contains(3) ? 1 : 0 },
            new Badge { Id = "right100", Icon = "ok", Goal = 100, Have = d => d.right }, new Badge { Id = "rush20", Icon = "bolt", Goal = 20, Have = d => d.bestRush }, new Badge { Id = "endless30", Icon = "inf", Goal = 30, Have = d => d.bestEndless },
            new Badge { Id = "coast", Icon = "boat", Goal = 8, Have = d => d.level }, new Badge { Id = "desert", Icon = "sun", Goal = 7, Have = d => d.level - 8 }, new Badge { Id = "city", Icon = "city", Goal = 8, Have = d => d.level - 15 },
            new Badge { Id = "country", Icon = "tree", Goal = 7, Have = d => d.level - 23 }, new Badge { Id = "perfect", Icon = "medal", Goal = 5, Have = d => d.perfect }, new Badge { Id = "streak30", Icon = "day", Goal = 30, Have = d => d.bestStreak } };

        void Repair()
        {
            D.level = Math.Max(0, Math.Min(Journey.Levels, D.level)); D.coins = Math.Max(0, D.coins); D.xp = Math.Max(0, D.xp); D.stars ??= new List<int>(); D.days ??= new List<int>(); D.badges ??= new List<string>(); D.own ??= new List<string>(); D.name ??= ""; D.savers = Math.Max(0, Math.Min(MaxSavers, D.savers)); D.streak = Math.Max(0, D.streak); D.bestStreak = Math.Max(D.bestStreak, D.streak);
            foreach (var id in new[] { "none", "koofi" }) if (!D.own.Contains(id)) D.own.Add(id); if (!D.own.Contains(D.outfit) || !Array.Exists(Outfits, o => o.Id == D.outfit)) D.outfit = "none"; while (D.stars.Count < D.level) D.stars.Add(1); if (D.stars.Count > Journey.Levels) D.stars.RemoveRange(Journey.Levels, D.stars.Count - Journey.Levels); for (int i = 0; i < D.stars.Count; i++) D.stars[i] = Math.Max(0, Math.Min(3, D.stars[i]));
        }

        // ---------- points and player level ----------
        /// <summary>Points from one player level to the next: 200, 300, 400 and so on, never more than 1000.</summary>
        public static int XpFor(int playerLevel) => Math.Min(1000, 100 + 100 * playerLevel);
        public static (int level, int into, int need) PlayerLevel(int xp) { int l = 1; while (xp >= XpFor(l)) { xp -= XpFor(l); l++; } return (l, xp, XpFor(l)); }
        public bool Finished => D.level >= Journey.Levels; public int Current => Math.Min(D.level, Journey.Levels - 1); public int TotalStars { get { int n = 0; foreach (int s in D.stars) n += s; return n; } }
        /// <summary>Adds points and pays for each new player level. Returns how many levels were gained.</summary>
        int AddXp(int n) { int a = PlayerLevel(D.xp).level; D.xp += n; int up = PlayerLevel(D.xp).level - a; D.coins += up * CoinsLevelUp; return up; }

        // ---------- end of a round ----------
        public RoundResult Finish(Session s, int today)
        {
            if (s.Mode == Mode.Daily && s.Day > 0) today = s.Day; // begun before midnight, finished after it: it belongs to the day it began
            var r = new RoundResult { Mode = s.Mode, Level = s.Level, Score = s.Score, Total = s.Index, Xp = s.Score * XpRight, Won = !s.Lost, Stars = s.Stars }; D.right += s.Score; if (s.Mode == Mode.Guide) { r.LevelsUp = AddXp(r.Xp); return r; } D.played++;
            switch (s.Mode)
            {
                case Mode.Level:
                    r.Coins = s.Score * CoinsRight; if (!r.Won) { r.Coins = 0; break; }
                    while (D.stars.Count <= s.Level) D.stars.Add(0); int more = Math.Max(0, r.Stars - D.stars[s.Level]); r.Coins += more * CoinsStar; D.stars[s.Level] += more;
                    if (s.Score == s.Total) D.perfect++; if (s.Level == D.level) { D.level++; r.NewLevel = true; } break;
                case Mode.Rush: r.Coins = s.Score * 2; r.Record = s.Score > D.bestRush; if (r.Record) D.bestRush = s.Score; break;
                case Mode.Endless: r.Coins = s.Score * 2; r.Won = true; r.Record = s.Score > D.bestEndless; if (r.Record) D.bestEndless = s.Score; break;
                case Mode.Daily: if (DoneToday(today)) { r.AlreadyDone = true; r.Xp = 0; D.right -= s.Score; } else { r.Coins = CoinsDaily; CountDay(today); } break;
            }
            D.coins += r.Coins; r.LevelsUp = AddXp(r.Xp); r.Streak = D.streak; return r;
        }

        // ---------- days in a row ----------
        /// <summary>Also true when the player flew west and it is yesterday again.</summary>
        public bool DoneToday(int today) => D.lastDay == today || D.lastDay == today + 1;
        /// <summary>Call when the game opens: missed days cost a streak saver each, or end the row. Returns how many savers were used.</summary>
        public int CheckStreak(int today)
        {
            // The last day lies ahead: the clock was fast when the quiz was played, or it is slow just now. Nothing is lost yet, only the day is noted.
            if (D.lastDay > today + 1) { D.behind = today; return 0; }
            // Then the days came one by one up to the last day: the clock was fast, so this day was not played yet.
            if (D.behind >= 0 && today == D.behind + 1 && D.lastDay >= today) D.lastDay = today - 1; D.behind = -1;
            if (D.streak == 0 || D.lastDay < 0) return 0; int missed = today - D.lastDay - 1; if (missed <= 0) return 0;
            if (missed <= D.savers) { D.savers -= missed; D.lastDay = today - 1; return missed; } D.streak = 0; return 0;
        }
        void CountDay(int today) { CheckStreak(today); D.streak++; D.bestStreak = Math.Max(D.bestStreak, D.streak); D.lastDay = today; D.behind = -1; D.days.Add(today); if (D.days.Count > 60) D.days.RemoveAt(0); }

        // ---------- shop ----------
        public bool Owns(string id) => D.own.Contains(id);
        public Buy BuyOutfit(Outfit o) { if (Owns(o.Id)) return Buy.Owned; if (!Pay(o.Price)) return Buy.TooFewCoins; D.own.Add(o.Id); D.outfit = o.Id; return Buy.Done; }
        public bool Wear(string id) { if (!Owns(id)) return false; D.outfit = id; return true; }
        public Buy BuySaver() { if (D.savers >= MaxSavers) return Buy.Owned; if (!Pay(SaverPrice)) return Buy.TooFewCoins; D.savers++; return Buy.Done; }
        public bool Pay(int n) { if (D.coins < n) return false; D.coins -= n; return true; }
        public bool Use(Session s, Helper h) { if (D.coins < Session.Price(h) || !s.Can(h)) return false; Pay(Session.Price(h)); return s.Use(h); }

        /// <summary>Badges that were reached since the last call.</summary>
        public List<Badge> NewBadges() { var l = new List<Badge>(); foreach (var b in Badges) if (!D.badges.Contains(b.Id) && b.Now(D) >= b.Goal) { D.badges.Add(b.Id); l.Add(b); } return l; }
        public static string CleanName(string s) { s = (s ?? "").Trim(); var b = new System.Text.StringBuilder(); for (int i = 0; i < s.Length; i++) { char c = s[i]; if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { b.Append(c).Append(s[++i]); continue; } if (!char.IsSurrogate(c) && !char.IsControl(c) && c != '<' && c != '>' && (c == '\u200D' || char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)) b.Append(c); } s = b.ToString().Trim().Trim('\u200D'); if (s.Length > 14) s = s.Substring(0, char.IsHighSurrogate(s[13]) ? 13 : 14).Trim(); return s; }
    }
}
