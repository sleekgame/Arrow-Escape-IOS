using UnityEngine;
using UnityEngine.Events;

namespace ArrowPuzzle
{
    public class SaveWarningPopUp : MonoBehaviour
    {
        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Yes_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
            MenuPopUp menuPopUp = FindAnyObjectByType<MenuPopUp>();
            if (menuPopUp != null)
                menuPopUp.GoHome();
        }
    }
}