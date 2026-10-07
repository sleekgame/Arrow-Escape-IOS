using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ArrowPuzzle
{
    public class FreeCoinsPopUp : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private RectTransform coinPrefabRT, coinStartPosRT, watchAdRT;
        [SerializeField] private Canvas canvas;

        [SerializeField] private List<RectTransform> itemRects = new List<RectTransform>();


        private void Start()
        {
            if (GameManager.activeScreen == GameManager.Screens.Home)
                canvas.overrideSorting = true;
            messageText.text = LocalizationControl.GetLocalizationString("Watch an video ad to earn", GameManager.FreeCoins);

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


        public void On_Watch_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
            {
                watchAdRT.gameObject.SetActive(false);
                GeneralDataManager.Coins += GameManager.FreeCoins;
                GameManager.Inst.StartCoroutine(CollectCoinsCoroutine());
            });
        }

        private IEnumerator CollectCoinsCoroutine()
        {
            Debug.Log("CollectCoinsCoroutine");
            Vector3 targetPos = GameManager.Inst.GetCoinTarget().position;
            float delay = 0.1f;
            Vector2 defaultSize = coinPrefabRT.sizeDelta;
            for (int i = 0; i < 10; i++)
            {
                RectTransform rt = Instantiate(coinPrefabRT, GameManager.Inst.coinCollectParentRT);
                rt.position = coinStartPosRT.position;
                rt.sizeDelta = defaultSize;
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

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            AnimateItemsOut();
            DOVirtual.DelayedCall(0.2f, () =>
            {
                if (this != null)
                    GameManager.Inst.HidePopUp(gameObject);
            });
        }
    }
}