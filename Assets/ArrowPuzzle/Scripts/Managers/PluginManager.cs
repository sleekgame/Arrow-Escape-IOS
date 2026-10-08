using System.Collections;
using UnityEngine;
// using Google.Play.AppUpdate;
// using Facebook.Unity;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Messaging;

public class PluginManager : MonoBehaviour
{
    // private AppUpdateManager appUpdateManager;
    [SerializeField] bool enableAnalyticsLog = true;
    private bool isInitializing;

    void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        CheckPrivateDNS();
#endif
    }

    private IEnumerator Start()
    {
        if (isInitializing)
            yield break;

        isInitializing = true;

        InitializeFirebase();
        yield return null;

        yield return InitializeFacebook();
        yield return null;

#if UNITY_ANDROID && !UNITY_EDITOR
        InitializeAppUpdate();
#endif

        isInitializing = false;
    }

    private void InitializeFirebase()
    {
        FirebaseAnalytics.SetAnalyticsCollectionEnabled(enableAnalyticsLog);
        Crashlytics.IsCrashlyticsCollectionEnabled = enableAnalyticsLog;

        FirebaseMessaging.TokenReceived += OnTokenReceived;
        FirebaseMessaging.MessageReceived += OnMessageReceived;
    }

    private IEnumerator InitializeFacebook()
    {
        // if (FB.IsInitialized)
        // {
        //     FB.ActivateApp();
        //     FB.Mobile.SetAutoLogAppEventsEnabled(true);
        //     FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
        //     yield break;
        // }

        bool initializationComplete = false;
        // FB.Init(() =>
        // {
        //     initializationComplete = true;
        //     OnInitComplete();
        // });

        float timeout = Time.realtimeSinceStartup + 10f;
        while (!initializationComplete && Time.realtimeSinceStartup < timeout)
            yield return null;

        if (!initializationComplete)
            Debug.LogWarning("Facebook SDK initialization timed out.");
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void InitializeAppUpdate()
    {
        appUpdateManager = new AppUpdateManager();
        CheckForUpdate();
    }
#endif

    private void OnDestroy()
    {
        FirebaseMessaging.TokenReceived -= OnTokenReceived;
        FirebaseMessaging.MessageReceived -= OnMessageReceived;
    }

    void OnTokenReceived(object sender, TokenReceivedEventArgs token)
    {
        Debug.Log("FCM Token: " + token.Token);
    }

    void OnMessageReceived(object sender, MessageReceivedEventArgs e)
    {
        Debug.Log("Notification Received");
    }

    void OnInitComplete()
    {
        // if (FB.IsInitialized)
        // {
        //     FB.ActivateApp();
        //     Debug.Log("Facebook SDK Initialized");
        //     FB.Mobile.SetAutoLogAppEventsEnabled(true);
        //     FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
        // }
    }

    // void StartUpdate(AppUpdateInfo info)
    // {
    //     appUpdateManager.StartUpdate(
    //         info,
    //         AppUpdateOptions.ImmediateAppUpdateOptions()
    //     );
    // }

    void CheckForUpdate()
    {
        // var appUpdateInfoOperation = appUpdateManager.GetAppUpdateInfo();

        // appUpdateInfoOperation.Completed += (operation) =>
        // {
        //     if (operation.Error != AppUpdateErrorCode.NoError)
        //     {
        //         Debug.Log("Update check failed: " + operation.Error);
        //         return;
        //     }

        //     var appUpdateInfo = operation.GetResult();

        //     if (appUpdateInfo.UpdateAvailability == UpdateAvailability.UpdateAvailable)
        //     {
        //         StartUpdate(appUpdateInfo);
        //     }
        // };
    }

    // --------------------------------------------------
    // DNS 
    // --------------------------------------------------
    private void CheckPrivateDNS()
    {
        try
        {
            using (AndroidJavaClass settingsGlobal =
                   new AndroidJavaClass("android.provider.Settings$Global"))
            using (AndroidJavaClass unityPlayer =
                   new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity =
                    unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

                AndroidJavaObject resolver =
                    activity.Call<AndroidJavaObject>("getContentResolver");

                string dnsMode = settingsGlobal.CallStatic<string>(
                    "getString",
                    resolver,
                    "private_dns_mode"
                );

                if (!string.IsNullOrEmpty(dnsMode) &&
                    dnsMode.ToLower() != "off")
                {
                    ShowPopup(activity);
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.Log("DNS Check Error: " + e.Message);
        }
    }

    private void ShowPopup(AndroidJavaObject activity)
    {
        activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            AndroidJavaObject builder =
                new AndroidJavaObject(
                    "android.app.AlertDialog$Builder",
                    activity);

            builder.Call<AndroidJavaObject>("setTitle",
                "Private DNS Detected");

            builder.Call<AndroidJavaObject>("setMessage",
                "Your phone is using Private DNS.\n\n" +
                "This may block ads from loading.\n\n" +
                "To disable:\n" +
                "1. Open Settings\n" +
                "2. Network & Internet\n" +
                "3. Private DNS\n" +
                "4. Select Off or Automatic\n" +
                "5. Save changes");

            builder.Call<AndroidJavaObject>("setCancelable", false);

            builder.Call<AndroidJavaObject>(
                "setPositiveButton",
                "Open Settings",
                new DialogClickListener(activity));

            builder.Call<AndroidJavaObject>(
                "setNegativeButton",
                "Later",
                null);

            AndroidJavaObject dialog = builder.Call<AndroidJavaObject>("create");
            dialog.Call("show");
        }));
    }

}

public class DialogClickListener : AndroidJavaProxy
{
    private AndroidJavaObject activity;

    public DialogClickListener(AndroidJavaObject activity)
        : base("android.content.DialogInterface$OnClickListener")
    {
        this.activity = activity;
    }

    public void onClick(AndroidJavaObject dialog, int which)
    {
        AndroidJavaObject intent =
            new AndroidJavaObject(
                "android.content.Intent",
                "android.settings.WIRELESS_SETTINGS");

        activity.Call("startActivity", intent);
    }

    // Unity will call OnApplicationPause(false) when an app is resumed
    // from the background
    void OnApplicationPause(bool pauseStatus)
    {
        // Check the pauseStatus to see if we are in the foreground
        // or background
        if (!pauseStatus)
        {
            //app resume
            // if (FB.IsInitialized)
            // {
            //     FB.ActivateApp();
            //     FB.Mobile.SetAutoLogAppEventsEnabled(true);
            //     FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
            // }
            // else
            // {
            //     //Handle FB.Init
            //     FB.Init(() =>
            //     {
            //         FB.ActivateApp();
            //         FB.Mobile.SetAutoLogAppEventsEnabled(true);
            //         FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
            //     });
            // }
        }
    }
}
