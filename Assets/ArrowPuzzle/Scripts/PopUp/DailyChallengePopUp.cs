using DG.Tweening;
using DG.Tweening.Core.Easing;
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
    public class DailyChallengePopUp : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI rewardText;
        [SerializeField] private RectTransform gridBgRT, gridBoundsRT;
        [SerializeField] private CanvasGroup myCg;
        [SerializeField] private Image bgToShowAfterFadeImg;

        private IEnumerator Start()
        {
            GeneralDataManager.Inst.RefreshDailyLevel(false);
            GameManager.gameType = GameManager.GameType.Daily;
            GridManager.Inst.GenerateLevel();

            rewardText.text = DailyCompleteReward.ToString();
            float scale = GetGridScale();
            GridManager.Inst.transform.position = gridBoundsRT.position;
            GridManager.Inst.transform.localScale = new Vector3(scale, scale, scale);
            bgToShowAfterFadeImg.color = GameManager.Inst.mainCamera.backgroundColor;
            GridManager.Inst.transform.gameObject.SetActive(true);
            yield return new WaitForEndOfFrame();
            if (GridManager.Inst.TryGetComponent(out Canvas canvas))
                canvas.overrideSorting = true;
        }

        private float GetGridScale()
        {
            float padding = 50;
            float ratio = GridManager.Inst.gridRT.rect.width / GridManager.Inst.gridRT.rect.height;
            if ((gridBoundsRT.rect.height - padding) * ratio > (gridBoundsRT.rect.width - padding))
            {
                float diff = gridBoundsRT.rect.height - (((gridBoundsRT.rect.width - padding) / ratio) + padding);
                gridBgRT.offsetMin += new Vector2(0, diff / 2);
                gridBgRT.offsetMax -= new Vector2(0, diff / 2);
            }
            else
            {
                float diff = gridBoundsRT.rect.width - (((gridBoundsRT.rect.height - padding) * ratio) + padding);
                gridBgRT.sizeDelta -= new Vector2(diff, 0);
            }
            return (gridBgRT.rect.width - padding) / GridManager.Inst.gridRT.rect.width;
        }

        public void On_Back_Btn_Click()
        {
            GameManager.Inst.HidePopUp(gameObject);
            GameManager.Inst.dailyGrid.gameObject.SetActive(false);
            GameManager.gameType = GameManager.GameType.Difficulty;
        }

        public void On_Play_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            if (Life == 0)
            {
                GameManager.Inst.Show_Popup(GameManager.Popups.NoLifes, false);
                return;
            }

            GameManager.Inst.No_Click_Panel_On_Off(true);
            GameManager.Inst.coinCG.DOKill();
            GameManager.Inst.coinCG.DOFade(0, 0.3f);
            myCg.DOFade(0, 0.3f).OnComplete(() =>
            {
                GridManager.Inst.transform.DOKill();
                GridManager.Inst.transform.DOMove(GameManager.Inst.gridBoundsRT.position, 0.5f);
                GridManager.Inst.transform.DOScale(1f, 0.5f).OnComplete(() =>
                {
                    GameManager.Inst.gamePlay.headerCG.DOKill();
                    GameManager.Inst.gamePlay.powersCG.DOKill();
                    GameManager.Inst.gamePlay.headerCG.alpha = 0;
                    GameManager.Inst.gamePlay.powersCG.alpha = 0;

                    GameManager.Inst.HidePopUp(gameObject);
                    GameManager.gameType = GameManager.GameType.Daily;
                    GameManager.Inst.Show_Screen(GameManager.Screens.GamePlay);

                    GameManager.Inst.coinCG.DOFade(1, 0.3f);
                    GameManager.Inst.gamePlay.headerCG.DOFade(1, 0.3f);
                    GameManager.Inst.gamePlay.powersCG.DOFade(1, 0.3f).OnComplete(() =>
                    {
                        GameManager.Inst.No_Click_Panel_On_Off(false);
                    });
                });
            });

        }
    }
}