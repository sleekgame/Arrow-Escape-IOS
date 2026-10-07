using UnityEngine;

namespace ArrowPuzzle
{
    public class RateUsPopUp : MonoBehaviour
    {
        public void On_No_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Yes_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.On_Rate_Btn_Click();
            GameManager.Inst.HidePopUp(gameObject);
        }
    }
}