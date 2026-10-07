using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class OutOfMovesPopUp : MonoBehaviour
    {
        private Dictionary<int, int> backupSaveData;
        [SerializeField] private Text continuePriceText;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private RectTransform titleRT, levelTextRT, overIconRT, messageRT, coinsBtnRT, watchBtnRT;
        private int continuePrice = 250;
        private Sequence introSequence;
        private CanvasGroup titleCG, levelTextCG, overIconCG, messageCG, coinsBtnCG, watchBtnCG;

        private void Start()
        {
            AdsManager.Inst.RequestAndLoadInterstitialAd();
            GeneralDataManager.IsOutOfMovesClosed = false;
            CacheAnimationTargets();
            continuePriceText.text = continuePrice.ToString();
            if (GameManager.gameType == GameManager.GameType.Difficulty)
            {
                backupSaveData = new(GeneralDataManager.CurrentLevelData);
                GeneralDataManager.CurrentLevelData.Clear();
                levelText.text = LocalizationControl.GetLocalizationString("Level") + " " + GeneralDataManager.LevelToShow;
            }
            else if (GameManager.gameType == GameManager.GameType.Shape)
            {
                backupSaveData = new(GeneralDataManager.CurrentShapeLevelData);
                GeneralDataManager.CurrentShapeLevelData.Clear();
                levelText.text = LocalizationControl.GetLocalizationString("Level") + " " + GeneralDataManager.ShapeLevelToShow;
            }
            else
            {
                levelText.text = LocalizationControl.GetLocalizationString("Daily Challenge!");
            }
            SoundManager.Inst.Play("GameOver");
            PlayIntroAnimation();
        }

        private void OnDestroy()
        {
            introSequence?.Kill();
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
        }

        private void CacheAnimationTargets()
        {
            titleRT ??= FindTarget("Title");
            levelTextRT ??= levelText != null ? levelText.rectTransform : FindTarget("LevelText");
            overIconRT ??= FindTarget("OverIcon", "Icon");
            messageRT ??= FindTarget("MessageTxt", "MessageText");
            coinsBtnRT ??= FindTarget("CoinsBtn", "CoinsButton");
            watchBtnRT ??= FindTarget("WatchBtn", "WatchButton");

            titleCG = GetCanvasGroup(titleRT);
            levelTextCG = GetCanvasGroup(levelTextRT);
            overIconCG = GetCanvasGroup(overIconRT);
            messageCG = GetCanvasGroup(messageRT);
            coinsBtnCG = GetCanvasGroup(coinsBtnRT);
            watchBtnCG = GetCanvasGroup(watchBtnRT);
        }

        private RectTransform FindTarget(params string[] names)
        {
            foreach (string name in names)
            {
                foreach (Transform child in GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == name)
                        return child as RectTransform;
                }
            }

            return null;
        }

        private CanvasGroup GetCanvasGroup(RectTransform target)
        {
            return target == null ? null : target.GetComponent<CanvasGroup>() ?? target.gameObject.AddComponent<CanvasGroup>();
        }

        private void PlayIntroAnimation()
        {
            introSequence?.Kill();
            introSequence = DOTween.Sequence();

            AppendPop(titleRT, titleCG, 0.7f, 0.18f, 0.34f);
            AppendSlide(levelTextRT, levelTextCG, 22f, 0.18f, 0.28f);
            AppendPop(overIconRT, overIconCG, 0.55f, 0.16f, 0.38f);
            AppendMessage(messageRT, messageCG);
            AppendButton(coinsBtnRT, coinsBtnCG, 0.08f);
            AppendButton(watchBtnRT, watchBtnCG, 0.08f);
            introSequence.OnComplete(() => EnableInteraction(coinsBtnCG, watchBtnCG));
        }

        private void AppendPop(RectTransform target, CanvasGroup canvasGroup, float startScale, float fadeDuration, float duration)
        {
            if (target == null || canvasGroup == null)
                return;

            SetHidden(target, canvasGroup, startScale);
            introSequence.Append(canvasGroup.DOFade(1f, fadeDuration));
            introSequence.Join(target.DOScale(1.12f, duration).SetEase(Ease.OutBack));
            introSequence.Append(target.DOScale(1f, 0.1f).SetEase(Ease.OutSine));
        }

        private void AppendSlide(RectTransform target, CanvasGroup canvasGroup, float offset, float fadeDuration, float duration)
        {
            if (target == null || canvasGroup == null)
                return;

            Vector2 finalPosition = target.anchoredPosition;
            SetHidden(target, canvasGroup, 1f, finalPosition + Vector2.down * offset);
            introSequence.Append(canvasGroup.DOFade(1f, fadeDuration));
            introSequence.Join(target.DOAnchorPos(finalPosition, duration).SetEase(Ease.OutCubic));
        }

        private void AppendMessage(RectTransform target, CanvasGroup canvasGroup)
        {
            if (target == null || canvasGroup == null)
                return;

            SetHidden(target, canvasGroup, 0.92f);
            introSequence.Append(canvasGroup.DOFade(1f, 0.2f));
            introSequence.Join(target.DOScale(1f, 0.28f).SetEase(Ease.OutBack));
        }

        private void AppendButton(RectTransform target, CanvasGroup canvasGroup, float delay)
        {
            if (target == null || canvasGroup == null)
                return;

            SetHidden(target, canvasGroup, 0.8f);
            introSequence.AppendInterval(delay);
            introSequence.Append(canvasGroup.DOFade(1f, 0.16f));
            introSequence.Join(target.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
        }

        private void SetHidden(RectTransform target, CanvasGroup canvasGroup, float scale, Vector2? position = null)
        {
            target.DOKill();
            canvasGroup.DOKill();
            target.localScale = Vector3.one * scale;
            if (position.HasValue)
                target.anchoredPosition = position.Value;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        private void EnableInteraction(params CanvasGroup[] canvasGroups)
        {
            foreach (CanvasGroup canvasGroup in canvasGroups)
            {
                if (canvasGroup == null)
                    continue;

                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
        }

        private void AddMovesCallBack()
        {
            GeneralDataManager.IsOutOfMovesClosed = true;
            GeneralDataManager.Moves += 25;
            if (GameManager.gameType == GameManager.GameType.Difficulty)
                GeneralDataManager.CurrentLevelData = new(backupSaveData);
            else if (GameManager.gameType == GameManager.GameType.Shape)
                GeneralDataManager.CurrentShapeLevelData = new(backupSaveData);

            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Watch_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
            {
                AddMovesCallBack();
            });
        }

        public void On_Coins_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            if (GeneralDataManager.Coins < continuePrice)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Not enough coins!"));
                return;
            }

            GeneralDataManager.Coins -= continuePrice;
            GameManager.Inst.SetCoinsText(GeneralDataManager.Coins.ToString());
            AddMovesCallBack();
        }

        public void On_Home_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.LeaveConfirm, false);
        }
    }
}