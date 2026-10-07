using DG.Tweening;
using System.Collections;
using System.Linq;
using UnityEngine;
using static ArrowPuzzle.GeneralDataManager;

namespace ArrowPuzzle
{
    public class TutorialPopUp : MonoBehaviour
    {
        private Transform handTargetTR;
        [SerializeField] private GameObject noClickOb, gameplayNoClickOb;
        [SerializeField] private RectTransform handRT, zoomTutorialRT;
        private int initialOccupiedCount;
        private IEnumerator Start()
        {
            handRT.gameObject.SetActive(false);
            zoomTutorialRT.gameObject.SetActive(false);
            noClickOb.SetActive(true);
            gameplayNoClickOb.SetActive(false);
            if (TutorialIndex == 0)
            {
                yield return new WaitForSeconds(0.5f);
                noClickOb.SetActive(false);
                ShowGameplayTutorial();
            }
            else if (TutorialIndex == 1)
            {
                ShowZoomTutorial();
            }
        }

        private void Update()
        {
            if (handTargetTR != null)
            {
                handRT.position = handTargetTR.position;
                if (GridManager.Inst.occupiedDict.Count(kv => kv.Value) != initialOccupiedCount)
                {
                    handTargetTR = null;
                    gameplayNoClickOb.SetActive(false);
                    GameManager.Inst.coinCG.DOFade(1, 0.3f);
                    GameManager.Inst.gamePlay.headerCG.DOFade(1, 0.3f);
                    GameManager.Inst.gamePlay.powersCG.DOFade(1, 0.3f);
                    GameManager.Inst.HidePopUp(gameObject);
                }
            }
            if (zoomTutorialRT.gameObject.activeSelf)
            {
                if ((Application.platform == RuntimePlatform.WindowsEditor && Input.GetMouseButtonDown(0)) ||
                    Input.touchCount > 1)
                {
                    GameManager.Inst.HidePopUp(gameObject);
                }
            }
        }

        private void ShowGameplayTutorial()
        {
            gameplayNoClickOb.SetActive(true);
            handTargetTR = GridManager.Inst.transform.GetChild(0);
            handRT.position = handTargetTR.position;
            handRT.gameObject.SetActive(true);
            initialOccupiedCount = GridManager.Inst.occupiedDict.Count(kv => kv.Value);
            TutorialIndex = 1;
        }

        private void ShowZoomTutorial()
        {
            zoomTutorialRT.gameObject.SetActive(true);
            TutorialIndex = 2;
        }
    }
}