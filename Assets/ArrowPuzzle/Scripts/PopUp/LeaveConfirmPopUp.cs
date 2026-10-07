using System.Linq;
using UnityEngine;

namespace ArrowPuzzle
{
    public class LeaveConfirmPopUp : MonoBehaviour
    {
        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Leave_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            AdsManager.Inst.ShowInterstitialAd(() =>
            {
                GeneralDataManager.IsOutOfMovesClosed = true;
                GamePlayController.OnGameRestart();
                GameManager.Inst.Show_Screen(GameManager.Screens.Home);
                GameManager.Inst.HidePopUp(gameObject);
                GameManager.Inst.HidePopUp(GameManager.activePopUpsObs.Last());
                if (GeneralDataManager.Life == 0)
                    GameManager.Inst.homeScreen.On_Life_Btn_Click();
            });
        }
    }
}