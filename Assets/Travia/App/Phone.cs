using System;
using System.IO;
using Travia.Core;
using Unity.Notifications;
using Unity.Notifications.Android;
using UnityEngine;

namespace Travia
{
    /// <summary>What only a phone can do: vibrate, share a picture and remind once a day.</summary>
    public static class Phone
    {
        const int Hour = 19;
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib; static AndroidJavaObject Activity => UnityEngine.Android.AndroidApplication.currentActivity;
        static void Vibrate(int ms, int strength) { try { _vib ??= Activity.Call<AndroidJavaObject>("getSystemService", "vibrator"); using (var c = new AndroidJavaClass("android.os.VibrationEffect")) using (var e = c.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, strength)) _vib.Call("vibrate", e); } catch (Exception e) { Debug.LogWarning("Vibration: " + e.Message); } }
        public static void Share(byte[] png, string text)
        {
            try
            {
                string dir = Path.Combine(Application.temporaryCachePath, "share"); Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, "travia.png"), png);
                using (var j = new AndroidJavaClass("com.myapk.travia.SharePicture")) j.CallStatic("open", Activity, "travia.png", text);
            }
            catch (Exception e) { Debug.LogWarning("Share: " + e.Message); }
        }
#else
        static void Vibrate(int ms, int strength) { }
        public static void Share(byte[] png, string text) { string f = Path.Combine(Application.temporaryCachePath, "travia.png"); File.WriteAllBytes(f, png); Debug.Log("Share: " + f + " " + text); }
#endif
        public static void Buzz(PlayerData d, bool strong) { if (d.buzz) Vibrate(strong ? 120 : 25, strong ? 200 : 110); }

        static bool _ready; static void Ready() { if (_ready) return; _ready = true; var a = NotificationCenterArgs.Default; a.AndroidChannelId = "maalinle"; a.AndroidChannelName = Words.T("bell.channel"); a.AndroidChannelDescription = Words.T("bell.channel"); a.AndroidSmallIcon = "travia_small"; a.PresentationOptions = NotificationPresentation.Alert | NotificationPresentation.Sound; NotificationCenter.Initialize(a); }
        /// <summary>Asks once whether reminders are allowed (Android 13 and newer show a question). When the player switches them on but Android would not ask any more, the settings of the phone open instead.</summary>
        public static void AskForReminders(PlayerData d, bool switchedOn = false)
        {
            if (d.bellAsked || !d.bell) return; d.bellAsked = true; if (Application.isEditor) return; try
            {
                Ready();
                var now = AndroidNotificationCenter.UserPermissionToPost; if (switchedOn && (now == PermissionStatus.NotificationsBlockedForApp || now == PermissionStatus.Denied && !AndroidNotificationCenter.ShouldShowPermissionToPostRationale)) { NotificationCenter.OpenNotificationSettings(); return; }
                NotificationCenter.RequestPermission();
            }
            catch (Exception e) { Debug.LogWarning("Reminder: " + e.Message); }
        }
        /// <summary>Plans one reminder a day at seven in the evening, not today when today's quiz is done.</summary>
        public static void Remind(PlayerData d, int today)
        {
            if (Application.isEditor) return; try
            {
                Ready(); NotificationCenter.CancelAllScheduledNotifications(); NotificationCenter.CancelAllDeliveredNotifications(); foreach (int id in new[] { 1, 2 }) AndroidNotificationCenter.CancelScheduledNotification(id); /* by name, because after some days away Unity forgets the repeating one, and it would ring on although reminders are off */ if (!d.bell || !d.started) return; bool done = d.lastDay == today || d.lastDay == today + 1; /* the second one: flown west */ var at = DateTime.Today.AddDays(done ? d.lastDay + 1 - today : 0).AddHours(Hour); if (at <= DateTime.Now) at = at.AddDays(1);
                // Android may bring a repeating reminder many hours late, but a single one within about an hour. So the next one is single, and the others follow if the game stays closed.
                // NotificationDateTimeSchedule would forget the date of a repeating one and ring today, so this uses the Android part directly.
                void Bell(int id, DateTime day, TimeSpan? again) => AndroidNotificationCenter.SendNotificationWithExplicitID(new AndroidNotification { Title = Words.T("bell.title"), Text = Words.T("bell.text"), SmallIcon = "travia_small", FireTime = day, RepeatInterval = again }, "maalinle", id);
                Bell(1, at, null); Bell(2, at.AddDays(1), TimeSpan.FromDays(1));
            }
            catch (Exception e) { Debug.LogWarning("Reminder: " + e.Message); }
        }
    }
}
