using System.Collections.Generic;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowPuzzle
{
    public class RemoveAdsPopUp : MonoBehaviour
    {
        [SerializeField] private GameObject loaderOb;
        [SerializeField] private IAPProductButton productButton;

        [SerializeField] private List<RectTransform> itemRects = new List<RectTransform>();

        private void Start()
        {
            IAPManager.Inst.InitializeIAP();
            SetupPriceText();
            AnimateItemsIn();
        }

        internal void SetupPriceText()
        {
            productButton.Update_IAP_Button();
        }

        internal void LoaderSetActive(bool show) => loaderOb.SetActive(show);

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

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1 || loaderOb.activeSelf)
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