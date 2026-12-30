using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Travia.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Travia.PlayTests
{
    /// <summary>Rare moments that once went wrong: back after the last answer, midnight, a save cut off half-way, a message on the shared picture.</summary>
    public sealed class Moments : Robot
    {
        DateTime _day; void Begin() { _day = new DateTime(2026, 12, 23, 23, 0, 0); App.Clock = () => _day; _app.P.D.started = true; _app.P.D.coins = 1000; _app.Screens.Map(); }
        Label Message => Root.Q<Label>(null, "toast"); bool Has(string text) => Root.Query<Label>().ToList().Any(l => l.text == text);
        IEnumerator PlayAll(Mode mode, int level, bool goOnAtTheEnd) { _app.Screens.Play(mode, level); yield return null; var s = _app.Screens.S; for (int i = 0; i < s.Total; i++) { yield return Answer(true); if (i < s.Total - 1 || goOnAtTheEnd) { Press(Words.T("common.continue")); yield return null; } } }

        [UnityTest] public IEnumerator BackAfterTheLastAnswerKeepsTheResult()
        {
            Begin(); yield return PlayAll(Mode.Daily, 0, false); _app.Screens.Back(); yield return null; Assert.AreEqual("tally", Now); Assert.AreEqual(1, _app.P.D.streak);
            yield return PlayAll(Mode.Level, 0, false); _app.Screens.Back(); yield return null; Assert.AreEqual("done", Now); Assert.AreEqual(1, _app.P.D.level);
            _app.Screens.Play(Mode.Level, 1); yield return null; yield return Answer(true); _app.Screens.Back(); yield return null; Assert.AreEqual("quiz", Now); Assert.IsTrue(_app.Screens.HasSheet, "In the middle of a level, back still asks");
        }

        [UnityTest] public IEnumerator MidnightBringsTheNewDay()
        {
            Begin(); yield return PlayAll(Mode.Daily, 0, true); _app.Screens.Map(); while (Now == "badge") _app.Screens.Map(); yield return null; Assert.IsNull(Root.Q(null, "dot")); _day = _day.AddHours(2); yield return null; yield return null; Assert.IsNotNull(Root.Q(null, "dot"), "The map still shows yesterday");
            yield return PlayAll(Mode.Daily, 0, true); _app.Screens.Daily(); yield return null; Assert.IsTrue(Has(Words.T("daily.done"))); _day = _day.AddDays(1); yield return null; yield return null; Assert.AreEqual("daily", Now); Assert.IsFalse(Has(Words.T("daily.done")), "The daily screen still shows yesterday");
            // The same with the shop open: a day was missed, so one streak saver is used, and the shop shows it.
            var d = _app.P.D; d.savers = 2; d.streak = 3; d.lastDay = App.Today - 1; _app.Screens.Shop(); yield return null; Assert.IsTrue(Has(Words.T("shop.saver.have", 2))); _day = _day.AddDays(1); yield return null; yield return null; Assert.AreEqual("shop", Now); Assert.AreEqual(1, d.savers); Assert.AreEqual(3, d.streak); Assert.IsTrue(Has(Words.T("shop.saver.have", 1)), "The shop still shows yesterday");
        }

        [UnityTest] public IEnumerator ADailyQuizGivenUpOnAnotherDayEndsTheRow()
        {
            Begin(); var d = _app.P.D; d.streak = 4; d.lastDay = App.Today - 1; _app.Screens.Play(Mode.Daily); yield return null; yield return Answer(true); _day = _day.AddDays(1); _app.Screens.Returned(); _app.Screens.Back(); yield return Wait(.4f); Press(Words.T("quiz.leave")); yield return null;
            Assert.AreEqual("map", Now); Assert.AreEqual(0, d.streak, "A day was missed, but the map still shows the old row");
        }

        [UnityTest] public IEnumerator TheNameStaysWhenBackClosesTheKeyboard()
        {
            Begin(); _app.Screens.Name(); yield return Wait(.5f); var f = Root.Q<TextField>(); f.Focus(); yield return Wait(.3f); f.value = "Cabdi"; yield return Wait(.3f);
            f.value = ""; f.Blur(); /* what Unity does when the keyboard is cancelled */ yield return Wait(.3f); Assert.AreEqual("Cabdi", f.value);
            f.Focus(); yield return Wait(.3f); f.value = ""; yield return Wait(.3f); f.Blur(); yield return Wait(.3f); Assert.AreEqual("", f.value, "A name that the player deleted came back"); f.Focus(); yield return Wait(.3f); f.value = "Cabd"; yield return Wait(.3f); f.value = "Cabdi"; f.Blur(); yield return Wait(.3f); Assert.AreEqual("Cabdi", f.value, "The last letter got lost");
        }

        [UnityTest] public IEnumerator TheNameIsTypedAboveTheKeyboard()
        {
            Begin(); _app.Screens.Name(); yield return Wait(.5f); var f = Root.Q<TextField>(); var part = f.parent; f.Focus(); yield return Wait(.6f); Assert.IsTrue(part.ClassListContains("typing"), "The keyboard covers the name"); Assert.Less(f.worldBound.yMax, Root.layout.height * .5f);
            f.Blur(); yield return Wait(.1f); Assert.IsTrue(part.ClassListContains("typing"), "The button slips away under the finger"); yield return Wait(.6f); Assert.IsFalse(part.ClassListContains("typing"));
        }

        [UnityTest] public IEnumerator TheEndOfTheJourneyCanBeRead()
        {
            Begin(); var d = _app.P.D; d.level = 29; while (d.stars.Count < 29) d.stars.Add(3); d.xp = 150; yield return PlayAll(Mode.Level, 29, true); Assert.AreEqual("done", Now); Assert.AreEqual(Words.T("level.finished"), Message.text);
            yield return Wait(2); Assert.AreEqual(Words.T("level.finished"), Message.text, "The next message came too early"); yield return Wait(1.5f); Assert.AreEqual(Words.T("done.levelup", 2, Progress.CoinsLevelUp), Message.text);
        }

        [UnityTest] public IEnumerator ASaveThatWasCutOffIsNotLost()
        {
            Begin(); var d = _app.P.D; d.coins = 111; _app.Save(); _app.Save(); d.coins = 222; File.WriteAllText(_save + ".new", JsonUtility.ToJson(d)); File.Delete(_save); yield return Again(); Assert.AreEqual(222, _app.P.D.coins, "The newest numbers were complete, only the name was not changed yet");
            _app.Save(); _app.Save(); File.WriteAllText(_save, "{\"coins\":"); yield return Again(); Assert.AreEqual(222, _app.P.D.coins); StringAssert.Contains("222", File.ReadAllText(_save + ".bak"), "The broken file replaced the good copy");
        }
        IEnumerator Again() { UnityEngine.Object.DestroyImmediate(_app.gameObject); yield return null; yield return StartApp(); }

        [UnityTest] public IEnumerator NoMessageOnTheSharedPicture()
        {
            Begin(); yield return PlayAll(Mode.Level, 0, true); Press(Words.T("done.share")); yield return Wait(.3f); _app.Screens.Toast("x"); yield return null; Press(Words.T("done.share")); yield return null; Assert.AreEqual(DisplayStyle.None, Message.style.display.value); if (Application.isBatchMode) yield break; /* without a window Unity never takes the picture */ yield return Wait(2); Assert.AreEqual(DisplayStyle.Flex, Message.style.display.value);
        }
    }
}
