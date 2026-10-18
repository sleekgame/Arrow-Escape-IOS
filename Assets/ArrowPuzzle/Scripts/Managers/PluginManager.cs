using System.Collections;
using UnityEngine;
// using Facebook.Unity;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Messaging;

public class PluginManager : MonoBehaviour
{
    // private AppUpdateManager appUpdateManager;
    [SerializeField] bool enableAnalyticsLog = true;
    private bool isInitializing;

    private IEnumerator Start()
    {
        if (isInitializing)
            yield break;

        isInitializing = true;

        InitializeFirebase();
        yield return null;

        // yield return InitializeFacebook();
        // yield return null;

        isInitializing = false;
    }

    private void InitializeFirebase()
    {
        FirebaseAnalytics.SetAnalyticsCollectionEnabled(enableAnalyticsLog);
        Crashlytics.IsCrashlyticsCollectionEnabled = enableAnalyticsLog;

        FirebaseMessaging.TokenReceived += OnTokenReceived;
        FirebaseMessaging.MessageReceived += OnMessageReceived;
    }

    // private IEnumerator InitializeFacebook()
    // {
    //     if (FB.IsInitialized)
    //     {
    //         FB.ActivateApp();
    //         FB.Mobile.SetAutoLogAppEventsEnabled(true);
    //         FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
    //         yield break;
    //     }

    //     bool initializationComplete = false;
    //     FB.Init(() =>
    //     {
    //         initializationComplete = true;
    //         OnInitComplete();
    //     });

    //     float timeout = Time.realtimeSinceStartup + 10f;
    //     while (!initializationComplete && Time.realtimeSinceStartup < timeout)
    //         yield return null;

    //     if (!initializationComplete)
    //         Debug.LogWarning("Facebook SDK initialization timed out.");
    // }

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

    // void OnInitComplete()
    // {
    //     if (FB.IsInitialized)
    //     {
    //         FB.ActivateApp();
    //         Debug.Log("Facebook SDK Initialized");
    //         FB.Mobile.SetAutoLogAppEventsEnabled(true);
    //         FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
    //     }
    // }


    // Unity will call OnApplicationPause(false) when an app is resumed
    // from the background
    // void OnApplicationPause(bool pauseStatus)
    // {
    //     // Check the pauseStatus to see if we are in the foreground
    //     // or background
    //     if (!pauseStatus)
    //     {
    //         //app resume
    //         if (FB.IsInitialized)
    //         {
    //             FB.ActivateApp();
    //             FB.Mobile.SetAutoLogAppEventsEnabled(true);
    //             FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
    //         }
    //         else
    //         {
    //             //Handle FB.Init
    //             FB.Init(() =>
    //             {
    //                 FB.ActivateApp();
    //                 FB.Mobile.SetAutoLogAppEventsEnabled(true);
    //                 FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
    //             });
    //         }
    //     }
    // }
}
