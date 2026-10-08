using UnityEngine;
using UnityEngine.Events;
#if UNITY_ANDROID //|| UNITY_IOS
using GoogleMobileAds.Api;
#endif
using static ArrowPuzzle.GeneralDataManager;
using System.Collections;


namespace ArrowPuzzle
{
    public class AdsManager : MonoBehaviour
    {
        internal static AdsManager Inst;
        public bool useTestId;

        #region Variables

        private string 
           _androidBannerID = "",
           _androidRewardVideoID = "",
           _androidInterstitialID = "",
           _splashAndroidInterstitialID = "",
            androidAppOpenID = "";

        private string
            _iosBannerID = "",
            _iosRewardVideoID = "",
            _iosInterstitialID = "",
            _splashIOSInterstitialID = "",
            iosAppOpenID = "";

        private string _bannerID = string.Empty,
            _rewardVideoID = string.Empty,
            _interstitialID = string.Empty,
            _splashInterstitialID = string.Empty,
            appOpenId;
#if UNITY_ANDROID // || UNITY_IOS
        internal BannerView _normalBanner = null;
        private InterstitialAd _interstitialAd;
        private RewardedAd _rewardAd;
        private AppOpenAd appOpenAd;
#endif
        #endregion

        #region Unity Methods

        private void Awake()
        {
            Debug.Log("AdsManager Awake");
            Inst = this;
            Application.targetFrameRate = 120;
            Application.runInBackground = false;

            if (useTestId)
            {
#if UNITY_ANDROID
                //_androidAppID = "ca-app-pub-3940256099942544~3347511713";
                _androidBannerID = "ca-app-pub-3940256099942544/6300978111";
                _androidRewardVideoID = "ca-app-pub-3940256099942544/5224354917";
                _androidInterstitialID = "ca-app-pub-3940256099942544/1033173712";
                _splashAndroidInterstitialID = _androidInterstitialID;
                androidAppOpenID = "ca-app-pub-3940256099942544/9257395921";
#elif UNITY_IPHONE
            //_iosAppID = "ca-app-pub-3940256099942544~1458002511";
            _iosBannerID = "ca-app-pub-3940256099942544/2934735716";
            _iosRewardVideoID = "ca-app-pub-3940256099942544/1712485313";
            _iosInterstitialID = "ca-app-pub-3940256099942544/4411468910";
            _splashIOSInterstitialID = _iosInterstitialID;
            iosAppOpenID = "ca-app-pub-3940256099942544/5575463023";
#endif
            }
            else
            {
                _androidBannerID = "ca-app-pub-1570859923670870/6456821034";
                _androidRewardVideoID = "ca-app-pub-1570859923670870/7255310070";
                _androidInterstitialID = "ca-app-pub-1570859923670870/9881473419";
                _splashAndroidInterstitialID = "ca-app-pub-1570859923670870/9881473419";
                androidAppOpenID = "ca-app-pub-1570859923670870/1316587687";    
            }

#if UNITY_ANDROID
            _bannerID = _androidBannerID;
            _interstitialID = _androidInterstitialID;
            _rewardVideoID = _androidRewardVideoID;
            _splashInterstitialID = _splashAndroidInterstitialID;
            appOpenId = androidAppOpenID;

#elif UNITY_IPHONE
        _bannerID = _iosBannerID;
        _interstitialID = _iosInterstitialID;
        _rewardVideoID = _iosRewardVideoID;
        _splashInterstitialID = _splashIOSInterstitialID;
        appOpenId = iosAppOpenID;
#else
        _bannerID = "unexpected_platform";
        _rewardVideoID = "unexpected_platform";
        _interstitialID = "unexpected_platform";
        appOpenId = "unexpected_platform";
#endif

#if UNITY_ANDROID //|| UNITY_IOS
Debug.Log("Admob Initialize");
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.Initialize(_ => { Debug.Log("Admob Initialized"); });
#endif
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(1f);
            RequestAndLoadInterstitialAd(true);
        }

        private static bool CanShowInterstitialAndBannerAds()
        {
            if (GameManager.gameType == GameManager.GameType.Shape)
                return ShapeLevelToShow > 10;

            return LevelToShow > 10;
        }

        #endregion

        #region InterStitial

        private bool _isRequestSend;
        private bool _skipNextInterstitialAdRequest;
        private UnityAction _interstitialCallBack;

        internal void RequestAndLoadInterstitialAd(bool isSplash = false)
        {
            if (PurchaseAdsRemove || !CanShowInterstitialAndBannerAds()) return;
#if UNITY_ANDROID //|| UNITY_IOS
            if (_interstitialAd != null && _interstitialAd.CanShowAd()) return;

            _isRequestSend = true;
            InterstitialAd.Load(isSplash ? _splashInterstitialID : _interstitialID, CreateAdRequest(), (ad, loadError) =>
            {
                if (loadError != null || ad == null)
                    return;

                _interstitialAd = ad;
                Invoke(nameof(Interstitial_OnAdLoaded), 0.1f);
                ad.OnAdFullScreenContentClosed += () => { Invoke(nameof(Interstitial_Close), 0.1f); };
            });
#endif
        }

        private void Interstitial_OnAdLoaded()
        {
            if (GameManager.activeScreen == GameManager.Screens.Launch && IsSplashInterstitialShowTime())
                ShowInterstitialAd(LoadHomeOnInterstitialClose);
        }

        private static void LoadHomeOnInterstitialClose()
        {
            SplashInterstitialShowCount = 1;
            FindAnyObjectByType<LaunchScreenController>()?.Complete();
        }

        internal void Interstitial_Close() => _interstitialCallBack?.Invoke();

        internal void ShowInterstitialAd(UnityAction callBack)
        {
            if (!CanShowInterstitialAndBannerAds())
            {
                callBack?.Invoke();
                return;
            }

            if (_skipNextInterstitialAdRequest)
            {
                _skipNextInterstitialAdRequest = false;
                callBack?.Invoke();
                return;
            }

            int count = Random.Range(0, 100);

            if(count < 40)
            {
                callBack?.Invoke();
                return;
            }


            if (PurchaseAdsRemove)
            {
                callBack?.Invoke();
                return;
            }

#if UNITY_ANDROID //|| UNITY_IOS
            if (GameManager.activeScreen != GameManager.Screens.Launch) CanShowAppOpen = false;

            if (_interstitialAd == null || !_interstitialAd.CanShowAd())
            {
                CanShowAppOpen = true;
                callBack?.Invoke();
                return;
            }

            _isRequestSend = false;
            _interstitialCallBack = null;
            _interstitialCallBack = callBack;
            _skipNextInterstitialAdRequest = true;
            _interstitialAd.Show();
#else
            callBack?.Invoke();
#endif
        }
        #endregion

        #region Banner Ad
        internal static bool IsBannerAdAvailable;
        private bool isBannerLoadedOnce = false;
#if UNITY_ANDROID //|| UNITY_IOS
        private static bool isBannerRequestPending { get { return AdsManager.Inst._normalBanner != null; } }
#endif
        internal void RequestBannerAd()
        {
            if (PurchaseAdsRemove || !CanShowInterstitialAndBannerAds())
            {
                DestroyBannerAd();
                return;
            }

#if UNITY_ANDROID   //|| UNITY_IOS
            if (isBannerRequestPending)
                return;
            IsBannerAdAvailable = false;
            isBannerLoadedOnce = false;
            _normalBanner = new BannerView(_bannerID,
                AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth), AdPosition.Bottom);
            _normalBanner.OnAdClicked += () => { CanShowAppOpen = false; };
            _normalBanner.OnAdFullScreenContentOpened += () => { CanShowAppOpen = false; };
            _normalBanner.OnBannerAdLoadFailed += _ => { Invoke(nameof(OnNormalBannerFailLoad), 0.1f); };
            _normalBanner.OnBannerAdLoaded += () => { Invoke(nameof(OnNormalBannerLoad), 0.1f); };
            _normalBanner.LoadAd(CreateAdRequest());
#endif
        }

        private void OnNormalBannerFailLoad()
        {
            Debug.Log("Banner Ad Failed to Load");
#if UNITY_ANDROID //|| UNITY_IOS
            if (!isBannerLoadedOnce)
            {
                _normalBanner?.Destroy();
                _normalBanner = null;
            }
#endif
        }

        private void OnNormalBannerLoad()
        {
            Debug.Log("Banner Ad Loaded");
            IsBannerAdAvailable = true;
            isBannerLoadedOnce = true;
        }

        private void DestroyBannerAd()
        {
#if UNITY_ANDROID //|| UNITY_IOS
            _normalBanner?.Destroy();
            _normalBanner = null;
            IsBannerAdAvailable = false;
#endif
        }
        #endregion

        #region Reward Ad
        private UnityAction _rewardAdCallBack;
        private bool _isRewardRequestAlreadySend;

        internal void RequestAndLoadRewardedAd(UnityAction callBack)
        {
            _rewardAdCallBack = null;
            _rewardAdCallBack = callBack;
#if UNITY_ANDROID //|| UNITY_IOS
            GameManager.Inst.adLoaderPanel.SetActive(true);

            if (_rewardAd != null && _rewardAd.CanShowAd())
            {
                ShowRewardedAd();
                return;
            }

            if (!GameManager.Is_Internet_Available())
            {
                _rewardAdCallBack = null;
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Check Network Connection!"));
                Invoke(nameof(HandleRewardedAdClosed), 1f);
                return;
            }

            if (_isRewardRequestAlreadySend) return;
            _isRewardRequestAlreadySend = true;

            RewardedAd.Load(_rewardVideoID, CreateAdRequest(), (ad, loadError) =>
            {
                if (loadError != null || ad == null)
                {
                    Invoke(nameof(HandleRewardAdFailedToLoad), 0.1f);
                    return;
                }

                _rewardAd = ad;
                Invoke(nameof(HandleRewardedAdLoaded), 0.1f);
                ad.OnAdFullScreenContentClosed += () => { Invoke(nameof(HandleRewardedAdClosed), 0.12f); };
            });
#else
            Give_Reward();
#endif
        }

        private void HandleRewardAdFailedToLoad()
        {
            _isRewardRequestAlreadySend = false;
            if (GameManager.Inst.adLoaderPanel.activeSelf)
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Ad Not Available!"));

            _rewardAdCallBack = null;
            GameManager.Inst.adLoaderPanel.SetActive(false);
        }

        private void HandleRewardedAdLoaded()
        {
            _isRewardRequestAlreadySend = false;
            if (GameManager.Inst.adLoaderPanel.activeSelf) ShowRewardedAd();
            else _rewardAdCallBack = null;
        }

        private void HandleRewardedAdClosed() => GameManager.Inst.adLoaderPanel.SetActive(false);


        private void ShowRewardedAd()
        {
#if UNITY_ANDROID //|| UNITY_IOS
            if (_rewardAd != null && _rewardAd.CanShowAd())
            {
                CanShowAppOpen = false;
                _rewardAd.Show(_ => { Invoke(nameof(Give_Reward), 0.1f); });
                return;
            }

            _rewardAdCallBack = null;
            GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Rewarded ad is not ready yet."));
            Invoke(nameof(HandleRewardedAdClosed), 1f);
#endif
        }

        internal void Give_Reward()
        {
            _rewardAdCallBack?.Invoke();
            _rewardAdCallBack = null;
        }

        #endregion

        #region General Methods
#if UNITY_ANDROID //|| UNITY_IOS
        private AdRequest CreateAdRequest() => new();

        private void OnApplicationQuit()
        {
            GeneralDataManager.IsQuittingGame = true;
            RemoveAdsApply();
            _rewardAd?.Destroy();
        }
#endif
        internal void RemoveAdsApply()
        {
            DestroyBannerAd();
#if UNITY_ANDROID //|| UNITY_IOS
            _interstitialAd?.Destroy();
            appOpenAd?.Destroy();
#endif
        }

        private void OnApplicationPause(bool pause)
        {
            if (!pause && GameManager.activeScreen != GameManager.Screens.Launch && !GameManager.Inst.adLoaderPanel.activeSelf)
            {
                Invoke(nameof(ShowAppOpenAd), 0.05f);
            }
        }

        private static bool IsSplashInterstitialShowTime()
        {
            var count = SplashInterstitialShowCount;
            SplashInterstitialShowCount = 2;
            return count == 2;
        }

        private static int SplashInterstitialShowCount
        {
            get => PlayerPrefs.GetInt(nameof(SplashInterstitialShowCount), 1);
            set => PlayerPrefs.SetInt(nameof(SplashInterstitialShowCount), value);
        }

        #endregion

        #region App Open

        private int _failCountAppOpen;
        internal bool CanShowAppOpen;
        private bool _isAppOpenAdRequested;

        internal void LoadAppOpenAd()
        {
            if (PurchaseAdsRemove)
                return;
#if UNITY_ANDROID //|| UNITY_IOS
            CanShowAppOpen = true;
            if (appOpenAd != null && appOpenAd.CanShowAd()) return;

            if (_isAppOpenAdRequested) return;
            _isAppOpenAdRequested = true;

            AppOpenAd.Load(appOpenId, CreateAdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    _isAppOpenAdRequested = false;
                    return;
                }

                appOpenAd = ad;
                appOpenAd.OnAdFullScreenContentClosed += () => { Invoke(nameof(OnAppOpenAddClose), 0.12f); };
                appOpenAd.OnAdFullScreenContentFailed += _ => { Invoke(nameof(OnAppOpenAdFailToLoad), 0.1f); };
                Invoke(nameof(OnAppOpenAdLoad), 0.1f);
            });
#endif
        }

#if UNITY_ANDROID//|| UNITY_IOS
        private void OnAppOpenAdLoad()
        {
            if (GameManager.Inst.appOpenAdLoader.activeSelf && GameManager.activeScreen != GameManager.Screens.Launch)
                appOpenAd?.Show();
        }

        private void OnAppOpenAddClose()
        {
            _isAppOpenAdRequested = false;
            GameManager.Inst.appOpenAdLoader.SetActive(false);
            _failCountAppOpen = 0;
            appOpenAd?.Destroy();
            appOpenAd = null;
            LoadAppOpenAd();
        }
#endif

        private void OnAppOpenAdFailToLoad()
        {
            _isAppOpenAdRequested = false;
            if (_failCountAppOpen < 2)
            {
                _failCountAppOpen++;
                LoadAppOpenAd();
                return;
            }

            _failCountAppOpen = 0;
        }

        internal void ShowAppOpenAd()
        {
            if (PurchaseAdsRemove) return;

#if UNITY_ANDROID //|| UNITY_IOS
            if (!CanShowAppOpen)
            {
                CanShowAppOpen = true;
                return;
            }

            if (GameManager.activeScreen == GameManager.Screens.Launch) return;

            GameManager.Inst.appOpenAdLoader.SetActive(true);

            if (appOpenAd != null && appOpenAd.CanShowAd())
            {
                appOpenAd.Show();
                return;
            }

            _failCountAppOpen = 0;
            LoadAppOpenAd();
#endif
        }
        #endregion
    }
}
