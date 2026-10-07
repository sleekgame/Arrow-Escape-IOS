using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static ArrowPuzzle.SoundManager;

namespace ArrowPuzzle
{
    public class MenuPopUp : MonoBehaviour
    {
        [SerializeField] private Sprite toggleOn, toggleOff;
        [SerializeField] private Image musicToggleImg, soundToggleImg, vibrateToggleImg;
        private void Start()
        {
            musicToggleImg.sprite = IsMusicOn ? toggleOn : toggleOff;
            soundToggleImg.sprite = IsSoundOn ? toggleOn : toggleOff;
            vibrateToggleImg.sprite = IsVibrationOn ? toggleOn : toggleOff;
        }

        internal void GoHome()
        {
            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GameManager.Inst.HidePopUp(gameObject);
                GridManager.Inst.DestroyAllHints();
                GameManager.Inst.Show_Screen(GameManager.Screens.Home);
            });
        }

        public void On_Sound_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            SoundManager.Inst.ToggleSound();
            soundToggleImg.sprite = IsSoundOn ? toggleOn : toggleOff;
        }

        public void On_Music_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            SoundManager.Inst.ToggleMusic();
            musicToggleImg.sprite = IsMusicOn ? toggleOn : toggleOff;
        }

        public void On_Vibration_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            SoundManager.Inst.ToggleVibration();
            vibrateToggleImg.sprite = IsVibrationOn ? toggleOn : toggleOff;
        }

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Home_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            if (GameManager.gameType == GameManager.GameType.Daily)
                GameManager.Inst.Show_Popup(GameManager.Popups.SaveWarning, false);
            else
                GoHome();
        }

        public void On_Restart_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.Show_Popup(GameManager.Popups.RestartGame, false);
        }
    }
}