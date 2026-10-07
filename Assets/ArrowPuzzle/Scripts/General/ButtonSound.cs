// using MoreMountains.NiceVibrations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour, IPointerDownHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            if (!SoundManager.IsVibrationOn)  return;
               

            // MMVibrationManager.Haptic(HapticTypes.Selection);
        }


        private void Awake() => GetComponent<Button>().onClick.AddListener(() => SoundManager.Inst.Play("Click"));


    }
}