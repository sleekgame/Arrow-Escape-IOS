using UnityEngine;

namespace ArrowPuzzle
{
    public class SafeAreaRectTransform : MonoBehaviour
    {
        private RectTransform panel;
        private Rect lastSafeArea = new(0, 0, 0, 0);

        private void Awake()
        {
            panel = GetComponent<RectTransform>();
            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            var safeArea = GetSafeArea();

            if (safeArea != lastSafeArea)
                ApplySafeArea(safeArea);
        }

        private static Rect GetSafeArea()
        {
            return Screen.safeArea;
        }

        private void ApplySafeArea(Rect r)
        {
            lastSafeArea = r;

            var anchorMin = r.position;
            var anchorMax = r.position + r.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            panel.anchorMin = anchorMin;
            panel.anchorMax = anchorMax;
        }
    }
}