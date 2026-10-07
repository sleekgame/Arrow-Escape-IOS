using DG.Tweening;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ArrowPuzzle.SoundManager;

namespace ArrowPuzzle
{
    public class SettingPopUp : MonoBehaviour
    {
        #region Variables

        [SerializeField] private Sprite toggleOn, toggleOff;
        [SerializeField] private Image musicToggleImg, soundToggleImg, vibrateToggleImg;

        [SerializeField] private List<RectTransform> itemRects = new List<RectTransform>();

        [SerializeField] TMPro.TextMeshProUGUI versionText;

        #endregion

        #region Start & Awake

        private int GetAndroidVersionCode()
        {
#if UNITY_ANDROID && !UNITY_EDITOR

        using (AndroidJavaClass unityPlayer =
               new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity =
               unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
        using (AndroidJavaObject packageManager =
               activity.Call<AndroidJavaObject>("getPackageManager"))
        using (AndroidJavaObject packageInfo =
               packageManager.Call<AndroidJavaObject>(
                   "getPackageInfo",
                   activity.Call<string>("getPackageName"),
                   0))
        {
            return packageInfo.Get<int>("versionCode");
        }

#else
            return 0;
#endif
        }

        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            int versionCode = GetAndroidVersionCode();
            versionText.text = "V." + Application.version+ "." + versionCode;
#endif


            musicToggleImg.sprite = IsMusicOn ? toggleOn : toggleOff;
            soundToggleImg.sprite = IsSoundOn ? toggleOn : toggleOff;
            vibrateToggleImg.sprite = IsVibrationOn ? toggleOn : toggleOff;
        }

        private void Start()
        {
            AnimateItemsIn();
        }

        #endregion

        public void LanguagePanelOpenClose()
        {
            GameManager.Inst.languagePanel.gameObject.SetActive(true);
            GameManager.Inst.languageScreen.ShowDirect();
            StartCoroutine(GameManager.Inst.languageScreen.SetupAndScrollCoroutine());
        }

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


        #region Button Methods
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

        public void On_Theme_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.OnThemeToggleChange();
        }

        public void On_Rate_Button_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.On_Rate_Btn_Click();
        }

        public void On_Share_Button_Click()
        {
            if (Input.touchCount > 1)
                return;
            Share_Game();
        }

        public void On_cancel_Button_Click()
        {
            if (Input.touchCount > 1)
                return;
            AnimateItemsOut();
            DOVirtual.DelayedCall(0.2f, () =>
            {
                if (this != null)
                    GameManager.Inst.HidePopUp(gameObject);
            });
        }
        #endregion

        #region  Functions

        private static void Share_Game()
        {
            AdsManager.Inst.CanShowAppOpen = false;
            string ShareMessage = "Say goodbye to boredom!\nPlay Arrow Puzzle to relax and keep your mind sharp.\nGive it a try, Download Now!" +
              "\n\nAndroid : " + GeneralDataManager.androidShareLink +
             "\n\nIPhone : " + GeneralDataManager.iPhoneShareLink;
#if UNITY_ANDROID
            var intentClass = new AndroidJavaClass("android.content.Intent");
            var intentObject = new AndroidJavaObject("android.content.Intent");

            intentObject.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
            intentObject.Call<AndroidJavaObject>("setType", "text/plain");
            intentObject.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), ShareMessage);

            var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var currentActivity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intentObject, "Share your high score");
            currentActivity.Call("startActivity", chooser);
#elif UNITY_IOS
        NativeShare.Share(ShareMessage);
#endif
        }

        #endregion
    }
}
