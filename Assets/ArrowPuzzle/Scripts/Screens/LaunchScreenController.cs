using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class LaunchScreenController : MonoBehaviour
    {
        [SerializeField] private Slider launchSlider;
        [SerializeField] private CanvasGroup launchCanvas;
        private Tween launchTween;
        private bool isCompleted;

        int WaitTime;
        private void OnEnable()
        {
            WaitTime = Random.Range(2, 4);
            launchTween = launchSlider.DOValue(100, WaitTime).SetEase(Ease.Linear).OnComplete(Complete);
        }

        internal void Complete()
        {
            if (isCompleted)
                return;

            isCompleted = true;
            launchTween?.Kill();
            launchCanvas.DOFade(0, 0.5f).OnComplete(() =>
            {
                GameManager.Inst.Show_Screen(GameManager.Screens.Home);
            Application.targetFrameRate = 90;

                AdsManager.Inst.RequestBannerAd();
                AdsManager.Inst.LoadAppOpenAd();
            });
        }
    }
}