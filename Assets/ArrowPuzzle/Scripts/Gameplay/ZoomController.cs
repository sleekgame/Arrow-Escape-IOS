using UnityEngine;

namespace ArrowPuzzle
{
    public class ZoomController : MonoBehaviour
    {
        [SerializeField] private RectTransform thisRt;
        private float zoomOutMin, zoomOutMax, scale;
        private Vector2 preClickPos, pointerPos;
        private RectTransform parentRt;
        private bool isTwoFingers, canChange = true, isCompletedBufferDistance;
        internal static bool isChanged;
        [SerializeField] private GridManager gridManager;

        private void Awake()
        {
            scale = 1f;
            zoomOutMin = scale / 3;
            zoomOutMax = scale * 2;
            parentRt = transform.parent.GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            isChanged = false;
            canChange = true;
            isCompletedBufferDistance = false;
        }

        private void Update()
        {
            if (GameManager.activeScreen == GameManager.Screens.Home)
                return;

            if (Input.GetMouseButtonUp(0))
            {
                isChanged = false;
                canChange = true;
                isCompletedBufferDistance = false;
            }

            if (Input.touchCount == 0)
            {
#if !UNITY_EDITOR
            return;
#endif
            }

            if (!canChange)
                return;

            if (Input.GetMouseButtonDown(0))
            {
                if (GameManager.Inst.IsMouseOverAnyUi())
                {
                    canChange = false;
                    return;
                }
                else
                    preClickPos = GetDragPos(Input.mousePosition) - thisRt.anchoredPosition;
            }

            if (Input.touchCount == 2)
            {
                isTwoFingers = true;
                var touchZero = Input.GetTouch(0);
                var touchOne = Input.GetTouch(1);

                var touchZeroPrevPos = touchZero.position - touchZero.deltaPosition;
                var touchOnePrevPos = touchOne.position - touchOne.deltaPosition;

                var prevMagnitude = (touchZeroPrevPos - touchOnePrevPos).magnitude;
                var currentMagnitude = (touchZero.position - touchOne.position).magnitude;

                var difference = currentMagnitude - prevMagnitude;
                if (difference * 0.001f != 0)
                {
                    Zoom(difference * 0.001f);
                }
                Vector2 touchZeroDeltaPos = GetDragPos(touchZero.position) - GetDragPos(touchZeroPrevPos);
                Vector2 touchOneDeltaPos = GetDragPos(touchOne.position) - GetDragPos(touchOnePrevPos);
                ClampPos(thisRt.anchoredPosition + ((touchZeroDeltaPos + touchOneDeltaPos) / 2f));
                return;
            }

            if (isTwoFingers)
            {
                preClickPos = GetDragPos(Input.mousePosition) - thisRt.anchoredPosition;
                isTwoFingers = false;
            }

            if (Input.GetMouseButton(0))
            {
                if (isCompletedBufferDistance)
                    ClampPos(GetDragPos(Input.mousePosition) - preClickPos);
                else if (Vector2.Distance(preClickPos, GetDragPos(Input.mousePosition) - thisRt.anchoredPosition) > 5)
                {
                    isCompletedBufferDistance = true;
                    preClickPos = GetDragPos(Input.mousePosition) - thisRt.anchoredPosition;
                }
            }

#if UNITY_EDITOR
            Zoom(Input.GetAxis("Mouse ScrollWheel"));
            ClampPos(thisRt.anchoredPosition);
#endif
        }

        private void Zoom(float increment)
        {
            var factor = Mathf.Clamp(thisRt.localScale.x + (thisRt.localScale.x * increment), zoomOutMin, zoomOutMax);
            thisRt.localScale = new Vector2(factor, factor);
#if !UNITY_EDITOR
        isChanged = true;
#endif
        }

        private void ClampPos(Vector2 pos)
        {
            float toAddInY = GameManager.Inst.gridBoundsRT.anchoredPosition.y;
            float xLimit = (GameManager.Inst.gridBoundsRT.rect.width / 2) + ((thisRt.rect.width * gridManager.gridRT.localScale.x) / 2);
            float yLimit = (GameManager.Inst.gridBoundsRT.rect.height / 2) + ((thisRt.rect.height * gridManager.gridRT.localScale.x) / 2);
            pos.x = Mathf.Clamp(pos.x, -xLimit, xLimit);
            pos.y = Mathf.Clamp(pos.y, -(yLimit - toAddInY), yLimit + toAddInY);
            if (Vector2.Distance(thisRt.anchoredPosition, pos) > 1)
                isChanged = true;
            thisRt.anchoredPosition = pos;
            gridManager.RefreshScaleAndPosOfOthers();
        }

        private Vector2 GetDragPos(Vector2 mousePos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, mousePos,
                GameManager.Inst.mainCamera, out pointerPos);
            return pointerPos;
        }
    }
}