using UnityEngine;

namespace ArrowPuzzle
{
    public class AppOpenAdLoader : MonoBehaviour
    {
        [SerializeField] private float loadTime = 10f;
        private void OnEnable() => Invoke(nameof(AutoDisable), loadTime);

        private void AutoDisable() => gameObject.SetActive(false);

        private void OnDisable()
        {
            CancelInvoke(nameof(AutoDisable));
            AdsManager.Inst.CanShowAppOpen = true;
        }
    }
}