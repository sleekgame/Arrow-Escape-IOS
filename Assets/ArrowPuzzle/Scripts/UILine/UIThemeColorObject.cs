using UnityEngine;
using UnityEngine.UI;
using ArrowPuzzle;

namespace ArrowGame
{
    [RequireComponent(typeof(Graphic))]
    public class UIThemeColorObject : MonoBehaviour
    {
        public Color dayColor = Color.white;
        public Color nightColor = Color.white;

        private Graphic graphic;

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
        }

        private void OnEnable()
        {
            GeneralDataManager.IsDayTheme.AddListener(OnThemeChange);
        }

        private void OnDisable()
        {
            GeneralDataManager.IsDayTheme.RemoveListener(OnThemeChange);
        }

        private void OnThemeChange(bool isDayTheme)
        {
            graphic.color = isDayTheme ? dayColor : nightColor;
        }
    }
}