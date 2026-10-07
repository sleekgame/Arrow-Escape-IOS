using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
// using MoreMountains.NiceVibrations;

using static ArrowPuzzle.GeneralDataManager;

namespace ArrowPuzzle
{
    public class ArrowController : MonoBehaviour
    {
        public RectTransform arrowRT;
        public UILine uiLine;
        internal Arrow arrowData;
        internal bool isAnim, isUsedAsHint, isSetAsWrong;
        internal Image gridLineImg;
        internal List<Image> clickableImages = new();
        [SerializeField] private Image arrowImg;

        private void OnEnable()
        {

            IsDayTheme.AddListener(OnThemeChange);
        }

        private void OnDisable()
        {
            IsDayTheme.RemoveListener(OnThemeChange);
        }

        private void OnDestroy()
        {
            if (gridLineImg != null)
                Destroy(gridLineImg.gameObject);
        }

        public void OnThemeChange(bool isDayTheme)
        {
            RefreshForColor();
            if (gridLineImg != null) gridLineImg.color = GridManager.gridLine;
        }

        internal void SetThis(Arrow arrowData)
        {
            arrowRT.localEulerAngles = new Vector3(0, 0, GridManager.Inst.GetNormalDirection(arrowData.Dx, arrowData.Dy) * -90);
            this.arrowData = arrowData;
            RefreshForColor();
        }

        internal void RefreshForColor()
        {
            Color arrowColor = isSetAsWrong ? GridManager.wrongArrowColor : GetDefaultArrowColor();
            uiLine.color = arrowImg.color = arrowColor;
            if (gridLineImg != null) gridLineImg.color = GridManager.gridLine;
        }

        private static Color GetDefaultArrowColor()
        {
            return IsDayTheme.Value ? Color.black : GridManager.defaultArrowColor;
        }

        internal void SetAsHint(Color32 colorB)
        {
            isUsedAsHint = true;
            if (!TryGetComponent(out HintAnim hintAnim))
                hintAnim = gameObject.AddComponent<HintAnim>();
            hintAnim.SetThis(uiLine, arrowImg);
            hintAnim.Play(uiLine.color, colorB);
        }

        internal void PlayColorAnimOnRelease()
        {
            Color releaseColor = IsDayTheme.Value ? Color.black : GridManager.correctArrowAnimColor;
            uiLine.DOColor(releaseColor, 0.2f).OnUpdate(() => { arrowImg.color = uiLine.color; }).OnComplete(() =>
            {
                uiLine.DOColor(GetDefaultArrowColor(), 0.2f).OnUpdate(() => { arrowImg.color = uiLine.color; }).SetDelay(0.1f);
            });
        }

        public void OnArrowClick()
        {
            if (Input.touchCount > 1 || ZoomController.isChanged)
                return;

            PointerEventData pointerEventData = new(EventSystem.current);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> results = new();
            EventSystem.current.RaycastAll(pointerEventData, results);
            Dictionary<RaycastResult, ArrowController> resultWithArrows = new();

            // if (SoundManager.IsVibrationOn)
            //     MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);


            foreach (RaycastResult result in results)
            {
                if (!result.gameObject.CompareTag("Clickable"))
                    continue;

                if (result.gameObject.transform.parent.TryGetComponent(out ArrowController arrow))
                    resultWithArrows.Add(result, arrow);
            }

            ArrowController closestArrow = null;
            float closestDistance = float.MaxValue;
            Vector3 mousePos = Input.mousePosition;
            Vector3 worldPos = GameManager.Inst.mainCamera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 100));
            float scaleMultiplier = 1 / GameManager.Inst.canvasRT.localScale.x;
            if (resultWithArrows.Count > 0)
            {
                foreach (KeyValuePair<RaycastResult, ArrowController> keyValue in resultWithArrows)
                {
                    float dis = Vector3.Distance(worldPos, keyValue.Key.gameObject.transform.position) * scaleMultiplier;

                    if (GridManager.Inst.CanMoveOut(keyValue.Value, out float moveDistance) || GameManager.Inst.gamePlay.hammerConfirmOb.activeSelf)
                    {
                        if (dis < closestDistance)
                        {
                            closestDistance = dis;
                            closestArrow = keyValue.Value;
                        }
                    }
                    else if (dis <= (GridManager.Inst.cellSize * GridManager.Inst.gridRT.localScale.x) / 2)
                    {
                        closestArrow = null;
                        GridManager.Inst.OnArrowClick(keyValue.Value, false, false);
                        break;
                    }
                }

                if (GameManager.Inst.gamePlay.hammerConfirmOb.activeSelf)
                {
                    if (closestDistance <= (GridManager.Inst.cellSize * GridManager.Inst.gridRT.localScale.x) / 2)
                    {
                        SoundManager.Inst.Play("Click");
                        if (Coins >= GamePlayController.hammerPrice)
                        {
                            Coins -= GamePlayController.hammerPrice;
                            GameManager.Inst.SetCoinsText(Coins.ToString());
                            GridManager.Inst.OnArrowClick(closestArrow, true, false, mousePos);
                        }
                        else
                        {
                            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
                            {
                                GridManager.Inst.OnArrowClick(closestArrow, true, false, mousePos);
                            });
                        }
                    }
                }
                else if (closestArrow != null)
                    GridManager.Inst.OnArrowClick(closestArrow, false, false);
            }
        }
    }
}