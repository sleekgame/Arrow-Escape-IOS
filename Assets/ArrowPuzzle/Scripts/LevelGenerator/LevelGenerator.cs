using Newtonsoft.Json;
using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using static ArrowPuzzle.GeneralDataManager;

namespace ArrowPuzzle
{
    public class LevelGenerator : MonoBehaviour
    {
        [SerializeField] private RectTransform gridBoundsRT, gridItemPrefabRT, gridRT, arrowPrefabRT;
        [SerializeField] private Vector2Int gridSize;
        public string fileName;
        internal static LevelGenerator Inst;
        internal List<Arrow> arrows = new();
        internal Arrow currentArrow = null, selectedArrow = null;
        private Dictionary<Arrow, UILine> uiLines = new();
        private List<LevelGenerateGridItem> gridItems = new();
        float cellSize;

        private void Awake()
        {
            Inst = this;
        }

        private void Start()
        {
            On_Reset_Btn_Click();
            if (!Directory.Exists(Application.dataPath + "/GeneratedLevels"))
                Directory.CreateDirectory(Application.dataPath + "/GeneratedLevels");
        }

        internal void CreateNewArrow()
        {
            Arrow arrow = new();
            arrow.Indices = new();
            currentArrow = arrow;
        }

        internal void SaveArrow()
        {
            arrows.Add(currentArrow);
            foreach (LevelGenerateGridItem gridItem in gridItems)
            {
                if (currentArrow.Indices.Contains(gridItem.index))
                    gridItem.img.color = new Color(0.5f, 0, 0, 1f);
            }
            RectTransform uiLineRT = Instantiate(arrowPrefabRT, gridRT);
            UILine uiLine = uiLineRT.GetComponent<UILine>();
            uiLineRT.anchoredPosition = Vector2.zero;
            uiLineRT.GetChild(0).GetComponent<RectTransform>().anchoredPosition =
                new Vector2(currentArrow.X * cellSize + (cellSize / 2) - (gridRT.sizeDelta.x / 2), currentArrow.Y * cellSize + (cellSize / 2) - (gridRT.sizeDelta.y / 2));
            uiLines.Add(currentArrow, uiLine);
            List<Vector2> points = new();
            foreach (int i in currentArrow.Indices)
            {
                points.Add(gridItems.Find(gridItem => gridItem.index == i).GetComponent<RectTransform>().anchoredPosition);
            }
            int diff = currentArrow.Indices[1] - currentArrow.Indices[0];
            if (diff == -1)
            {
                currentArrow.Dx = 1;
                uiLineRT.GetChild(0).localEulerAngles = new Vector3(0, 0, -90);
            }
            else if (diff == 1)
            {
                currentArrow.Dx = -1;
                uiLineRT.GetChild(0).localEulerAngles = new Vector3(0, 0, 90);
            }
            else if (diff > 1)
            {
                currentArrow.Dy = -1;
                uiLineRT.GetChild(0).localEulerAngles = new Vector3(0, 0, 180);
            }
            else
            {
                currentArrow.Dy = 1;
                uiLineRT.GetChild(0).localEulerAngles = Vector3.zero;
            }
            uiLine.SetPoints(points);
            currentArrow = null;
        }

        internal void SelectArrowContains(int index)
        {
            selectedArrow = arrows.Find(arrow => arrow.Indices.Contains(index));
            foreach (LevelGenerateGridItem gridItem in gridItems)
            {
                if (selectedArrow.Indices.Contains(gridItem.index))
                    gridItem.img.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            }
        }

        internal void DeselectArrow()
        {
            if (selectedArrow == null)
                return;

            foreach (LevelGenerateGridItem gridItem in gridItems)
            {
                if (selectedArrow.Indices.Contains(gridItem.index))
                    gridItem.img.color = new Color(0.5f, 0, 0, 1f);
            }
            selectedArrow = null;
        }

        public void On_Delete_Btn_Click()
        {
            if (selectedArrow == null)
            {
                Debug.LogWarning("Arrow not selected");
                return;
            }
            arrows.Remove(selectedArrow);
            foreach (LevelGenerateGridItem gridItem in gridItems)
            {
                if (selectedArrow.Indices.Contains(gridItem.index))
                    gridItem.img.color = Color.white;
            }
            if (uiLines.ContainsKey(selectedArrow))
            {
                Destroy(uiLines[selectedArrow].gameObject);
                uiLines.Remove(selectedArrow);
            }
            selectedArrow = null;
        }

        public void On_Reset_Btn_Click()
        {
            foreach (Transform tr in gridRT)
            {
                Destroy(tr.gameObject);
            }
            gridItems.Clear();
            arrows.Clear();
            uiLines.Clear();
            currentArrow = null;
            selectedArrow = null;

            float ratio = ((float)gridSize.x) / gridSize.y;
            if (gridBoundsRT.rect.height * ratio > gridBoundsRT.rect.width)
                gridRT.sizeDelta = new Vector2(gridBoundsRT.rect.width, gridBoundsRT.rect.width / ratio);
            else
                gridRT.sizeDelta = new Vector2(gridBoundsRT.rect.height * ratio, gridBoundsRT.rect.height);

            gridRT.position = gridBoundsRT.position;
            cellSize = gridRT.rect.width / gridSize.x;

            int index = 0;
            for (int y = 0; y < gridSize.y; y++)
            {
                for (int x = 0; x < gridSize.x; x++)
                {
                    RectTransform gridItemRT = Instantiate(gridItemPrefabRT, gridRT);
                    gridItemRT.anchoredPosition = new Vector2(x * cellSize + (cellSize / 2) - (gridRT.sizeDelta.x / 2), y * cellSize + (cellSize / 2) - (gridRT.sizeDelta.y / 2));
                    gridItemRT.sizeDelta = new Vector2(cellSize, cellSize);
                    LevelGenerateGridItem gridItem = gridItemRT.GetComponent<LevelGenerateGridItem>();
                    gridItems.Add(gridItem);
                    gridItem.x = x;
                    gridItem.y = y;
                    gridItem.index = index;
                    index++;
                }
            }
        }

        public void On_Save_Btn_Click()
        {
            if (string.IsNullOrEmpty(fileName))
            {
                Debug.Log("Filename is empty!");
                return;
            }

            if (File.Exists(Application.dataPath + "/GeneratedLevels/" + fileName + ".json"))
            {
                Debug.Log("File Already Exists!");
                return;
            }


            LevelData levelData = new();
            levelData.XSize = gridSize.x;
            levelData.YSize = gridSize.y;
            levelData.Arrows = arrows;
            File.WriteAllText(Application.dataPath + "/GeneratedLevels/" + fileName + ".json", JsonConvert.SerializeObject(levelData));
            On_Reset_Btn_Click();
        }
    }
}
