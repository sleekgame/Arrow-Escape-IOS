using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_ANDROID
using UnityEngine.Android;
using Unity.Notifications.Android;
#elif UNITY_IOS
using Unity.Notifications.iOS;
#endif

/// <summary>
/// ArrowGameNotificationManager  (Android + iOS)
/// -----------------------------------------------------------------------------------
/// - Local notification system for the Arrow Game on Android AND iOS.
/// - Android: requests POST_NOTIFICATIONS runtime permission (API 33+).
/// - iOS: requests notification authorization (Alert / Badge / Sound) once.
/// - Tracks the hour-of-day the user plays the most (play-time heat map via PlayerPrefs).
/// - First ever launch -> schedules 3 notifications on Day 1, 4 hours apart, skipping night hours.
/// - Every time the app goes to background / quits -> schedules a FULL WEEK (7 days)
///   of notifications, one per day, at the user's most-played hour (never at night).
/// - Title + Message are picked via a "shuffle-bag" so consecutive texts never repeat.
/// -----------------------------------------------------------------------------------
/// Attach to a persistent GameObject in your very first scene. Everything is automatic.
/// -----------------------------------------------------------------------------------
/// </summary>
public class ArrowGameNotificationManager : MonoBehaviour
{
    public static ArrowGameNotificationManager Instance { get; private set; }

    [Header("Channel Settings (Android only)")]
    [SerializeField] private string channelId = "arrow_game_channel";
    [SerializeField] private string channelName = "Arrow Game Reminders";
    [SerializeField] private string channelDescription = "Daily reminders to play Arrow Game";

    [Header("Night Time Window (No notifications in this range)")]
    [Range(0, 23)] [SerializeField] private int nightStartHour = 22; // 10 PM
    [Range(0, 23)] [SerializeField] private int nightEndHour = 7;    // 7 AM
    [SerializeField] private int fallbackEveningHour = 19;           // used if most-played hour is night

    [Header("First Day Settings")]
    [SerializeField] private int firstDayNotificationCount = 3;
    [SerializeField] private int firstDayGapHours = 4;

    [Header("Weekly Settings")]
    [SerializeField] private int daysToSchedule = 7;

    [Header("Play Time Tracking")]
    [Tooltip("Records which hour of the day the user plays. Turn off only for testing.")]
    [SerializeField] private bool trackPlayTime = true;

    // ---- PlayerPrefs Keys ----
    private const string PREF_FIRST_LAUNCH_DONE = "AG_FirstLaunchNotifDone";
    private const string PREF_FIRST_LAUNCH_TICKS = "AG_FirstLaunchTicks";
    private const string PREF_HOUR_PLAYTIME_PREFIX = "AG_HourPlaytime_"; // + hour(0-23)
    private const string PREF_LAST_MSG_INDEX = "AG_LastUsedMsgIndex";
    private const string PREF_SHUFFLE_BAG = "AG_ShuffleBagRemaining"; // csv of remaining indices

    private DateTime sessionStartTime;

    // ---- Message Pool (Title | Body) ----
    private readonly (string title, string body)[] messagePool = new (string, string)[]
    {
        ("Don't Miss Your Mark!", "Come back to Arrow Game and beat your record! 🏹"),
        ("Challenge Time!", "A new level awaits you. Aim & Shoot! 🎯"),
        ("Remember Your High Score?", "You can still beat it. Play Now!"),
        ("Bored? Let's Play!", "Take a few minutes and play Arrow Game. 🔥"),
        ("Daily Streak Alert", "Don't let your streak break! Play right now."),
        ("New Reward Waiting", "A special reward has unlocked for you! 🎁"),
        ("Practice Makes Perfect", "Make your aim sharper. Open Arrow Game."),
        ("Missed You!", "Arrow Game misses you. Come back!"),
        ("Level Up Time", "It's time to clear a new level."),
        ("Beat Your Friends", "Get your name to the top of the Leaderboard! 🏆")
    };

    // =========================================================================================
    // UNITY LIFECYCLE
    // =========================================================================================
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        sessionStartTime = DateTime.Now;
        StartCoroutine(InitRoutine());
    }

    private IEnumerator InitRoutine()
    {
        InitializePlatform();

#if UNITY_ANDROID
        RequestAndroidPermissionIfNeeded();
#elif UNITY_IOS
        // iOS permission prompt is async - wait for the user's answer before scheduling
        yield return RequestIOSPermission();
#endif

        ClearDisplayedNotifications();

        // First ever launch -> schedule Day-1 notifications immediately
        if (PlayerPrefs.GetInt(PREF_FIRST_LAUNCH_DONE, 0) == 0)
        {
            PlayerPrefs.SetString(PREF_FIRST_LAUNCH_TICKS, DateTime.Now.Ticks.ToString());
            PlayerPrefs.SetInt(PREF_FIRST_LAUNCH_DONE, 1);
            PlayerPrefs.Save();

            if (CanSchedule())
                ScheduleFirstDayNotifications();
        }

        yield break;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            OnLeavingApp();
        }
        else
        {
            // App resumed -> new session starts, clean up old notifications / badge
            sessionStartTime = DateTime.Now;
            ClearDisplayedNotifications();
        }
    }

    private void OnApplicationQuit()
    {
        OnLeavingApp();
    }

    /// <summary>Record play time, then rebuild the whole notification schedule.</summary>
    private void OnLeavingApp()
    {
        if (trackPlayTime) TrackSessionPlayTime();

        if (!CanSchedule()) return;

        CancelAllScheduled();

        // While still inside the first 24h, keep the Day-1 burst alive (re-anchored to "now"),
        // otherwise the weekly reschedule would wipe it the moment the user backgrounds the app.
        DateTime lastBurst = DateTime.MinValue;
        if (IsInFirstDayWindow())
            lastBurst = ScheduleFirstDayNotifications();

        ScheduleWeeklyNotifications(lastBurst);
    }

    private bool IsInFirstDayWindow()
    {
        string ticks = PlayerPrefs.GetString(PREF_FIRST_LAUNCH_TICKS, "");
        if (string.IsNullOrEmpty(ticks) || !long.TryParse(ticks, out long t)) return false;
        return (DateTime.Now - new DateTime(t)).TotalHours < 24;
    }

    // =========================================================================================
    // PLATFORM LAYER  (all Android / iOS specific code lives here)
    // =========================================================================================
    private void InitializePlatform()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.Initialize();

        var channel = new AndroidNotificationChannel()
        {
            Id = channelId,
            Name = channelName,
            Importance = Importance.High,
            Description = channelDescription,
            EnableVibration = true
        };
        AndroidNotificationCenter.RegisterNotificationChannel(channel);
#endif
        // iOS needs no channel setup.
    }

    private bool CanSchedule()
    {
#if UNITY_IOS
        return IsIOSAuthorized();
#else
        return true;
#endif
    }

    private void CancelAllScheduled()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllScheduledNotifications();
#elif UNITY_IOS
        iOSNotificationCenter.RemoveAllScheduledNotifications();
#endif
    }

    private void ClearDisplayedNotifications()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
#elif UNITY_IOS
        iOSNotificationCenter.RemoveAllDeliveredNotifications();
        iOSNotificationCenter.ApplicationBadge = 0;
#endif
    }

    private void ScheduleNative(DateTime fireTime, string title, string body, string tag)
    {
#if UNITY_ANDROID
        var notification = new AndroidNotification
        {
            Title = title,
            Text = body,
            FireTime = fireTime,
            SmallIcon = "icon_small", // must exist under Project Settings > Mobile Notifications
            LargeIcon = "icon_large", // optional, set up same place
            ShouldAutoCancel = true
        };
        AndroidNotificationCenter.SendNotification(notification, channelId);
#elif UNITY_IOS
        var trigger = new iOSNotificationCalendarTrigger
        {
            Year = fireTime.Year,
            Month = fireTime.Month,
            Day = fireTime.Day,
            Hour = fireTime.Hour,
            Minute = fireTime.Minute,
            Second = fireTime.Second,
            UtcTime = false,   // fireTime is device-local time
            Repeats = false
        };

        var notification = new iOSNotification
        {
            Identifier = "arrow_" + tag,
            Title = title,
            Body = body,
            ThreadIdentifier = "arrow_game",
            ShowInForeground = false,
            Trigger = trigger
        };
        iOSNotificationCenter.ScheduleNotification(notification);
#endif
    }

    // =========================================================================================
    // PERMISSION HANDLING
    // =========================================================================================
#if UNITY_ANDROID
    private void RequestAndroidPermissionIfNeeded()
    {
        // Android 13 / API 33+ needs runtime POST_NOTIFICATIONS permission
        if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += permission =>
                Debug.Log("[ArrowGameNotification] Notification permission GRANTED.");
            callbacks.PermissionDenied += permission =>
                Debug.LogWarning("[ArrowGameNotification] Notification permission DENIED by user.");
            callbacks.PermissionDeniedAndDontAskAgain += permission =>
                Debug.LogWarning("[ArrowGameNotification] Permission denied permanently. " +
                                 "User must enable it manually from device Settings.");
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS", callbacks);
        }
        else
        {
            Debug.Log("[ArrowGameNotification] Notification permission already granted.");
        }
    }
#elif UNITY_IOS
    private IEnumerator RequestIOSPermission()
    {
        var settings = iOSNotificationCenter.GetNotificationSettings();
        if (settings.AuthorizationStatus != AuthorizationStatus.NotDetermined)
            yield break; // already answered earlier (iOS only ever asks once)

        var options = AuthorizationOption.Alert | AuthorizationOption.Badge | AuthorizationOption.Sound;
        using (var request = new AuthorizationRequest(options, false))
        {
            while (!request.IsFinished)
                yield return null;

            Debug.Log($"[ArrowGameNotification] iOS permission granted: {request.Granted}, " +
                      $"error: {request.Error}");
        }
    }

    private bool IsIOSAuthorized()
    {
        var status = iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
        return status == AuthorizationStatus.Authorized
            || status == AuthorizationStatus.Provisional
            || status == AuthorizationStatus.Ephemeral;
    }
#endif

    /// <summary>Public helper - call from a Settings screen to show the current state.</summary>
    public bool IsNotificationPermissionGranted()
    {
#if UNITY_ANDROID
        return Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS");
#elif UNITY_IOS
        return IsIOSAuthorized();
#else
        return false;
#endif
    }

    /// <summary>
    /// Call from a Settings button. Android: asks again (unless permanently denied).
    /// iOS: the system prompt only ever appears once, so if the user denied it
    /// this opens the app's page in the iOS Settings app instead.
    /// </summary>
    public void RequestPermissionManually()
    {
#if UNITY_ANDROID
        RequestAndroidPermissionIfNeeded();
#elif UNITY_IOS
        var status = iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus;
        if (status == AuthorizationStatus.NotDetermined)
            StartCoroutine(RequestIOSPermission());
        else if (status == AuthorizationStatus.Denied)
            Application.OpenURL("app-settings:");
#endif
    }

    // =========================================================================================
    // PLAY TIME TRACKING  (to find the hour-of-day user plays the most)
    // =========================================================================================
    private void TrackSessionPlayTime()
    {
        DateTime now = DateTime.Now;
        TimeSpan sessionDuration = now - sessionStartTime;
        if (sessionDuration.TotalSeconds < 1) return;

        int startHour = sessionStartTime.Hour;
        string key = PREF_HOUR_PLAYTIME_PREFIX + startHour;
        float existing = PlayerPrefs.GetFloat(key, 0f);
        PlayerPrefs.SetFloat(key, existing + (float)sessionDuration.TotalMinutes);
        PlayerPrefs.Save();

        // prevents double counting when Pause and Quit both fire
        sessionStartTime = now;
    }

    /// <summary>
    /// Returns the hour (0-23) the user has historically played the most, skipping night hours.
    /// Falls back to fallbackEveningHour if no data exists or all played hours are night hours.
    /// </summary>
    private int GetMostPlayedHour()
    {
        var hourScores = new List<(int hour, float minutes)>();
        for (int h = 0; h < 24; h++)
        {
            float minutes = PlayerPrefs.GetFloat(PREF_HOUR_PLAYTIME_PREFIX + h, 0f);
            if (minutes > 0f) hourScores.Add((h, minutes));
        }

        if (hourScores.Count == 0)
            return fallbackEveningHour;

        foreach (var entry in hourScores.OrderByDescending(x => x.minutes))
        {
            if (!IsNightHour(entry.hour))
                return entry.hour;
        }

        return fallbackEveningHour;
    }

    private bool IsNightHour(int hour)
    {
        if (nightStartHour < nightEndHour)
            return hour >= nightStartHour && hour < nightEndHour;

        // wraps past midnight, e.g. 22 -> 7
        return hour >= nightStartHour || hour < nightEndHour;
    }

    // =========================================================================================
    // SHUFFLE BAG - ensures title/message never repeats back-to-back across scheduling calls
    // =========================================================================================
    private List<int> GetShuffleBag()
    {
        string csv = PlayerPrefs.GetString(PREF_SHUFFLE_BAG, "");
        List<int> bag = string.IsNullOrEmpty(csv)
            ? new List<int>()
            : csv.Split(',').Where(s => s.Length > 0).Select(int.Parse).ToList();

        if (bag.Count == 0)
        {
            int lastUsed = PlayerPrefs.GetInt(PREF_LAST_MSG_INDEX, -1);
            for (int i = 0; i < messagePool.Length; i++)
            {
                if (i != lastUsed) bag.Add(i);
            }
            if (bag.Count == 0)
            {
                for (int i = 0; i < messagePool.Length; i++) bag.Add(i);
            }
            System.Random rng = new System.Random();
            bag = bag.OrderBy(x => rng.Next()).ToList();
        }
        return bag;
    }

    private void SaveShuffleBag(List<int> bag)
    {
        PlayerPrefs.SetString(PREF_SHUFFLE_BAG, string.Join(",", bag));
        PlayerPrefs.Save();
    }

    private (string title, string body) GetNextMessage()
    {
        List<int> bag = GetShuffleBag();
        int index = bag[0];
        bag.RemoveAt(0);
        SaveShuffleBag(bag);
        PlayerPrefs.SetInt(PREF_LAST_MSG_INDEX, index);
        PlayerPrefs.Save();
        return messagePool[index];
    }

    // =========================================================================================
    // SCHEDULING
    // =========================================================================================

    /// <summary>
    /// 3 notifications, 4 hours apart. Any that would land in night hours are pushed to
    /// the next daytime hour instead of being dropped. Returns the last fire time.
    /// </summary>
    private DateTime ScheduleFirstDayNotifications()
    {
        DateTime cursor = DateTime.Now;
        DateTime last = DateTime.MinValue;

        for (int i = 0; i < firstDayNotificationCount; i++)
        {
            cursor = cursor.AddHours(firstDayGapHours);
            DateTime fireTime = AdjustIfNightTime(cursor);
            SendScheduledNotification(fireTime, $"first_day_{i}");
            last = fireTime;
        }
        return last;
    }

    /// <summary>
    /// One notification per day for the next 7 days at the user's most-played hour.
    /// Caller is responsible for cancelling previously scheduled notifications first.
    /// </summary>
    private void ScheduleWeeklyNotifications(DateTime lastFirstDayFireTime)
    {
        int bestHour = GetMostPlayedHour(); // already guaranteed non-night
        DateTime now = DateTime.Now;

        for (int dayOffset = 1; dayOffset <= daysToSchedule; dayOffset++)
        {
            DateTime targetDate = now.Date.AddDays(dayOffset);
            DateTime fireTime = new DateTime(
                targetDate.Year, targetDate.Month, targetDate.Day,
                bestHour, 0, 0);

            fireTime = AdjustIfNightTime(fireTime); // safety check

            // don't stack right on top of a Day-1 notification
            if (fireTime <= lastFirstDayFireTime.AddHours(firstDayGapHours)) continue;

            SendScheduledNotification(fireTime, $"week_day_{dayOffset}");
        }

        Debug.Log($"[ArrowGameNotification] Scheduled up to {daysToSchedule} days of notifications " +
                  $"at hour {bestHour}:00 (user's most active time).");
    }

    /// <summary>
    /// If a DateTime falls inside the night window, push it forward to nightEndHour
    /// of the same day (or the next day if that is already in the past).
    /// </summary>
    private DateTime AdjustIfNightTime(DateTime dt)
    {
        if (!IsNightHour(dt.Hour)) return dt;

        DateTime adjusted = new DateTime(dt.Year, dt.Month, dt.Day, nightEndHour, 0, 0);
        if (adjusted <= dt) adjusted = adjusted.AddDays(1);
        return adjusted;
    }

    private void SendScheduledNotification(DateTime fireTime, string debugTag)
    {
        if (fireTime <= DateTime.Now.AddSeconds(5)) return; // never schedule in the past

        var (title, body) = GetNextMessage();
        ScheduleNative(fireTime, title, body, debugTag);
        Debug.Log($"[ArrowGameNotification] [{debugTag}] Scheduled '{title}' at {fireTime}");
    }

    // =========================================================================================
    // OPTIONAL: wipe everything (e.g. when the user turns reminders off in Settings)
    // =========================================================================================
    public void CancelAllNotifications()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllNotifications();
#elif UNITY_IOS
        iOSNotificationCenter.RemoveAllScheduledNotifications();
        iOSNotificationCenter.RemoveAllDeliveredNotifications();
#endif
    }
}