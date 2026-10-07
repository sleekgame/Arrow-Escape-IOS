using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
// using GooglePlayGames;
// using GooglePlayGames.BasicApi;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class GameManager : MonoBehaviour
    {
        Camera maincamera;
        [Header("General")]
        public GameObject adLoaderPanel;
        public GameObject appOpenAdLoader;
        [SerializeField] private GameObject noClickPanel, noClickPanelForPopUpAnim;

        [Header("Screen Referance")]
        public HomeScreenController homeScreen;
        public GamePlayController gamePlay;
        public GameObject launchScreen;
        public GameObject winParticleRoot;

        [Header("PopUp Refrence")]
        [SerializeField] private Transform popUpParent;
        [SerializeField]
        private GameObject settingPopUp, exitPopUp, toastPrefab, rateusPopUp, levelCompletePopUp, outOfMovesPopUp,
                           menuPopUp, removeAdsPopUp, restartGamePopUp, noLifesPopUp, leaveConfirmPopUp, dailyChallengePopUp,
                           coinPackPopUp, freeCoinsPopUp, tutorialPopUp, saveWarningPopUp, shapeContinuePopUp;

        [Header("Others")]
        public Camera mainCamera;
        public RectTransform canvasRT, lifeBgRT, coinCollectParentRT;
        public CanvasGroup coinCG;
        public GridManager normalGrid, dailyGrid;
        [SerializeField] private RectTransform coinsRT, coinTextRT;
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private Sprite coinBgWithPlus, coinBgWithoutPlusSp;

        [Header("CommonForGrid")]
        public ArrowController arrowPrefab;
        public RectTransform arrowClickablePrefab, gridBoundsRT, gridLinePrefab, hammerPrefabRT, particleParentRT, magicWandPrefabRT;
        public Transform magicWandTrailPrefabTR, hammerParticlePrefabTR;

        private GameObject toast;
        private Image coinBg;
        private Color32 defaultCoinTextColor = new(58, 58, 58, 255);
        internal static GameManager Inst;
        internal static List<GameObject> activePopUpsObs = new();
        internal static List<Popups> activePopUps = new();
        internal static GameType gameType
        {
            get => gameTypeReadOnly;
            set
            {
                gameTypeReadOnly = value;
                GridManager.Inst = (value is GameType.Difficulty or GameType.Shape) ? GameManager.Inst.normalGrid : GameManager.Inst.dailyGrid;
                if (value is GameType.Difficulty or GameType.Shape)
                    GameManager.Inst.normalGrid.myGameType = value;
            }
        }
        private static GameType gameTypeReadOnly = GameType.None;

        private List<Popups> popUpsToShowCoinsAbove = new() { Popups.LevelComplete, Popups.OutOfMoves, Popups.NoLifes, Popups.DailyChallenge,
                         Popups.CoinPack,Popups.FreeCoins };
        private List<Popups> popUpsToShowCoinsWithoutPlus = new() { Popups.NoLifes, Popups.CoinPack, Popups.FreeCoins };
        private int rateUsShowCount = 0;
        internal const int FreeCoins = 100;
        internal int difficultyArrowCount;
        public enum GameType
        {
            None,
            Difficulty,
            Daily,
            Shape
        }

        private void Awake()
        {
            Inst = this;
            maincamera = Camera.main;
            
        }

        private IEnumerator Start()
        {
            maincamera.backgroundColor = GeneralDataManager.IsDayTheme.Value ?
          Color.white :
          new Color32(8, 14, 42, 255);

            coinBg = coinsRT.GetComponent<Image>();
            activePopUps.Add(Popups.Null);
            activePopUpsObs.Add(null);
            Show_Screen(Screens.Launch);
            yield return LocalizationControl.ApplySavedLanguageCoroutine();
            yield return new WaitForSeconds(1f);
            SetCoinsText(GeneralDataManager.Coins.ToString());
            GeneralDataManager.Inst.RefreshDailyLevel(false);
            gamePlay.gameObject.SetActive(true);
            gameType = GameType.Daily;
            GridManager.Inst.GenerateLevel();
            yield return new WaitForEndOfFrame();

            gameType = GameType.Difficulty;
            GridManager.Inst.GenerateLevel();
            yield return new WaitForEndOfFrame();

            homeScreen.gameObject.SetActive(true);
            yield return new WaitForEndOfFrame();
            gamePlay.gameObject.SetActive(false);
            GridManager.Inst.gameObject.SetActive(false);
            // coinText.color = defaultCoinTextColor;
        }

        public enum Screens
        {
            Launch,
            Home,
            GamePlay
        }

        public static Screens activeScreen = Screens.Launch;
        public static GameObject activeScreenObj;

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (activeScreen == Screens.Launch || noClickPanel.activeSelf || adLoaderPanel.activeSelf
                || appOpenAdLoader.activeSelf || noClickPanelForPopUpAnim.activeSelf) return;

            if (popUpParent.childCount > 0)
            {
                switch (activePopUps[activePopUps.Count - 1])
                {
                    case Popups.OutOfMoves:
                    case Popups.LevelComplete:
                    case Popups.Tutorial:
                        return;
                }
                BackPressOnPopUp();
                return;
            }

            if (activeScreen == Screens.GamePlay)
            {
                gamePlay.On_Pause_Btn_Click();
                return;
            }

            if (activeScreen == Screens.Home)
            {
                Show_Popup(Popups.Exit);
            }
        }

        public void Show_Screen(Screens screen)
        {
            if (screen == activeScreen && activeScreen != Screens.Launch) return;
            if (activeScreenObj)
                activeScreenObj.SetActive(false);

            activeScreen = screen;
            switch (screen)
            {
                case Screens.Launch:
                    activeScreenObj = launchScreen;
                    activeScreenObj.SetActive(true);
                    return;
                case Screens.Home:
                    activeScreenObj = homeScreen.gameObject;
                    SetCoinBgTheme();
                    // SoundManager.Inst.Stop("BackgroundMusic");
                    activeScreenObj.SetActive(true);
                    return;
                case Screens.GamePlay:
                    activeScreenObj = gamePlay.gameObject;
                    activeScreenObj.SetActive(true);
                    if (!AdsManager.IsBannerAdAvailable)
                        AdsManager.Inst.RequestBannerAd();
                    return;
            }
        }

        public enum Popups
        {
            Null,
            Setting,
            Exit,
            RateUs,
            LevelComplete,
            OutOfMoves,
            Menu,
            RemoveAdsPopUp,
            RestartGame,
            NoLifes,
            LeaveConfirm,
            DailyChallenge,
            CoinPack,
            FreeCoins,
            Tutorial,
            SaveWarning,
            ShapeContinue
        }

        public void Show_Popup(Popups popup, bool destroyOld = true)
        {
            if (activePopUps[activePopUps.Count - 1] == popup) return;

            if (destroyOld == false)
            {
                activePopUps.Add(Popups.Null);
                activePopUpsObs.Add(null);
            }

            if (activePopUpsObs[activePopUpsObs.Count - 1]) HidePopUp(activePopUpsObs[activePopUpsObs.Count - 1]);
            activePopUps[activePopUps.Count - 1] = popup;

            activePopUpsObs[activePopUpsObs.Count - 1] = popup switch
            {
                Popups.Setting => Instantiate(settingPopUp, popUpParent),
                Popups.Exit => Instantiate(exitPopUp, popUpParent),
                Popups.RateUs => Instantiate(rateusPopUp, popUpParent),
                Popups.LevelComplete => Instantiate(levelCompletePopUp, popUpParent),
                Popups.OutOfMoves => Instantiate(outOfMovesPopUp, popUpParent),
                Popups.Menu => Instantiate(menuPopUp, popUpParent),
                Popups.RemoveAdsPopUp => Instantiate(removeAdsPopUp, popUpParent),
                Popups.RestartGame => Instantiate(restartGamePopUp, popUpParent),
                Popups.NoLifes => Instantiate(noLifesPopUp, popUpParent),
                Popups.LeaveConfirm => Instantiate(leaveConfirmPopUp, popUpParent),
                Popups.DailyChallenge => Instantiate(dailyChallengePopUp, popUpParent),
                Popups.CoinPack => Instantiate(coinPackPopUp, popUpParent),
                Popups.FreeCoins => Instantiate(freeCoinsPopUp, popUpParent),
                Popups.Tutorial => Instantiate(tutorialPopUp, popUpParent),
                Popups.SaveWarning => Instantiate(saveWarningPopUp, popUpParent),
                Popups.ShapeContinue => Instantiate(shapeContinuePopUp, popUpParent),
                _ => null,
            };
            SetCoinParentAbovePopUp(popUpsToShowCoinsAbove.Contains(popup));
            SetCoinBgTheme();
        }

        public void HidePopUp(GameObject popup)
        {
            Destroy(popup);
            if (activePopUps.Count > 1)
            {
                activePopUps.RemoveAt(activePopUps.Count - 1);
                activePopUpsObs.RemoveAt(activePopUpsObs.Count - 1);
            }
            else
            {
                activePopUps[0] = Popups.Null;
                activePopUpsObs[0] = null;
            }
            Popups lastPopUp = activePopUps.Last();
            SetCoinParentAbovePopUp(popUpsToShowCoinsAbove.Contains(lastPopUp));
            SetCoinBgTheme();
        }

        internal void BackPressOnPopUp()
        {
            switch (activePopUps[activePopUps.Count - 1])
            {
                case Popups.DailyChallenge:
                    FindAnyObjectByType<DailyChallengePopUp>()?.On_Back_Btn_Click();
                    return;
                case Popups.CoinPack:
                    FindAnyObjectByType<CoinPackPopUp>()?.On_Close_Btn_Click();
                    return;
                case Popups.RemoveAdsPopUp:
                    FindAnyObjectByType<RemoveAdsPopUp>()?.On_Close_Btn_Click();
                    return;
            }
            HidePopUp(activePopUpsObs[activePopUpsObs.Count - 1]);
        }

        internal void SetCoinBgTheme()
        {
            bool hasActivePopUp = activePopUps.Any();
            Popups lastPopUp = hasActivePopUp ? activePopUps.Last() : default;

            if (activeScreen == Screens.Home || popUpsToShowCoinsAbove.Contains(lastPopUp))
            {
                if (popUpsToShowCoinsWithoutPlus.Contains(lastPopUp))
                    coinBg.sprite = coinBgWithoutPlusSp;
                else
                    coinBg.sprite = coinBgWithPlus;
                SetCoinsText(coinText.text);
                return;
            }
            if (coinBg)
                coinBg.sprite = coinBgWithPlus;
            SetCoinsText(coinText.text);
        }

        internal static bool Is_Internet_Available()
        {
            return Application.internetReachability != NetworkReachability.NotReachable;
        }

        internal float GetDifferenceFromTop() => 1920 - 1920 * coinsRT.parent.GetComponent<RectTransform>().anchorMax.y;

        internal float GetDifferenceFromBottom() => 1920 * coinsRT.parent.GetComponent<RectTransform>().anchorMin.y;

        internal Transform GetCoinTarget() => coinsRT.GetChild(2);

        internal void SetCoinsText(string text)
        {
            coinText.text = text;
            if (coinBg)
                if (coinBg.sprite == coinBgWithoutPlusSp)
                {
                    coinTextRT.offsetMin = new Vector2(75, coinTextRT.offsetMin.y);
                    coinTextRT.offsetMax = new Vector2(-20, coinTextRT.offsetMax.y);
                    coinsRT.sizeDelta = new Vector2(Mathf.Min(coinText.preferredWidth + 96, 200), coinsRT.rect.height);
                }
                else
                {
                    coinTextRT.offsetMin = new Vector2(75, coinTextRT.offsetMin.y);
                    coinTextRT.offsetMax = new Vector2(-63, coinTextRT.offsetMax.y);
                    coinsRT.sizeDelta = new Vector2(Mathf.Min(coinText.preferredWidth + 138, 240), coinsRT.rect.height);
                    lifeBgRT.anchoredPosition = new Vector2(-(coinsRT.sizeDelta.x + 100), lifeBgRT.anchoredPosition.y);
                }
        }

        internal bool IsMouseOverAnyUi()
        {
            PointerEventData pointerEventData = new(EventSystem.current);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> results = new();
            EventSystem.current.RaycastAll(pointerEventData, results);
            return results.FindAll(result => !result.gameObject.CompareTag("Clickable")).Count > 0;
        }

        internal void SetCoinParentAbovePopUp(bool above)
        {
            coinsRT.parent.GetComponent<Canvas>().overrideSorting = above;
            // if (above)
            //    coinText.color = Color.white;
            //else
            //    coinText.color = defaultCoinTextColor;
        }

        internal void Show_Toast(string message)
        {
            if (toast) Destroy(toast);
            toast = Instantiate(toastPrefab, popUpParent.parent);
            toast.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = LocalizationControl.GetLocalizationString(message);
        }

        internal void Show_AdLoader_Panel(bool isShow)
        {
            adLoaderPanel.SetActive(isShow);
        }

        internal void No_Click_Panel_On_Off(bool isOn = false)
        {
            noClickPanel.SetActive(isOn);
        }

        internal void No_Click_Panel_ForPopUpAnim_On_Off(bool isOn = false)
        {
            noClickPanelForPopUpAnim.SetActive(isOn);
        }

        public void OnThemeToggleChange()
        {
            GeneralDataManager.IsDayTheme.Value = !GeneralDataManager.IsDayTheme.Value;

            maincamera.backgroundColor = GeneralDataManager.IsDayTheme.Value ?
                Color.white :
                new Color32(8, 14, 42, 255);

            // GameManager.Instance.ReportEvent(
            //     "CLICK_THEME_TOGGLE",
            //     new Dictionary<string, string>() { { "IsDayTheme", $"{value}" } }
            //     );
        }


        internal void On_Rate_Btn_Click()
        {
            AdsManager.Inst.CanShowAppOpen = false;
#if UNITY_IPHONE
        Application.OpenURL(GeneralDataManager.iPhoneShareLink);
#else
            Application.OpenURL(GeneralDataManager.androidShareLink);
#endif
            if (Is_Internet_Available()) GeneralDataManager.UserAlreadyGiveRating = true;
        }

        public void On_Coins_Btn_Click()
        {
            if (Input.touchCount > 1 || gamePlay.hammerConfirmOb.activeSelf || popUpsToShowCoinsWithoutPlus.Contains(activePopUps.Last()))
                return;
            SoundManager.Inst.Play("Click");
            Show_Popup(Popups.FreeCoins, false);
        }

        internal bool Show_Rate_Popup()
        {
            if (rateUsShowCount == -1) return false;
            rateUsShowCount++;
            if (rateUsShowCount < 4 || !Is_Internet_Available()) return true;
            if (GeneralDataManager.UserAlreadyGiveRating || (Mathf.Abs((DateTime.Now.Date - GeneralDataManager.RateUsShowedDate.Date).Days) < 3))
            {
                rateUsShowCount = -1;
                return false;
            }
            GeneralDataManager.RateUsShowedDate = DateTime.Now;
            StartCoroutine(ShowRateUs());
            IEnumerator ShowRateUs()
            {
                yield return new WaitUntil(() => popUpParent.childCount == 0);
                Show_Popup(Popups.RateUs);
            }
            rateUsShowCount = -1;
            return true;
        }

        public CanvasGroup languagePanel;
        public LanguageScreen languageScreen;


        public void LanguagePanelOpenClose()
        {
            languageScreen.StopScrollMovement();
            languagePanel.gameObject.SetActive(false);
        }

    }
}
