using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ArrowPuzzle.GeneralDataManager;

namespace ArrowPuzzle
{
    public class HomeScreenController : MonoBehaviour
    {
        public TextMeshProUGUI lifeTimerText;
        [SerializeField] private TextMeshProUGUI levelText, playText, shapeLevelText;
        [SerializeField] private Text lifeText;
        [SerializeField] private Sprite lifeFullSp, lifeSp;
        [SerializeField] private GameObject removeAdsBtnOb, restartBtnOb, dailyChallengeBtnOb;
        private DateTime currentTimeForLife;

        private void Awake()
        {
            LocalizationControl.OnLanguageChanged += RefreshLocalizedTexts;
        }

        private void OnDestroy()
        {
            LocalizationControl.OnLanguageChanged -= RefreshLocalizedTexts;
        }

        private void Start()
        {
            RefreshLifeText();
            RefreshRemoveAdsBtn();
        }

        public void RefreshLocalizedTexts()
        
        {
            levelText.text = LocalizationControl.GetLocalizationString("Level") + " " + LevelToShow;
            shapeLevelText.text = LocalizationControl.GetLocalizationString("Level") + " " + ShapeLevelToShow;
            if (IsLevelStarted)
            {
                playText.text = LocalizationControl.GetLocalizationString("Continue");
                restartBtnOb.SetActive(true);
            }
            else
            {
                playText.text = LocalizationControl.GetLocalizationString("Play");
                restartBtnOb.SetActive(false);
            }
        }

        internal void OnEnable()
        {
            RefreshLifeTimerOnOff();
            RefreshLocalizedTexts();

            GameManager.Inst.dailyGrid.gameObject.SetActive(false);

            GameManager.gameType = GameManager.GameType.Difficulty;
            GridManager.Inst.GenerateLevel();
            dailyChallengeBtnOb.SetActive((DateTime.Now.Date - DailyChallengeCompleteDate.Date).Days > 0);
        }

        private void OnApplicationFocus(bool focus)
        {
            RefreshLifeTimerOnOff();
        }

        private void RefreshLifeTimerOnOff()
        {
            CancelInvoke(nameof(LifeTimerTick));
            RectTransform timerRt = lifeTimerText.GetComponent<RectTransform>();
            if (Life == 5)
            {
                lifeTimerText.text = "Full";
                GameManager.Inst.lifeBgRT.sizeDelta = new Vector2(200, GameManager.Inst.lifeBgRT.sizeDelta.y);
                GameManager.Inst.lifeBgRT.GetComponent<Image>().sprite = lifeFullSp;
                timerRt.anchoredPosition = new(30, timerRt.anchoredPosition.y);
            }
            else
            {
                currentTimeForLife = DateTime.Now;
                GameManager.Inst.lifeBgRT.sizeDelta = new Vector2(250, GameManager.Inst.lifeBgRT.sizeDelta.y);
                GameManager.Inst.lifeBgRT.GetComponent<Image>().sprite = lifeSp;
                timerRt.anchoredPosition = new(9, timerRt.anchoredPosition.y);
                InvokeRepeating(nameof(LifeTimerTick), 0f, 1f);
            }
        }

        private void LifeTimerTick()
        {
            currentTimeForLife = currentTimeForLife.AddSeconds(1);
            TimeSpan ts = NewLifeAddTime - currentTimeForLife;
            lifeTimerText.text = $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
            if ((int)ts.TotalSeconds <= 0)
            {
                Life++;
                if (Life == 5)
                    OnLifeFull();
                else
                {
                    NewLifeAddTime = NewLifeAddTime.AddMinutes(30).AddSeconds(1);
                    LifeTimerTick();
                }
            }
        }

        internal void OnLifeFull()
        {
            CancelInvoke(nameof(LifeTimerTick));
            lifeTimerText.text = "Full";
            GameManager.Inst.lifeBgRT.sizeDelta = new Vector2(200, GameManager.Inst.lifeBgRT.sizeDelta.y);
            GameManager.Inst.lifeBgRT.GetComponent<Image>().sprite = lifeFullSp;
            RectTransform timerRt = lifeTimerText.GetComponent<RectTransform>();
            timerRt.anchoredPosition = new(30, timerRt.anchoredPosition.y);
            if (GameManager.activePopUps.Last() == GameManager.Popups.NoLifes)
                GameManager.Inst.HidePopUp(GameManager.activePopUpsObs.Last());
        }

        internal void RefreshLifeText()
        {
            lifeText.text = Life.ToString();
        }

        internal void RefreshRemoveAdsBtn()
        {
            removeAdsBtnOb.SetActive(!PurchaseAdsRemove);
        }

        internal void Play_Callback()
        {
            if (Life == 0)
            {
                On_Life_Btn_Click();
                return;
            }

            GameManager.gameType = GameManager.GameType.Difficulty;
            GameManager.Inst.Show_Screen(GameManager.Screens.GamePlay);

            if (LevelToShow == 1 && TutorialIndex == 0)
            {
                GameManager.Inst.Show_Popup(GameManager.Popups.Tutorial);
                GameManager.Inst.gamePlay.headerCG.DOKill();
                GameManager.Inst.gamePlay.powersCG.DOKill();
                GameManager.Inst.coinCG.DOKill();
                GameManager.Inst.gamePlay.headerCG.alpha = 0;
                GameManager.Inst.gamePlay.powersCG.alpha = 0;
                GameManager.Inst.coinCG.alpha = 0;
            }
            else if (LevelToShow == 10 && TutorialIndex == 1)
            {
                GameManager.Inst.Show_Popup(GameManager.Popups.Tutorial);
            }

            GameManager.Inst.gamePlay.isGridUsed = IsGridUsed;
            GameManager.Inst.gamePlay.isGridOn = IsGridOn;
            GridManager.Inst.MoveGridToCenterAndResetScale();
        }

        internal void ShapePlay_Callback()
        {
            GameManager.gameType = GameManager.GameType.Shape;
            GridManager.Inst.GenerateLevel();
            GameManager.Inst.Show_Screen(GameManager.Screens.GamePlay);
            GridManager.Inst.MoveGridToCenterAndResetScale();
        }

        public void On_Play_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (Life == 0)
            {
                Play_Callback();
                return;
            }

            AdsManager.Inst.ShowInterstitialAd(Play_Callback);
        }

        public void On_Restart_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (Life == 0)
            {
                On_Life_Btn_Click();
                return;
            }

            GameManager.Inst.Show_Popup(GameManager.Popups.RestartGame);
        }

        public void On_Life_Btn_Click()
        {
            if (Input.touchCount > 1 || Life == 5)
                return;

            SoundManager.Inst.Play("Click");
            GameManager.Inst.Show_Popup(GameManager.Popups.NoLifes);
        }

        public void On_FreeCoins_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.CoinPack);
        }

        public void On_Settings_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.Setting);
        }

        public void On_Remove_Ads_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.RemoveAdsPopUp);
        }

        public void On_DailyChallenge_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GameManager.Inst.Show_Popup(GameManager.Popups.DailyChallenge);
            });
        }

        public void On_ShapePuzzle_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (Life == 0)
            {
                On_Life_Btn_Click();
                return;
            }

            if (IsShapeLevelStarted)
            {
                GameManager.Inst.Show_Popup(GameManager.Popups.ShapeContinue);
            }
            else
            {
                AdsManager.Inst.ShowInterstitialAd(ShapePlay_Callback);
            }
        }
    }
}