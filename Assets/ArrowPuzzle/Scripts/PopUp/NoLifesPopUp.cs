using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class NoLifesPopUp : MonoBehaviour
    {
        [SerializeField] private Text lifeText, priceText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Canvas canvas;
        private int lifeAddPrice = 300;

        private void Start()
        {
            priceText.text = lifeAddPrice.ToString();
            lifeText.text = GeneralDataManager.Life.ToString();
            if (GameManager.activeScreen == GameManager.Screens.Home)
                canvas.overrideSorting = true;
        }

        private void OnEnable()
        {
            if (GameManager.activePopUps.Contains(GameManager.Popups.DailyChallenge))
            {
                GameManager.Inst.dailyGrid.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (GameManager.activePopUps.Contains(GameManager.Popups.DailyChallenge))
            {
                GameManager.Inst.dailyGrid.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            timerText.text = LocalizationControl.GetLocalizationString("Next life in ") + GameManager.Inst.homeScreen.lifeTimerText.text;
        }

        public void On_Coins_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            if (GeneralDataManager.Coins < lifeAddPrice)
            {
                GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("Not enough coins!"));
                return;
            }

            GeneralDataManager.Coins -= lifeAddPrice;
            GameManager.Inst.SetCoinsText(GeneralDataManager.Coins.ToString());
            AddLifeCallBack();
        }

        public void On_Ad_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            AdsManager.Inst.RequestAndLoadRewardedAd(() =>
            {
                AddLifeCallBack();
            });
        }

        private void AddLifeCallBack()
        {
            GeneralDataManager.Life++;
            lifeText.text = GeneralDataManager.Life.ToString();
            if (GeneralDataManager.Life == 5)
                GameManager.Inst.homeScreen.OnLifeFull();
            GameManager.Inst.Show_Toast(LocalizationControl.GetLocalizationString("1 Life Added!"));
        }

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }
    }
}