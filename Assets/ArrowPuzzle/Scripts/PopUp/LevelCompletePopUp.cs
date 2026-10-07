using DG.Tweening;
// using MoreMountains.NiceVibrations;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class LevelCompletePopUp : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI rewardAmountText, nextBtnText;
        [SerializeField] private Text doubleRewardText, nextBtn2Text;
        [SerializeField] private RectTransform arrowRT, coinStartPosRT, coinPrefabRT, doubleRewardTextRT;
        [SerializeField] private float titleFinalPosY = 530f;

        private int rewardAmount = 50, rewardMultiplier = 1;
        private Tween t;
        private Sequence introSequence;
        [SerializeField] RectTransform titleRT, rewardRT, sliderRT, sliderButtonRT, nextButtonRT, rewardedNextButtonRT;
        private CanvasGroup titleCG, rewardCG, sliderCG, sliderButtonCG, nextButtonCG, rewardedNextButtonCG;
        private Vector2 titleFinalPos, rewardFinalPos, sliderFinalPos, sliderButtonFinalPos, nextButtonFinalPos, rewardedNextButtonFinalPos;
        private bool introAnimationComplete, sliderStartRequested;

        private void Start()
        {
            AdsManager.Inst.RequestAndLoadInterstitialAd();
            CacheAnimationTargets();

            if (GameManager.gameType is GameManager.GameType.Difficulty or GameManager.GameType.Shape)
            {
                int level;
                if (GameManager.gameType == GameManager.GameType.Difficulty)
                {
                    level = GeneralDataManager.LevelToShow - 1;
                    // levelText.text = LocalizationControl.GetLocalizationString("Level") + " " + level;
                }
                else
                {
                    level = GeneralDataManager.ShapeLevelToShow - 1;
                    // levelText.text = LocalizationControl.GetLocalizationString("Level") + " " + level;
                }
                nextBtnText.text = nextBtn2Text.text = LocalizationControl.GetLocalizationString("Next");
                if (level == 1 && GameManager.gameType == GameManager.GameType.Difficulty)
                    rewardAmount = 10;
                else if (level <= 60)
                {
                    float mul = 0.9f + (Random.Range(0, 5) * 0.1f);//0.9-1.3
                    rewardAmount = Mathf.CeilToInt(GameManager.Inst.difficultyArrowCount * mul);
                }
                else
                {
                    float mul = 0.8f + (Random.Range(0, 4) * 0.1f);//0.8-1.1
                    rewardAmount = Mathf.CeilToInt(GameManager.Inst.difficultyArrowCount * mul);
                }

                if (rewardAmount > 95)
                    rewardAmount = Random.Range(88, 102);
            }
            else
            {
                // levelText.text = LocalizationControl.GetLocalizationString("Daily Challenge!");
                nextBtnText.text = nextBtn2Text.text = LocalizationControl.GetLocalizationString("Home");
                rewardAmount = GeneralDataManager.DailyCompleteReward;
            }
            rewardAmountText.text = "+" + rewardAmount;
            GeneralDataManager.Coins += rewardAmount;

            doubleRewardText.text = LocalizationControl.GetLocalizationString("Get") + " " + (rewardAmount * 4);
            doubleRewardTextRT.sizeDelta = new Vector2(doubleRewardText.preferredWidth, doubleRewardTextRT.sizeDelta.y);
            SoundManager.Inst.Play("LevelComplete");
            nextBtn2Text.transform.parent.gameObject.SetActive(false);
            doubleRewardText.transform.parent.parent.gameObject.SetActive(GeneralDataManager.Level >= 10);
            PlayIntroAnimation();

            if (SoundManager.IsVibrationOn)
            {
                // MMVibrationManager.Haptic(HapticTypes.Success);
            }
        }

        private void OnDestroy()
        {
            introSequence?.Kill();
            t?.Kill();
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
        }

        private void CacheAnimationTargets()
        {
            // titleRT = transform.Find("SafeArea/Title") as RectTransform;
            // rewardRT = coinStartPosRT;
            // sliderRT = doubleRewardText.transform.parent.parent as RectTransform;
            // sliderButtonRT = doubleRewardText.transform.parent as RectTransform;
            // nextButtonRT = nextBtnText.transform.parent as RectTransform;
            // rewardedNextButtonRT = nextBtn2Text.transform.parent as RectTransform;

            titleCG = GetOrAddCanvasGroup(titleRT);
            rewardCG = GetOrAddCanvasGroup(rewardRT);
            sliderCG = GetOrAddCanvasGroup(sliderRT);
            sliderButtonCG = GetOrAddCanvasGroup(sliderButtonRT);
            nextButtonCG = GetOrAddCanvasGroup(nextButtonRT);
            rewardedNextButtonCG = GetOrAddCanvasGroup(rewardedNextButtonRT);

            titleFinalPos = titleRT.anchoredPosition;
            titleFinalPos.y = titleFinalPosY;
            rewardFinalPos = rewardRT.anchoredPosition;
            sliderFinalPos = sliderRT.anchoredPosition;
            sliderButtonFinalPos = sliderButtonRT.anchoredPosition;
            nextButtonFinalPos = nextButtonRT.anchoredPosition;
            rewardedNextButtonFinalPos = rewardedNextButtonRT.anchoredPosition;
        }

        private CanvasGroup GetOrAddCanvasGroup(RectTransform target)
        {
            CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
            return canvasGroup ? canvasGroup : target.gameObject.AddComponent<CanvasGroup>();
        }

        private void PlayIntroAnimation()
        {
            introSequence?.Kill();
            t?.Kill();
            introAnimationComplete = false;

            SetHidden(titleRT, titleCG, titleFinalPos);
            SetHidden(rewardRT, rewardCG, rewardFinalPos);
            SetHidden(sliderRT, sliderCG, sliderFinalPos);
            SetHidden(sliderButtonRT, sliderButtonCG, sliderButtonFinalPos);
            SetHidden(nextButtonRT, nextButtonCG, nextButtonFinalPos);
            SetHidden(rewardedNextButtonRT, rewardedNextButtonCG, rewardedNextButtonFinalPos);

            introSequence = DOTween.Sequence();

            // Title pops in first.
            introSequence.Append(titleCG.DOFade(1f, 0.2f));
            introSequence.Join(titleRT.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

            // Then the reward amount, followed by the coin-collect flight.
            introSequence.Append(rewardCG.DOFade(1f, 0.2f));
            introSequence.Join(rewardRT.DOScale(1f, 0.4f).SetEase(Ease.OutBack));
            introSequence.AppendCallback(CollectCoins);

            // Then the double-reward slider and its button, if it's active this level.
            if (sliderRT.gameObject.activeSelf)
            {
                introSequence.Append(sliderCG.DOFade(1f, 0.2f));
                introSequence.Join(sliderRT.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

                introSequence.Append(sliderButtonCG.DOFade(1f, 0.2f));
                introSequence.Join(sliderButtonRT.DOScale(1f, 0.4f).SetEase(Ease.OutBack));
            }

            // Finally the next/home button.
            introSequence.Append(nextButtonCG.DOFade(1f, 0.2f));
            introSequence.Join(nextButtonRT.DOScale(1f, 0.4f).SetEase(Ease.OutBack));

            introSequence.OnComplete(OnIntroAnimationComplete);
        }

        private void SetHidden(RectTransform target, CanvasGroup canvasGroup, Vector2 finalPosition)
        {
            target.DOKill();
            canvasGroup.DOKill();
            target.anchoredPosition = finalPosition;
            target.localScale = Vector3.zero;
            target.localRotation = Quaternion.identity;
            canvasGroup.alpha = 0f;
            ShowRaycasts(canvasGroup, false);
        }

        private void ShowRaycasts(CanvasGroup canvasGroup, bool enabled)
        {
            canvasGroup.interactable = enabled;
            canvasGroup.blocksRaycasts = enabled;
        }

        private void OnIntroAnimationComplete()
        {
            introAnimationComplete = true;
            ShowRaycasts(nextButtonCG, true);
            ShowRaycasts(rewardedNextButtonCG, true);
            if (sliderRT.gameObject.activeSelf)
            {
                ShowRaycasts(sliderCG, true);
                ShowRaycasts(sliderButtonCG, true);
                Arrow_Anim_Center_To_Left();
                t.Pause();
            }
            TryPlaySliderAnim();
        }

        private void CollectCoins()
        {
            GameManager.Inst.StartCoroutine(CollectCoinsCoroutine());
        }

        private IEnumerator CollectCoinsCoroutine()
        {
            Debug.Log("CollectCoinsCoroutine");
            Vector3 targetPos = GameManager.Inst.GetCoinTarget().position;
            Vector3 centerPos = coinStartPosRT.position;
            Vector2 defaultSize = coinPrefabRT.sizeDelta;
            const float spawnDuration = 0.25f;
            const float flyDuration = 0.7f;
            float delay = 0.1f;
            for (int i = 0; i < 10; i++)
            {
                RectTransform rt = Instantiate(coinPrefabRT, GameManager.Inst.coinCollectParentRT);

                // Start exactly at center with 0 scale
                rt.position = centerPos;
                rt.sizeDelta = defaultSize;
                rt.localScale = Vector3.zero;

                // Scatter each coin around the center area instead of one exact point
                Vector3 scatterOffset = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f), 0f);
                Vector3 scatterPos = centerPos + scatterOffset;

                Sequence seq = DOTween.Sequence().SetDelay(delay);

                // Spawn: pop in (scale 0 -> 1) while moving out to its scattered position
                seq.Append(rt.DOScale(1f, spawnDuration).SetEase(Ease.OutBack));
                seq.Join(rt.DOMove(scatterPos, spawnDuration).SetEase(Ease.OutQuad));

                // Fly to target with an arc jump instead of a flat straight line
                seq.Append(rt.DOJump(targetPos, 1.5f, 1, flyDuration).SetEase(Ease.InQuad));
                seq.Join(rt.DOSizeDelta(new(73, 73), flyDuration));
                seq.Join(rt.DOScale(0.6f, flyDuration).SetEase(Ease.InQuad));

                seq.OnComplete(() => Destroy(rt.gameObject));

                delay += 0.1f;
            }
            yield return new WaitForSeconds(delay + spawnDuration + flyDuration);
            GameManager.Inst.SetCoinsText(GeneralDataManager.Coins.ToString());
            SoundManager.Inst.Play("CoinCollect");
        }


        private void Arrow_Anim_Left_To_Right()
        {
            t = arrowRT.DOLocalMoveX(262, 0.7f).OnComplete(Arrow_Anim_Right_To_Left).SetEase(Ease.InOutQuad)
                .OnUpdate(Change_Text);
        }

        private void Arrow_Anim_Right_To_Left()
        {
            t = arrowRT.DOLocalMoveX(-262, 0.7f).OnComplete(Arrow_Anim_Left_To_Right).SetEase(Ease.InOutQuad)
                .OnUpdate(Change_Text);
        }

        private void Arrow_Anim_Center_To_Left()
        {
            t = arrowRT.DOLocalMoveX(-262, 0.35f).OnComplete(Arrow_Anim_Left_To_Right).SetEase(Ease.OutSine)
                .OnUpdate(Change_Text);
        }

        private void Change_Text()
        {
            if (arrowRT.anchoredPosition.x is > -57 and < 57)
                rewardMultiplier = 4;
            else if (arrowRT.anchoredPosition.x is > -169 and < 169)
                rewardMultiplier = 3;
            else if (arrowRT.anchoredPosition.x is > -262 and < 262)
                rewardMultiplier = 2;
            doubleRewardText.text = LocalizationControl.GetLocalizationString("Get") + " " + (rewardAmount * rewardMultiplier);
        }

        internal void PlaySliderAnim()
        {
            sliderStartRequested = true;
            TryPlaySliderAnim();
        }

        private void TryPlaySliderAnim()
        {
            if (introAnimationComplete && sliderRT.gameObject.activeSelf && t != null)
                t.Play();
        }

        public void On_DoubleReward_Btn_Click()
        {
            if (!introAnimationComplete || Input.touchCount > 1)
                return;
            t.Pause();
            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
            {
                rewardAmountText.text = "+" + (rewardAmount * rewardMultiplier);
                doubleRewardText.transform.parent.parent.gameObject.SetActive(false);
                GeneralDataManager.Coins += rewardAmount * (rewardMultiplier - 1);
                CollectCoins();
                nextBtn2Text.transform.parent.gameObject.SetActive(true);
                nextBtnText.transform.parent.gameObject.SetActive(false);
                nextBtn2Text.transform.parent.DOScale(1f, 0.4f).SetEase(Ease.OutBack);
                rewardedNextButtonCG.DOFade(1f, 0.2f);
                ShowRaycasts(rewardedNextButtonCG, true);

                sliderRT.transform.parent.gameObject.SetActive(false);
                nextButtonRT.transform.parent.gameObject.SetActive(false);
            });
        }

        public void On_Home_Btn_Click()
        {
            if (!introAnimationComplete || Input.touchCount > 1)
                return;
            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GameManager.Inst.StartCoroutine(GoHome());
            });
        }

        public void On_Next_Btn_Click()
        {
            if (!introAnimationComplete || Input.touchCount > 1)
                return;

            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                if (GameManager.gameType is GameManager.GameType.Difficulty or GameManager.GameType.Shape)
                    GameManager.Inst.StartCoroutine(NextLevel());
                else
                    GameManager.Inst.StartCoroutine(GoHome());
            });
        }

        private IEnumerator GoHome()
        {
            GameManager.Inst.Show_Screen(GameManager.Screens.Home);
            yield return new WaitForEndOfFrame();
            GameManager.Inst.HidePopUp(gameObject);
        }

        private IEnumerator NextLevel()
        {
            GridManager.Inst.GenerateLevel();
            yield return new WaitForEndOfFrame();
            GameManager.Inst.gamePlay.RestartHintInvoke();
            GameManager.Inst.HidePopUp(gameObject);
            GridManager.Inst.MoveGridToCenterAndResetScale();
            if (GeneralDataManager.LevelToShow == 10 && GeneralDataManager.TutorialIndex == 1 && GameManager.gameType == GameManager.GameType.Difficulty)
                GameManager.Inst.Show_Popup(GameManager.Popups.Tutorial);
        }
    }
}