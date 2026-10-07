using DG.Tweening;
using UnityEngine;

namespace ArrowPuzzle
{
    public class Toast : MonoBehaviour
    {
        [SerializeField] private CanvasGroup toastCanvasGrp;
        [SerializeField] private float spawnDuration = 0.25f;
        [SerializeField] private float visibleDuration = 1.4f;
        [SerializeField] private float fadeDuration = 0.35f;
        [SerializeField] private float moveUpDistance = 80f;

        private RectTransform rectTransform;
        private Sequence toastSequence;

        private void Awake()
        {
            rectTransform = transform as RectTransform;
        }

        private void Start()
        {
            PlayAnimation();
        }

        private void OnDestroy()
        {
            toastSequence?.Kill();
        }

        private void PlayAnimation()
        {
            Vector2 startPosition = rectTransform.anchoredPosition;
            Vector2 endPosition = startPosition + new Vector2(0f, moveUpDistance);

            toastCanvasGrp.alpha = 0f;
            toastCanvasGrp.blocksRaycasts = false;
            rectTransform.anchoredPosition = startPosition;
            rectTransform.localScale = Vector3.one * 0.85f;

            toastSequence = DOTween.Sequence()
                .Join(toastCanvasGrp.DOFade(1f, spawnDuration))
                .Join(rectTransform.DOScale(1f, spawnDuration).SetEase(Ease.OutBack))
                .AppendInterval(visibleDuration)
                .Append(rectTransform.DOAnchorPos(endPosition, fadeDuration).SetEase(Ease.OutSine))
                .Join(toastCanvasGrp.DOFade(0f, fadeDuration))
                .OnComplete(() => Destroy(gameObject));
        }
    }
}
