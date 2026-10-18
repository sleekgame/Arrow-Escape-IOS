using DG.Tweening;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ArrowPuzzle.GeneralDataManager;

namespace ArrowPuzzle
{
    public class GamePlayController : MonoBehaviour
    {
        public GameObject hammerConfirmOb, forNoClick;
        public CanvasGroup headerCG, powersCG;
        [SerializeField] private TextMeshProUGUI movesText, hintPriceText, gridPriceText, hammerPriceText, magicWandPriceText;
        [SerializeField] private GameObject hintLock, gridLock, hammerLock, magicWandLock;
        [SerializeField] private GameObject hintAdOb, gridAdOb, hammerAdOb, magicWandAdOb;

        [Space]
        [SerializeField] private GameObject hintGoldIc;
        [SerializeField] private GameObject gridGoldIc, hammerGoldIc, magicWandGoldIc;

        [Space]
        [SerializeField] private RectTransform gridIconRT, collideParticleRT;
        [SerializeField] private Image gridEyeImg;
        [SerializeField] private Sprite eyeOn, eyeOff;
        [SerializeField] private Animation hintIconAnim, gridIconAnim;
        internal bool isGridUsed, isGridOn;
        private const int hintPrice = 120, gridPrice = 50, magicWandPrice = 150;
        internal const int hammerPrice = 120;
        private const int hintUnlockLevel = 5, gridUnlockLevel = 15, hammerUnlockLevel = 10, magicWandUnlockLevel = 20;

        private void Start()
        {
            RefreshCoinOrAdForPower();
            RectTransform powersRT = powersCG.GetComponent<RectTransform>();
            if (powersRT.rect.width > 1000)
            {
                float diff = powersRT.rect.width - 1000;
                powersRT.offsetMin += new Vector2(diff / 2, 0);
                powersRT.offsetMax -= new Vector2(diff / 2, 0);
            }
            else if (powersRT.rect.width < 765)
            {
                float diff = 765 - powersRT.rect.width;
                powersRT.offsetMin -= new Vector2(diff / 2, 0);
                powersRT.offsetMax += new Vector2(diff / 2, 0);
            }
        }

        private void OnEnable()
        {
            if (GridManager.Inst == null)
                return;

            forNoClick.SetActive(true);
            if (GridManager.Inst.gridNoClick != null)
                GridManager.Inst.gridNoClick.gameObject.SetActive(false);

            GameManager.Inst.particleParentRT.SetParent(GridManager.Inst.transform.parent);
            GameManager.Inst.particleParentRT.SetAsFirstSibling();
            GameManager.Inst.particleParentRT.SetSiblingIndex(GridManager.Inst.transform.GetSiblingIndex() - 1);

            if (GameManager.gameType is GameManager.GameType.Difficulty or GameManager.GameType.Shape)
                GameManager.Inst.normalGrid.gameObject.SetActive(true);
            else if (GameManager.gameType == GameManager.GameType.Daily)
            {
                if (GridManager.Inst.TryGetComponent(out Canvas canvas))
                    canvas.overrideSorting = false;
                GameManager.Inst.normalGrid.gameObject.SetActive(false);
            }
            RefreshMoves();
            RefreshCoinOrAdForPower();
            GameManager.Inst.SetCoinBgTheme();
            RestartHintInvoke();
            StopHintAnim();
            GameManager.Inst.Show_Rate_Popup();
            // if (GameManager.activeScreen == GameManager.Screens.GamePlay)
            //     SoundManager.Inst.Play("BackgroundMusic", true);
        }

        private void OnDisable()
        {
            forNoClick.SetActive(false);
            if (GridManager.Inst.gridNoClick != null)
                GridManager.Inst.gridNoClick.gameObject.SetActive(true);
            GridManager.Inst.TurnOffGridLines();
            CancelInvoke(nameof(HintIconAnim));
            StopHintAnim();
            collideParticleRT.gameObject.SetActive(false);
        }

        private void HintIconAnim()
        {
            if (LevelToShow >= hintUnlockLevel)
                hintIconAnim.Play();
        }

        private IEnumerator MagicWandCallBack()
        {
            List<ArrowController> arrows = new();

            for (int i = 0; i < 3; i++)
            {
                ArrowController arrow = GridManager.Inst.GetArrowForPower(false);
                if (arrow == null)
                    break;
                arrow.isAnim = true;
                arrows.Add(arrow);
            }

            if (arrows.Count < 3)
            {
                foreach (ArrowController arrow in arrows)
                {
                    arrow.isAnim = true;
                    foreach (int index in arrow.arrowData.Indices)
                        GridManager.Inst.occupiedDict[index] = false;
                }
                for (int i = 0; i < 3; i++)
                {
                    ArrowController arrow = GridManager.Inst.GetArrowForPower(false);
                    if (arrow == null)
                        break;
                    arrow.isAnim = true;
                    foreach (int index in arrow.arrowData.Indices)
                        GridManager.Inst.occupiedDict[index] = false;
                    arrows.Add(arrow);
                    if (arrows.Count == 3)
                        break;
                }
            }

            if (arrows.Count > 0)
            {
                for (int i = 0; i < arrows.Count; i++)
                {
                    ArrowController arrow = arrows[i];
                    arrow.isAnim = false;
                    if (i == arrows.Count - 1)
                    {
                        foreach (int index in arrow.arrowData.Indices)
                            GridManager.Inst.occupiedDict[index] = true;
                    }
                }

                GameManager.Inst.No_Click_Panel_On_Off(true);
                RectTransform magicWandRT = Instantiate(GameManager.Inst.magicWandPrefabRT, transform);

                magicWandRT.position = GameManager.Inst.gridBoundsRT.position;
                Vector2 endAnchoredPos = magicWandRT.anchoredPosition + new Vector2(43, -46);
                magicWandRT.anchoredPosition = new Vector2(GameManager.Inst.canvasRT.rect.width / 2 + 120, 463);
                magicWandRT.DOAnchorPos(endAnchoredPos, 0.6f);
                Destroy(magicWandRT.gameObject, 2f);
                SoundManager.Inst.Play("MagicWandMove");
                GridManager.Inst.gridRT.DOKill();
                GridManager.Inst.gridRT.DOScale(1f, 0.5f);
                GridManager.Inst.gridRT.DOMove(GameManager.Inst.gridBoundsRT.position, 0.5f);
                yield return new WaitForSeconds(1.33f);
                int completedCount = 0;
                SoundManager.Inst.Play("MagicWandUsed");
                foreach (ArrowController arrow in arrows)
                {
                    Transform trailTR = Instantiate(GameManager.Inst.magicWandTrailPrefabTR, magicWandRT.GetChild(1).position, Quaternion.identity, transform);
                    trailTR.DOJump(arrow.transform.position, 1, 1, 1f).OnComplete(() =>
                    {
                        Destroy(trailTR.gameObject);
                        GridManager.Inst.OnArrowClick(arrow, false, true);
                        completedCount++;
                        if (completedCount == arrows.Count)
                        {
                            bool isLevelComplete = !GridManager.Inst.occupiedDict.Values.Any((value) => value);
                            GridManager.DeductMove(!isLevelComplete, 0.5f);
                            if (!isLevelComplete && Moves > 0)
                                GameManager.Inst.No_Click_Panel_On_Off(false);
                            SoundManager.Inst.Play("ArrowSlide");
                        }
                    });
                }
            }
        }

        internal void StopHintAnim()
        {
            hintIconAnim.Stop();
            hintIconAnim.transform.localScale = Vector3.one;
            hintIconAnim.transform.localEulerAngles = Vector3.zero;
        }

        internal void PlayGridIconAnim()
        {
            if (!GameManager.Inst.gamePlay.isGridUsed && LevelToShow >= gridUnlockLevel)
                gridIconAnim.Play();
        }

        internal void RestartHintInvoke()
        {
            CancelInvoke(nameof(HintIconAnim));
            Invoke(nameof(HintIconAnim), 60);
            if (hintIconAnim.isPlaying)
                StopHintAnim();
        }


        internal void RefreshMoves()
        {
            movesText.text = Moves.ToString();
        }

        internal void RefreshCoinOrAdForPower()
        {
            int coins = Coins;
            int level = LevelToShow; // TODO: point this at whatever GeneralDataManager exposes for the player's current level

            bool hintLocked = level < hintUnlockLevel;
            hintLock.SetActive(hintLocked);
            hintGoldIc.SetActive(!hintLocked);
            if (hintLocked)
            {
                hintPriceText.text = $"{LocalizationControl.GetLocalizationString("Unlock at level")} {hintUnlockLevel}";
                hintPriceText.transform.parent.gameObject.SetActive(true);
                hintAdOb.SetActive(false);
            }
            else
            {
                hintPriceText.text = hintPrice.ToString();
                // hintPriceText.transform.parent.gameObject.SetActive(coins >= hintPrice);
                // hintAdOb.SetActive(coins < hintPrice);
            }

            bool hammerLocked = level < hammerUnlockLevel;
            hammerLock.SetActive(hammerLocked);
            hammerGoldIc.SetActive(!hammerLocked);
            if (hammerLocked)
            {
                hammerPriceText.text = $"{LocalizationControl.GetLocalizationString("Unlock at level")} {hammerUnlockLevel}";
                hammerPriceText.transform.parent.gameObject.SetActive(true);
                hammerAdOb.SetActive(false);
            }
            else
            {
                hammerPriceText.text = hammerPrice.ToString();
                // hammerPriceText.transform.parent.gameObject.SetActive(coins >= hammerPrice);
                // hammerAdOb.SetActive(coins < hammerPrice);
            }

            bool magicWandLocked = level < magicWandUnlockLevel;
            magicWandLock.SetActive(magicWandLocked);
            magicWandGoldIc.SetActive(!magicWandLocked);
            if (magicWandLocked)
            {
                magicWandPriceText.text = $"{LocalizationControl.GetLocalizationString("Unlock at level")} {magicWandUnlockLevel}";
                magicWandPriceText.transform.parent.gameObject.SetActive(true);
                magicWandAdOb.SetActive(false);
            }
            else
            {
                magicWandPriceText.text = magicWandPrice.ToString();
                // magicWandPriceText.transform.parent.gameObject.SetActive(coins >= magicWandPrice);
                // magicWandAdOb.SetActive(coins < magicWandPrice);
            }

            bool gridLocked = level < gridUnlockLevel;
            gridLock.SetActive(gridLocked);
            gridGoldIc.SetActive(!gridLocked);
            if (gridLocked)
            {
                gridPriceText.text = $"{LocalizationControl.GetLocalizationString("Unlock at level")} {gridUnlockLevel}";
                gridPriceText.transform.parent.gameObject.SetActive(true);
                gridAdOb.SetActive(false);
                gridIconRT.anchoredPosition = new Vector2(0, 8);
                gridEyeImg.transform.parent.gameObject.SetActive(false);
            }
            else if (isGridUsed)
            {
                // gridPriceText.transform.parent.gameObject.SetActive(false);
                gridAdOb.SetActive(false);
                gridIconRT.anchoredPosition = Vector2.zero;
                gridEyeImg.transform.parent.gameObject.SetActive(true);
            }
            else
            {
                gridPriceText.text = gridPrice.ToString();
                // gridPriceText.transform.parent.gameObject.SetActive(coins >= gridPrice);
                // gridAdOb.SetActive(coins < gridPrice);

                gridIconRT.anchoredPosition = new Vector2(0, 8);
                gridEyeImg.transform.parent.gameObject.SetActive(false);
            }
        }

        internal void SetEyeToggle(bool visible) => gridEyeImg.sprite = visible ? eyeOn : eyeOff;

        internal static void OnGameRestart()
        {
            Life--;// Assign NewLifeAddTime at every life minus if life is 4.
            if (Life == 4)
                NewLifeAddTime = DateTime.Now.AddMinutes(30);
            if (GameManager.gameType == GameManager.GameType.Difficulty)
            {
                IsGridUsed = false;
                IsLevelStarted = false;
                IsGridOn = false;
            }
            else if (GameManager.gameType == GameManager.GameType.Shape)
            {
                IsShapeGridUsed = false;
                IsShapeLevelStarted = false;
                IsShapeGridOn = false;
            }
        }

        internal void HammerConfirmSetActive(bool active)
        {
            hammerConfirmOb.SetActive(active);
            headerCG.gameObject.SetActive(!active);
            powersCG.gameObject.SetActive(!active);
            GameManager.Inst.coinCollectParentRT.parent.gameObject.SetActive(!active);
        }

        internal void ShowCollideParticle(Vector3 position)
        {
            collideParticleRT.gameObject.SetActive(false);
            collideParticleRT.localScale = 2 * GridManager.Inst.cellSize * GridManager.Inst.transform.localScale.x * Vector3.one;
            collideParticleRT.position = position;
            collideParticleRT.gameObject.SetActive(true);
        }

        public void On_Pause_Btn_Click()
        {
            if (Input.touchCount > 1 || hammerConfirmOb.activeSelf)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.Menu);
        }

        public void On_Hint_Btn_Click()
        {
            if (Input.touchCount > 1 || hammerConfirmOb.activeSelf)
                return;

            if (LevelToShow < hintUnlockLevel)
            {
                GameManager.Inst.Show_Toast($"{LocalizationControl.GetLocalizationString("Unlock at level")} {hintUnlockLevel}!");
                SoundManager.Inst.Play("Click");
                return;
            }

            RestartHintInvoke();

            ArrowController hintArrow = GridManager.Inst.GetArrowForPower(true);
            if (hintArrow == null)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Can't find hint!"));
                SoundManager.Inst.Play("Click");
                return;
            }

            if (Coins >= hintPrice)
            {
                Coins -= hintPrice;
                GameManager.Inst.SetCoinsText(Coins.ToString());
                CallBack();
            }
            else
            {
                SoundManager.Inst.Play("Click");
                AdsManager.Inst.RequestAndLoadRewardedAd(() =>
                {
                    CallBack();
                });
            }

            void CallBack()
            {
                SoundManager.Inst.Play("Hint");
                hintArrow.SetAsHint(GameManager.Inst.mainCamera.backgroundColor);
                GameManager.Inst.StartCoroutine(GridManager.Inst.FocusOnHintUse(hintArrow));
                if (GameManager.gameType == GameManager.GameType.Difficulty)
                    IsLevelStarted = true;
                else if (GameManager.gameType == GameManager.GameType.Shape)
                    IsShapeLevelStarted = true;
            }
        }

        public void On_Grid_Btn_Click()
        {
            if (Input.touchCount > 1 || hammerConfirmOb.activeSelf)
                return;

            if (LevelToShow < gridUnlockLevel)
            {
                GameManager.Inst.Show_Toast($"{LocalizationControl.GetLocalizationString("Unlock at level")} {gridUnlockLevel}!");
                SoundManager.Inst.Play("Click");
                return;
            }

            if (isGridUsed)
            {
                GridManager.Inst.ToggleGridLines();
                SoundManager.Inst.Play("Click");
                return;
            }

            if (Coins >= gridPrice)
            {
                Coins -= gridPrice;
                GameManager.Inst.SetCoinsText(Coins.ToString());
                CallBack();
            }
            else
            {
                SoundManager.Inst.Play("Click");
                AdsManager.Inst.RequestAndLoadRewardedAd(() =>
                {
                    CallBack();
                });
            }

            void CallBack()
            {
                if (GameManager.gameType == GameManager.GameType.Difficulty)
                    IsLevelStarted = true;
                else if (GameManager.gameType == GameManager.GameType.Shape)
                    IsShapeLevelStarted = true;
                GridManager.Inst.ToggleGridLines();
                RefreshCoinOrAdForPower();
            }
        }

        public void On_Hammer_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (LevelToShow < hammerUnlockLevel)
            {
                GameManager.Inst.Show_Toast($"{LocalizationControl.GetLocalizationString("Unlock at level")} {hammerUnlockLevel}!");
                SoundManager.Inst.Play("Click");
                return;
            }

            HammerConfirmSetActive(!hammerConfirmOb.activeSelf);
            if (hammerConfirmOb.activeSelf)
            {
                CancelInvoke(nameof(HintIconAnim));
                StopHintAnim();
            }
            else
            {
                RestartHintInvoke();
            }
        }

        public void On_MagicWand_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (LevelToShow < magicWandUnlockLevel)
            {
                GameManager.Inst.Show_Toast($"{LocalizationControl.GetLocalizationString("Unlock at level")} {magicWandUnlockLevel}!");
                SoundManager.Inst.Play("Click");
                return;
            }

            if (Coins >= magicWandPrice)
            {
                Coins -= magicWandPrice;
                GameManager.Inst.SetCoinsText(Coins.ToString());
                GameManager.Inst.StartCoroutine(MagicWandCallBack());
            }
            else
            {
                SoundManager.Inst.Play("Click");
                AdsManager.Inst.RequestAndLoadRewardedAd(() =>
                {
                    GameManager.Inst.StartCoroutine(MagicWandCallBack());
                });
            }
        }
    }
}
