using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ArrowPuzzle
{
    public class PopUpClickClose : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.pointerCurrentRaycast.gameObject.name != name) return;
            SoundManager.Inst.Play("Click");
            GameManager.Inst.BackPressOnPopUp();
        }
    }
}