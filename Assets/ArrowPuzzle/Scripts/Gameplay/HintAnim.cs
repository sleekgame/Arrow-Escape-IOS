using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class HintAnim : MonoBehaviour
    {
        private UILine uiLine;
        private Image arrowImg;
        private Tween t;

        internal void SetThis(UILine uiLine, Image arrowImg)
        {
            this.uiLine = uiLine;
            this.arrowImg = arrowImg;
        }

        internal void Play(Color a, Color b)
        {
            if (t != null)
                t.Kill();

            t = DOTween.To(() => { return a; }, (color) =>
            {
                uiLine.color = color;
                arrowImg.color = color;
            }
            , Color.Lerp(a, b, 0.7f), 0.9f).SetLoops(-1, LoopType.Yoyo);
        }

        private void OnDestroy()
        {
            if (t != null)
                t.Kill();
        }
    }
}