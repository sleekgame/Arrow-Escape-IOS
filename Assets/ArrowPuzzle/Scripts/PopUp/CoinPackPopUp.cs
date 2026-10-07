using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ArrowPuzzle
{
    public class CoinPackPopUp : MonoBehaviour
    {
        [SerializeField] private RectTransform rewardBgRT, coinPrefabRT, coinStartPosRT;
        [SerializeField] private TextMeshProUGUI rewardText, messageText;
        [SerializeField] private GameObject watchAdBtnOb;
        [SerializeField] private CanvasGroup cg;

        [SerializeField] private List<RectTransform> itemRects = new List<RectTransform>();


        private void Start()
        {
            messageText.text = LocalizationControl.GetLocalizationString("Watch an video ad to earn", GameManager.FreeCoins);
            rewardText.text = GameManager.FreeCoins.ToString();
            rewardBgRT.sizeDelta = new Vector2(rewardText.preferredWidth + 100, rewardBgRT.sizeDelta.y);
            GameManager.Inst.No_Click_Panel_ForPopUpAnim_On_Off(true);
            cg.alpha = 0;
            cg.DOFade(1f, 0.3f).OnComplete(() =>
            {
                GameManager.Inst.No_Click_Panel_ForPopUpAnim_On_Off(false);
            });
            AnimateItemsIn();
        }

        private void AnimateItemsIn()
        {
            float delay = 0f;
            foreach (RectTransform itemRect in itemRects)
            {
                itemRect.localScale = Vector3.zero;
                itemRect.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetDelay(delay);
                delay += 0.1f;
            }
        }

        private void AnimateItemsOut()
        {
            foreach (RectTransform itemRect in itemRects)
            {
                itemRect.DOScale(0f, 0.2f);
            }
        }


        private IEnumerator CollectCoinsCoroutine()
        {
            Debug.Log("CollectCoinsCoroutine");
            Vector3 targetPos = GameManager.Inst.GetCoinTarget().position;
            float delay = 0.1f;
            for (int i = 0; i < 10; i++)
            {
                RectTransform rt = Instantiate(coinPrefabRT, GameManager.Inst.coinCollectParentRT);
                rt.position = coinStartPosRT.position;
                rt.sizeDelta = coinStartPosRT.sizeDelta;
                rt.DOSizeDelta(new(73, 73), 1f).SetDelay(delay);
                rt.DOMove(targetPos, 1f).SetDelay(delay);
                Destroy(rt.gameObject, 1 + delay);
                delay += 0.1f;
            }
            yield return new WaitForSeconds(1f + delay);
            GameManager.Inst.SetCoinsText(GeneralDataManager.Coins.ToString());
            SoundManager.Inst.Play("CoinCollect");
            if (this != null)
                On_Close_Btn_Click();
        }

        public void On_WatchAd_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
            {
                GeneralDataManager.Coins += GameManager.FreeCoins;
                GameManager.Inst.StartCoroutine(CollectCoinsCoroutine());
                watchAdBtnOb.SetActive(false);
                messageText.gameObject.SetActive(false);
            });
        }

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            GameManager.Inst.No_Click_Panel_ForPopUpAnim_On_Off(true);
            AnimateItemsOut();
            cg.DOFade(0f, 0.19f).OnComplete(() =>
            {
                GameManager.Inst.No_Click_Panel_ForPopUpAnim_On_Off(false);
                Destroy(gameObject);
            });
            DOVirtual.DelayedCall(0.2f, () =>
            {
                if (this != null)
                    GameManager.Inst.HidePopUp(gameObject);
            });
        }
    }
}