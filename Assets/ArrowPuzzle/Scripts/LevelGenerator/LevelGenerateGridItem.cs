using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowPuzzle
{
    public class LevelGenerateGridItem : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
    {
        [SerializeField] private TextMeshProUGUI indexText;
        public int x, y, index;
        public Image img;

        private void Start()
        {
            indexText.text = index.ToString();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            LevelGenerator.Inst.DeselectArrow();
            if (LevelGenerator.Inst.arrows.Any(arrow => arrow.Indices.Contains(index)))
            {
                LevelGenerator.Inst.SelectArrowContains(index);
                return;
            }

            LevelGenerator.Inst.CreateNewArrow();
            LevelGenerator.Inst.currentArrow.Indices.Insert(0, index);
            LevelGenerator.Inst.currentArrow.X = x;
            LevelGenerator.Inst.currentArrow.Y = y;
            img.color = new Color(0, 0.5f, 0, 1);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (LevelGenerator.Inst.currentArrow == null || !Input.GetMouseButton(0))
            {
                return;
            }

            if (LevelGenerator.Inst.arrows.Any(arrow => arrow.Indices.Contains(index)) || LevelGenerator.Inst.currentArrow.Indices.Contains(index))
            {
                MouseUp();
                return;
            }
            LevelGenerator.Inst.currentArrow.Indices.Insert(0, index);
            LevelGenerator.Inst.currentArrow.X = x;
            LevelGenerator.Inst.currentArrow.Y = y;
            img.color = new Color(0, 0.5f, 0, 1);
        }

        private void MouseUp()
        {
            if (LevelGenerator.Inst.currentArrow.Indices.Count < 2)
            {
                LevelGenerator.Inst.selectedArrow = LevelGenerator.Inst.currentArrow;
                LevelGenerator.Inst.On_Delete_Btn_Click();
                LevelGenerator.Inst.currentArrow = null;
            }
            else
            {
                LevelGenerator.Inst.SaveArrow();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (LevelGenerator.Inst.currentArrow == null)
                return;
            MouseUp();
        }
    }
}