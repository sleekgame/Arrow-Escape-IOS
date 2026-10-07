using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_ANDROID
using UnityEngine.Android;
using Unity.Notifications.Android;
#endif

/// <summary>
/// ArrowGameNotificationManager
/// -----------------------------------------------------------------------------------
/// - Android-only local notification system for the Arrow Game.
/// - Checks + requests POST_NOTIFICATIONS runtime permission (Android 13 / API 33+).
/// - Tracks the hour-of-day the user plays the most (play-time heat map via PlayerPrefs).
/// - First time user ever opens the game -> schedules 3 notifications on Day 1,
///   4 hours apart, skipping night hours.
/// - Every time the app goes to background / quits -> schedules a FULL WEEK
///   (7 days) of notifications, one per day, fired at the user's most-played
///   hour of the day (never during night hours).
/// - Title + Message are picked from a pool using a "shuffle-bag" so consecutive
///   notifications never repeat the same text.
/// -----------------------------------------------------------------------------------
/// Attach this script to a persistent GameObject (e.g. "NotificationManager")
/// in your very first scene. Call nothing else manually - it's all automatic.
/// -----------------------------------------------------------------------------------
/// </summary>
public class ArrowGameNotificationManager : MonoBehaviour
{
    public static ArrowGameNotificationManager Instance { get; private set; }

    [Header("Channel Settings")]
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

    // ---- PlayerPrefs Keys ----
    private const string PREF_FIRST_LAUNCH_DONE = "AG_FirstLaunchNotifDone";
    private const string PREF_HOUR_PLAYTIME_PREFIX = "AG_HourPlaytime_"; // + hour(0-23)
    private const string PREF_LAST_MSG_INDEX = "AG_LastUsedMsgIndex";
    private const string PREF_SHUFFLE_BAG = "AG_ShuffleBagRemaining"; // csv of remaining indices

    private DateTime sessionStartTime;

    // ---- Message Pool (Title | Body) - add / edit as many as you like ----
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

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

#if UNITY_ANDROID
        InitializeNotificationChannel();
        RequestNotificationPermissionIfNeeded();
#endif
        sessionStartTime = DateTime.Now;

        // First ever launch -> schedule Day-1 notifications immediately
        if (PlayerPrefs.GetInt(PREF_FIRST_LAUNCH_DONE, 0) == 0)
        {
#if UNITY_ANDROID
            ScheduleFirstDayNotifications();
#endif
            PlayerPrefs.SetInt(PREF_FIRST_LAUNCH_DONE, 1);
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            // App going to background -> record play time + reschedule week
            // TrackSessionPlayTime();
#if UNITY_ANDROID
            ScheduleWeeklyNotifications();
#endif
        }
        else
        {
            // App resumed -> new session starts
            sessionStartTime = DateTime.Now;
        }
    }

    private void OnApplicationQuit()
    {
        // TrackSessionPlayTime();
#if UNITY_ANDROID
        ScheduleWeeklyNotifications();
#endif
    }

    // =========================================================================================
    // PERMISSION HANDLING (Android 13 / API 33+ needs runtime POST_NOTIFICATIONS permission)
    // =========================================================================================
#if UNITY_ANDROID
    private void RequestNotificationPermissionIfNeeded()
    {
        if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += permission =>
            {
                Debug.Log("[ArrowGameNotification] Notification permission GRANTED.");
            };
            callbacks.PermissionDenied += permission =>
            {
                Debug.LogWarning("[ArrowGameNotification] Notification permission DENIED by user.");
            };
            callbacks.PermissionDeniedAndDontAskAgain += permission =>
            {
                Debug.LogWarning("[ArrowGameNotification] Permission denied permanently. " +
                                 "User must enable it manually from device Settings.");
            };
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS", callbacks);
        }
        else
        {
            Debug.Log("[ArrowGameNotification] Notification permission already granted.");
        }
    }

    /// <summary>Public helper - call from a Settings button if you want to re-check/ask again.</summary>
    public bool IsNotificationPermissionGranted()
    {
        return Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS");
    }

    public void RequestPermissionManually()
    {
        RequestNotificationPermissionIfNeeded();
    }

    // =========================================================================================
    // CHANNEL SETUP
    // =========================================================================================
    private void InitializeNotificationChannel()
    {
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
    }

    // =========================================================================================
    // PLAY TIME TRACKING  (to find the hour-of-day user plays the most)
    // =========================================================================================
    private void TrackSessionPlayTime()
    {
        TimeSpan sessionDuration = DateTime.Now - sessionStartTime;
        if (sessionDuration.TotalSeconds < 1) return;

        int startHour = sessionStartTime.Hour;
        string key = PREF_HOUR_PLAYTIME_PREFIX + startHour;
        float existing = PlayerPrefs.GetFloat(key, 0f);
        PlayerPrefs.SetFloat(key, existing + (float)sessionDuration.TotalMinutes);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Returns the hour (0-23) the user has historically played the most,
    /// skipping night hours entirely. Falls back to fallbackEveningHour
    /// if no data exists yet or all played hours happen to be night hours.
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

        var sorted = hourScores.OrderByDescending(x => x.minutes);
        foreach (var entry in sorted)
        {
            if (!IsNightHour(entry.hour))
                return entry.hour;
        }

        // every recorded hour happens to fall in night range -> use fallback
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
        List<int> bag;
        if (string.IsNullOrEmpty(csv))
        {
            bag = new List<int>();
        }
        else
        {
            bag = csv.Split(',').Where(s => s.Length > 0).Select(int.Parse).ToList();
        }

        if (bag.Count == 0)
        {
            // refill bag with all indices except the very last used one (avoid repeat at wrap-around)
            int lastUsed = PlayerPrefs.GetInt(PREF_LAST_MSG_INDEX, -1);
            for (int i = 0; i < messagePool.Length; i++)
            {
                if (i != lastUsed) bag.Add(i);
            }
            if (bag.Count == 0)
            {
                for (int i = 0; i < messagePool.Length; i++) bag.Add(i);
            }
            // shuffle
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
    /// First ever app open -> 3 notifications, 4 hours apart, on Day 1 only.
    /// Any notification that would land in night hours gets pushed to next
    /// available daytime hour instead of being dropped.
    /// </summary>
    private void ScheduleFirstDayNotifications()
    {
        DateTime cursor = DateTime.Now;

        for (int i = 0; i < firstDayNotificationCount; i++)
        {
            cursor = cursor.AddHours(firstDayGapHours);
            DateTime fireTime = AdjustIfNightTime(cursor);
            SendScheduledNotification(fireTime, $"first_day_{i}");
        }
    }

    /// <summary>
    /// Called every time the app is backgrounded/closed.
    /// Cancels any previously scheduled (not-yet-fired) notifications and
    /// re-schedules a fresh 7-day plan, one notification per day, fired at
    /// the user's most-played hour (skipping night hours).
    /// </summary>
    private void ScheduleWeeklyNotifications()
    {
        AndroidNotificationCenter.CancelAllScheduledNotifications();

        int bestHour = GetMostPlayedHour(); // already guaranteed non-night
        DateTime now = DateTime.Now;

        for (int dayOffset = 1; dayOffset <= daysToSchedule; dayOffset++)
        {
            DateTime targetDate = now.Date.AddDays(dayOffset);
            DateTime fireTime = new DateTime(
                targetDate.Year, targetDate.Month, targetDate.Day,
                bestHour, 0, 0);

            // safety check (should never trigger since bestHour is pre-filtered)
            fireTime = AdjustIfNightTime(fireTime);

            SendScheduledNotification(fireTime, $"week_day_{dayOffset}");
        }

        Debug.Log($"[ArrowGameNotification] Scheduled {daysToSchedule} days of notifications " +
                  $"at hour {bestHour}:00 (user's most active time).");
    }

    /// <summary>
    /// If a given DateTime falls inside the night window, push it forward
    /// to nightEndHour of the same day (or next day if already past that too).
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
        var (title, body) = GetNextMessage();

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
        Debug.Log($"[ArrowGameNotification] [{debugTag}] Scheduled '{title}' at {fireTime}");
    }

    // =========================================================================================
    // OPTIONAL: call this to wipe everything (e.g. on logout / reset)
    // =========================================================================================
    public void CancelAllNotifications()
    {
#if UNITY_ANDROID
        AndroidNotificationCenter.CancelAllNotifications();
#endif
    }
#endif
}
