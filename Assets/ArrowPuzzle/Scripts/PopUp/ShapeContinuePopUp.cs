using UnityEngine;

namespace ArrowPuzzle
{
    public class ShapeContinuePopUp : MonoBehaviour
    {
        public void On_Continue_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GameManager.Inst.HidePopUp(gameObject);
                GameManager.Inst.homeScreen.ShapePlay_Callback();
            });
        }

        public void On_New_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GameManager.Inst.HidePopUp(gameObject);
                GameManager.gameType = GameManager.GameType.Shape;
                GameManager.Inst.Show_Popup(GameManager.Popups.RestartGame);
                FindAnyObjectByType<RestartGamePopUp>().On_Restart_Btn_Click();
            });
        }

        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }
    }
}
