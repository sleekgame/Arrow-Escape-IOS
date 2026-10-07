using UnityEngine;

namespace ArrowPuzzle
{
    public class AdLoaderPanelController : MonoBehaviour
    {
        [SerializeField] private float waitTime = 20f;
        private void OnEnable() => Invoke(nameof(DisablePanel), waitTime);

        private void DisablePanel() => gameObject.SetActive(false);

        private void OnDisable()
        {
            CancelInvoke(nameof(DisablePanel));
            if (GameManager.activePopUps.Contains(GameManager.Popups.LevelComplete))
                FindAnyObjectByType<LevelCompletePopUp>()?.PlaySliderAnim();
        }

    }
}