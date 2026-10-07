using UnityEngine;

namespace ArrowPuzzle
{
    public class ExitPopUp : MonoBehaviour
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

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        }
    }
}