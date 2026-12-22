using System;
using System.Collections.Generic;

namespace Travia.Core
{
    public enum Mode { Level, Rush, Daily, Endless, Guide }
    public enum Helper { Half, Time, Skip }

    /// <summary>One round of questions, in any mode. Knows the rules, not the screen.</summary>
    public sealed class Session
    {
        public const float PerQuestion = 20, RushTime = 60, ExtraTime = 10; public const int MaxHearts = 3;
        public static int Price(Helper h) => h == Helper.Half ? 30 : h == Helper.Time ? 20 : 40;

        public readonly Mode Mode; public readonly int Level, Day; public int Index, Score, Hearts = MaxHearts, Picked = -1; public readonly List<bool?> Log = new List<bool?>();
        public Question Now { get; private set; } public string[] Shown { get; private set; } public int RightIndex { get; private set; } public bool Locked { get; private set; } public bool Finished { get; private set; }
        public float Left { get; private set; } public float Max { get; private set; }
        readonly List<int> _gone = new List<int>(); readonly HashSet<Helper> _used = new HashSet<Helper>(); readonly Rng _rng; List<Question> _list; int _at;
        public bool Timed => Mode != Mode.Guide; public bool HasHearts => Mode == Mode.Level || Mode == Mode.Endless; public bool HasHelpers => Mode == Mode.Level || Mode == Mode.Endless;
        /// <summary>How many questions this round has, or 0 when it goes on.</summary>
        public int Total => Mode == Mode.Rush || Mode == Mode.Endless ? 0 : _list.Count;
        public bool Lost => HasHearts && Hearts <= 0; public IReadOnlyList<int> Gone => _gone; public bool Used(Helper h) => _used.Contains(h);
        /// <summary>One star for each heart that is left.</summary>
        public int Stars => Lost ? 0 : Hearts;

        public Session(Mode mode, QuestionBank bank, int seed, int level = 0, int day = 0)
        {
            Mode = mode; Level = level; Day = day; _rng = new Rng(seed); if (bank.All.Count == 0) throw new InvalidOperationException("There are no questions");
            _list = mode == Mode.Level ? Journey.ForLevel(bank, level, _rng) : mode == Mode.Daily ? Journey.ForDay(bank, day) : mode == Mode.Guide ? Journey.ForGuide(bank) : _rng.Mix(bank.All);
            if (_list.Count == 0) _list = _rng.Mix(bank.All).GetRange(0, 1); if (mode == Mode.Rush) Left = Max = RushTime; Load();
        }

        void Load()
        {
            if (_at >= _list.Count) { var last = Now; _list = _rng.Mix(_list); _at = 0; if (_list.Count > 1 && _list[0] == last) (_list[0], _list[1]) = (_list[1], _list[0]); }
            Now = _list[_at++]; Locked = false; Picked = -1; _gone.Clear(); _used.Clear(); if (Mode != Mode.Rush) Left = Max = PerQuestion;
            if (Now.TrueFalse) { Shown = new[] { QuestionBank.Yes, QuestionBank.No }; RightIndex = Now.Right == QuestionBank.Yes ? 0 : 1; }
            else { Shown = _rng.Mix(Now.Answers).ToArray(); RightIndex = Array.IndexOf(Shown, Now.Right); }
        }

        /// <summary>Moves the clock. Returns true at the moment the time runs out.</summary>
        public bool Tick(float seconds)
        {
            if (!Timed || Finished || (Locked && Mode != Mode.Rush)) return false; Left = Math.Max(0, Left - seconds); if (Left > 0) return false;
            if (Mode == Mode.Rush) Finished = true; else Answer(-1); return true;
        }

        /// <summary>Answers the question; -1 means no answer in time. Returns whether it was right.</summary>
        public bool Answer(int i)
        {
            if (Locked || Finished) return false; Locked = true; Picked = i; bool ok = i == RightIndex; Log.Add(ok); if (ok) Score++; else if (HasHearts) Hearts--; return ok;
        }

        /// <summary>Goes to the next question, or ends the round.</summary>
        public void Next()
        {
            if (Finished || !Locked) return; Index++; if (Lost || (Total > 0 && Index >= Total)) { Finished = true; return; } Load();
        }

        /// <summary>Stops a round without a fixed length early; what was reached still counts.</summary>
        public void Stop() { if (Mode == Mode.Endless || Mode == Mode.Rush) Finished = true; }

        public bool Can(Helper h) => HasHelpers && !Locked && !Finished && !_used.Contains(h) && (h != Helper.Half || !Now.TrueFalse);
        public bool Use(Helper h)
        {
            if (!Can(h)) return false; _used.Add(h);
            if (h == Helper.Time) { Left += ExtraTime; Max = Math.Max(Max, Left); }
            else if (h == Helper.Half) { var w = new List<int>(); for (int i = 0; i < Shown.Length; i++) if (i != RightIndex) w.Add(i); w = _rng.Mix(w); _gone.Add(w[0]); _gone.Add(w[1]); }
            else { Locked = true; Log.Add(null); Next(); }
            return true;
        }
    }
}
