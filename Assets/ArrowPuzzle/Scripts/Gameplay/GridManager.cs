using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;
using static ArrowPuzzle.GeneralDataManager;
using DG.Tweening;
using System.Linq;
using System.Collections;
using UnityEngine.UI;
using System.Runtime.InteropServices;
// using MoreMountains.NiceVibrations;

namespace ArrowPuzzle
{
    public class GridManager : MonoBehaviour
    {
        internal static GridManager Inst;
        internal Dictionary<int, bool> occupiedDict = new();
        public RectTransform gridRT, gridNoClick;
        public CanvasGroup gridLineCg;
        private Dictionary<int, float> dotYPosPerRow = new();
        private Dictionary<int, List<Image>> gridDots = new();
        [SerializeField] private RectTransform gridLineParent, gridDotsRT;
        internal int xSize, ySize;
        internal float cellSize;
        internal static Color32 gridLine = new(218, 224, 240, 255), gridDot = new(191, 191, 191, 255),
            wrongArrowColor = new(255, 56, 45, 255), correctArrowAnimColor = new Color32(0, 136, 245, 255);
        internal static List<Color32> defaultArrowColors = new()
{
    new Color32(108, 255, 181, 255), // Element 0
    new Color32(111, 168, 255, 255), // Element 1
    new Color32(201, 182, 255, 255), // Element 2
    new Color32(180, 140, 255, 255), // Element 3
    new Color32(255, 158, 122, 255), // Element 4
    new Color32(255, 217, 102, 255), // Element 5
    new Color32(255, 127, 168, 255), // Element 6
    new Color32(94, 230, 255, 255),  // Element 7
    new Color32(77, 255, 210, 255),  // Element 8
    new Color32(182, 255, 106, 255), // Element 9
};
        internal static Color32 defaultArrowColor => defaultArrowColors[UnityEngine.Random.Range(0, defaultArrowColors.Count)];
        internal static bool isDailyLevelGenerated;
        public GameManager.GameType myGameType;

        private void Update()
        {
            RefreshScaleAndPosOfOthers();
            if (gridNoClick != null)
            {
                gridNoClick.position = gridRT.position;
                gridNoClick.localScale = gridRT.localScale;
            }
        }

        private void OnEnable()
        {
            gridDotsRT.gameObject.SetActive(true);
            if (gridNoClick != null)
                gridNoClick.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            gridDotsRT.gameObject.SetActive(false);
            if (gridNoClick != null)
                gridNoClick.gameObject.SetActive(false);
        }

        private void AnimateDots(float time)
        {
            Color32 waveColor = new(0, 0, 0, 150);
            int waveSize = 4;
            float bandHalfWidth = cellSize * waveSize;

            // Flatten every dot into a single list and measure its distance from the grid's
            // center. Anchored (0,0) IS the grid's center (see how anchoredPosition is built
            // elsewhere with "- gridRT.rect.width/2" etc.), so a plain magnitude gives us the
            // radius to drive a radial wave instead of the old per-row Y sweep.
            List<(Image img, float dist)> dotDistances = new();
            foreach (List<Image> imgList in gridDots.Values)
            {
                foreach (Image img in imgList)
                {
                    float dist = ((RectTransform)img.transform).anchoredPosition.magnitude;
                    dotDistances.Add((img, dist));

                    // Force every dot to a clean, fully-visible baseline right before the
                    // wave starts, regardless of whatever scale/color it was left at.
                    img.transform.localScale = Vector3.one;
                    img.color = gridDot;
                }
            }

            if (dotDistances.Count == 0)
                return;

            SoundManager.Inst.Play("DotAnim", false, 0.5f);

            float maxDist = dotDistances.Max(d => d.dist);
            float startValue = -bandHalfWidth;
            // Give the wave a full extra band's worth of travel past the farthest dot.
            // The farthest dots (usually the corners) sit exactly at maxDist, so ending
            // the tween right at maxDist + bandHalfWidth leaves them right on the boundary
            // of the "cleared" check - easy to miss by a hair due to floating-point error.
            // The extra margin guarantees they're comfortably past the trailing edge
            // before time runs out.
            float endValue = maxDist + (bandHalfWidth * 2f);

            DOTween.To(() => startValue, (value) =>
            {
                foreach ((Image img, float dist) in dotDistances)
                {
                    float tailStart = value - bandHalfWidth;
                    float tailEnd = value + bandHalfWidth;

                    // Wave has already swept past this dot -> stays cleared.
                    if (dist <= tailStart)
                    {
                        img.transform.localScale = Vector3.zero;
                        continue;
                    }

                    // Wave hasn't reached this dot yet -> leave it fully visible.
                    if (dist >= tailEnd)
                        continue;

                    // Inside the wave band: a smooth triangular pulse that peaks exactly
                    // at the wavefront (value) and eases back to baseline at both edges
                    // of the band, so there's no harsh pop in or out.
                    float t = (dist - tailStart) / (bandHalfWidth * 2f); // 0 at tailStart .. 1 at tailEnd
                    float pulse = 1f - Mathf.Abs(t - 0.5f) * 2f;         // 0 -> 1 -> 0, peaking at the center
                    pulse = pulse * pulse * (3f - 2f * pulse);           // smoothstep for a softer peak

                    img.transform.localScale = Mathf.Lerp(1f, 2.5f, pulse) * Vector3.one;
                    img.color = Color.Lerp(gridDot, waveColor, pulse);
                }
            }, endValue, time).SetEase(Ease.InOutQuart).OnComplete(() =>
            {
                // Safety net: guarantee every dot ends fully cleared, no matter what.
                foreach ((Image img, float _) in dotDistances)
                    img.transform.localScale = Vector3.zero;
            });
        }

        private IEnumerator LevelComplete(float delay)
        {
        
            GameManager.Inst.winParticleRoot.gameObject.SetActive(true);
            GameManager.Inst.No_Click_Panel_On_Off(true);
            yield return new WaitForSeconds(delay);
            gridRT.DOScale(1, .5f);
            gridRT.DOMove(GameManager.Inst.gridBoundsRT.position, .5f);
            Debug.Log("Level Complete");

            yield return new WaitForSeconds(0.3f);
            AnimateDots(1f);
            yield return new WaitForSeconds(1.4f);
            GameManager.Inst.winParticleRoot.gameObject.SetActive(false);

            GameManager.Inst.No_Click_Panel_On_Off(false);
            if (myGameType == GameManager.GameType.Difficulty)
            {
                Level++;
                LevelToShow++;
                CurrentLevelData.Clear();
                IsGridUsed = false;
                IsGridOn = false;
                IsLevelStarted = false;
            }
            else if (myGameType == GameManager.GameType.Shape)
            {
                ShapeLevel++;
                ShapeLevelToShow++;
                CurrentShapeLevelData.Clear();
                IsShapeGridUsed = false;
                IsShapeGridOn = false;
                IsShapeLevelStarted = false;
            }
            GameManager.Inst.Show_Popup(GameManager.Popups.LevelComplete);
            if (myGameType == GameManager.GameType.Daily)
            {
                yield return new WaitForEndOfFrame();
                DailyChallengeCompleteDate = DateTime.Now;
                GeneralDataManager.Inst.RefreshDailyLevel(true);
            }
        }

        private static IEnumerator OutOfMoves(float delay)
        {
            GameManager.Inst.No_Click_Panel_On_Off(true);
            yield return new WaitForSeconds(delay);
            GameManager.Inst.No_Click_Panel_On_Off(false);
            GameManager.Inst.Show_Popup(GameManager.Popups.OutOfMoves);
        }

        private IEnumerator MakeHammer(GameObject arrowOb, bool isLevelComplete, Vector3 clickPos, List<Image> hammerParticlePoses)
        {
            GameManager.Inst.No_Click_Panel_On_Off(true);
            RectTransform hammerRT = Instantiate(GameManager.Inst.hammerPrefabRT, GameManager.Inst.gamePlay.transform);
            hammerRT.localScale = gridRT.localScale * 0.7f;
            hammerRT.anchoredPosition = new Vector2(GameManager.Inst.canvasRT.rect.width / 2 + 120, 0);
            Vector3 hammerWorldPos = GameManager.Inst.mainCamera.ScreenToWorldPoint(new Vector3(clickPos.x, clickPos.y, 100));
            hammerRT.position = new Vector3(hammerRT.position.x, hammerWorldPos.y, hammerRT.position.z);
            hammerRT.DOMoveX(hammerWorldPos.x, 0.6f);
            SoundManager.Inst.Play("Hammer", false, 1.1f);
            yield return new WaitForSeconds(1.18f);
            SoundManager.Inst.MediumVibrate();

            foreach (Image dotImg in hammerParticlePoses)
            {
                Transform hammerSmokeTR = Instantiate(GameManager.Inst.hammerParticlePrefabTR, dotImg.transform.position, Quaternion.identity, GameManager.Inst.gamePlay.transform);
                hammerSmokeTR.localScale *= gridRT.localScale.x * cellSize;
                dotImg.transform.SetParent(gridDotsRT);
                dotImg.transform.localScale = Vector3.one;
                SetDot(dotImg, gridDot);
                Destroy(hammerSmokeTR.gameObject, 1f);
            }
            Destroy(arrowOb);
            yield return new WaitForSeconds(0.42f);
            Destroy(hammerRT.gameObject);
            if (!isLevelComplete && Moves > 0)
                GameManager.Inst.No_Click_Panel_On_Off(false);
        }

        private void SetDot(Image img, Color color)
        {
            if (!img.gameObject.activeSelf)
                img.gameObject.SetActive(true);
            img.enabled = true;
            img.color = color;
            img.raycastTarget = false;
        }

        private List<Vector2> GenerateRoundedPath(
             List<Vector2> points,
             float radius = 10f,
             int cornerSegments = 2)
        {
            List<Vector2> result = new List<Vector2>();

            if (points == null || points.Count < 2)
                return points;

            result.Add(points[0]);

            for (int i = 1; i < points.Count - 1; i++)
            {
                Vector2 prev = points[i - 1];
                Vector2 current = points[i];
                Vector2 next = points[i + 1];

                Vector2 dirA = (current - prev).normalized;
                Vector2 dirB = (next - current).normalized;

                if (Vector2.Dot(dirA, dirB) > 0.999f)
                {
                    result.Add(current);
                    continue;
                }

                float angle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(-dirA, dirB), -1f, 1f));
                float tangentLength = radius / Mathf.Tan(angle / 2f);

                float lengthA = Vector2.Distance(prev, current);
                float lengthB = Vector2.Distance(current, next);

                tangentLength = Mathf.Min(tangentLength, lengthA * 0.5f, lengthB * 0.5f);

                Vector2 tangentPointA = current - dirA * tangentLength;
                Vector2 tangentPointB = current + dirB * tangentLength;

                result.Add(tangentPointA);

                Vector2 bisector = (-dirA + dirB).normalized;

                float centerDistance = radius / Mathf.Sin(angle / 2f);
                Vector2 center = current + bisector * centerDistance;

                float startAngle = Mathf.Atan2(tangentPointA.y - center.y, tangentPointA.x - center.x);
                float endAngle = Mathf.Atan2(tangentPointB.y - center.y, tangentPointB.x - center.x);

                float deltaAngle = Mathf.DeltaAngle(startAngle * Mathf.Rad2Deg, endAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;

                for (int j = 1; j <= cornerSegments; j++)
                {
                    float t = j / (float)(cornerSegments + 1);
                    float angleStep = startAngle + deltaAngle * t;

                    Vector2 arcPoint = center + new Vector2(Mathf.Cos(angleStep), Mathf.Sin(angleStep)) * radius;
                    result.Add(arcPoint);
                }

                result.Add(tangentPointB);
            }

            result.Add(points[points.Count - 1]);

            return result;
        }

        internal void GenerateLevel()
        {
            bool canClear = (myGameType == GameManager.GameType.Daily && !isDailyLevelGenerated) || (myGameType is GameManager.GameType.Difficulty or GameManager.GameType.Shape);
            if (canClear)
            {
                foreach (Transform tr in gridRT)
                    Destroy(tr.gameObject);
            }

            gridRT.DOKill();
            gridRT.localScale = Vector3.one;
            foreach (Transform tr in gridDotsRT)
                Destroy(tr.gameObject);
            foreach (Transform tr in gridLineParent)
                Destroy(tr.gameObject);
            gridLineParent.gameObject.SetActive(false);
            gridLineCg.DOKill();
            gridLineCg.alpha = 0;
            GameManager.Inst.gamePlay.isGridUsed = false;
            GameManager.Inst.gamePlay.isGridOn = false;
            GameManager.Inst.SetCoinBgTheme();
            LevelData levelData;
            if (myGameType == GameManager.GameType.Difficulty)
            {
                levelData = JsonConvert.DeserializeObject<LevelData>(Resources.Load<TextAsset>("Levels/Level_" + Level).text);
                GameManager.Inst.difficultyArrowCount = levelData.Arrows.Count;
            }
            else if (myGameType == GameManager.GameType.Shape)
            {
                levelData = JsonConvert.DeserializeObject<LevelData>(Resources.Load<TextAsset>("ShapedLevels/ShapedLevels_" + ShapeLevel).text);
                GameManager.Inst.difficultyArrowCount = levelData.Arrows.Count;
            }
            else
            {
                levelData = JsonConvert.DeserializeObject<LevelData>(Resources.Load<TextAsset>("DailyLevels/DailyLevels_" + DailyLevel).text);
            }
            float ratio = ((float)levelData.XSize) / levelData.YSize;
            if (GameManager.Inst.gridBoundsRT.rect.height * ratio > GameManager.Inst.gridBoundsRT.rect.width)
                gridRT.sizeDelta = new Vector2(GameManager.Inst.gridBoundsRT.rect.width, GameManager.Inst.gridBoundsRT.rect.width / ratio);
            else
                gridRT.sizeDelta = new Vector2(GameManager.Inst.gridBoundsRT.rect.height * ratio, GameManager.Inst.gridBoundsRT.rect.height);

            gridRT.position = GameManager.Inst.gridBoundsRT.position;
            cellSize = gridRT.rect.width / levelData.XSize;
            if (cellSize > 100)
            {
                gridRT.sizeDelta = new Vector2(gridRT.sizeDelta.x * (100 / cellSize), gridRT.sizeDelta.y * (100 / cellSize));
                cellSize = gridRT.rect.width / levelData.XSize;
            }
            if (gridNoClick != null)
                gridNoClick.sizeDelta = gridRT.sizeDelta + new Vector2(100, 100);

            List<Tuple<int, int>> xyList = new();
            if (canClear)
            {
                occupiedDict.Clear();
                dotYPosPerRow.Clear();
                gridDots.Clear();
            }
            else
            {
                foreach (int key in gridDots.Keys)
                {
                    gridDots[key].RemoveAll(value => value.transform.parent == gridDotsRT);
                }
            }
            xSize = levelData.XSize;
            ySize = levelData.YSize;
            int count = -1;
            for (int y = levelData.YSize - 1; y >= 0; y--)
            {
                for (int x = 0; x < levelData.XSize; x++)
                {
                    count++;
                    xyList.Add(new(x, y));
                    if (canClear)
                        occupiedDict.Add(count, false);
                }
            }

            bool isOldLevel = CurrentLevelData.Count > 0 && myGameType == GameManager.GameType.Difficulty;
            bool isOldShapedLevel = CurrentShapeLevelData.Count > 0 && myGameType == GameManager.GameType.Shape;

            if (isOldLevel)
            {
                GameManager.Inst.gamePlay.isGridUsed = IsGridUsed;
                GameManager.Inst.gamePlay.isGridOn = IsGridOn;
            }
            else if (isOldShapedLevel)
            {
                GameManager.Inst.gamePlay.isGridUsed = IsShapeGridUsed;
                GameManager.Inst.gamePlay.isGridOn = IsShapeGridOn;
            }
            else
            {
                if (myGameType == GameManager.GameType.Difficulty)
                    Moves = levelData.Arrows.Count + (LevelToShow > 10 ? 3 : 10);
                else if (myGameType == GameManager.GameType.Shape)
                    Moves = levelData.Arrows.Count + (ShapeLevelToShow > 10 ? 3 : 10);
                else
                    Moves = levelData.Arrows.Count + 3;
            }


            GameManager.Inst.gamePlay.RefreshCoinOrAdForPower();
            Image gridDot;

            if (!canClear)
            {
                foreach (Transform child in transform)
                {
                    ArrowController arrow = child.GetComponent<ArrowController>();
                    if (arrow.isSetAsWrong)
                    {
                        arrow.isSetAsWrong = false;
                        arrow.RefreshForColor();
                    }
                }
            }

            foreach (Arrow arrowData in levelData.Arrows)
            {
                if ((isOldLevel && CurrentLevelData.ContainsKey(arrowData.Indices[0])) || (isOldShapedLevel && CurrentShapeLevelData.ContainsKey(arrowData.Indices[0])) || (!isOldLevel && !isOldShapedLevel && (!occupiedDict.ContainsKey(arrowData.Indices[0]) || !occupiedDict[arrowData.Indices[0]])))
                {
                    ArrowController arrow = Instantiate(GameManager.Inst.arrowPrefab, transform);
                    RectTransform arrowRt = arrow.GetComponent<RectTransform>();
                    arrowRt.anchoredPosition = new Vector2(xyList[arrowData.Indices[0]].Item1 * cellSize + (cellSize / 2) - (gridRT.rect.width / 2), -xyList[arrowData.Indices[0]].Item2 * cellSize - (cellSize / 2) + (gridRT.rect.height / 2));
                    arrowRt.sizeDelta = new(cellSize, cellSize);
                    arrow.uiLine.thickness = cellSize * 0.11f;
                    arrow.arrowRT.sizeDelta = Vector2.one * cellSize * 0.7f;
                    if (isOldLevel)
                    {
                        if (CurrentLevelData[arrowData.Indices[0]] == -1)
                            arrow.isSetAsWrong = true;
                    }
                    else if (isOldShapedLevel)
                    {
                        if (CurrentShapeLevelData[arrowData.Indices[0]] == -1)
                            arrow.isSetAsWrong = true;
                    }
                    else
                    {
                        if (myGameType == GameManager.GameType.Difficulty)
                            CurrentLevelData.Add(arrowData.Indices[0], 0);
                        else if (myGameType == GameManager.GameType.Shape)
                            CurrentShapeLevelData.Add(arrowData.Indices[0], 0);
                    }
                    arrow.SetThis(arrowData);

                    List<Vector2> points = new();
                    foreach (int index in arrowData.Indices)
                    {
                        occupiedDict[index] = true;
                        RectTransform clickableRT = Instantiate(GameManager.Inst.arrowClickablePrefab, transform);
                        clickableRT.sizeDelta = new Vector2(cellSize * 2, cellSize * 2);
                        clickableRT.anchoredPosition = new Vector2(xyList[index].Item1 * cellSize + (cellSize / 2) - (gridRT.rect.width / 2), -xyList[index].Item2 * cellSize - (cellSize / 2) + (gridRT.rect.height / 2));
                        if (!dotYPosPerRow.ContainsKey(xyList[index].Item2))
                            dotYPosPerRow.Add(xyList[index].Item2, clickableRT.anchoredPosition.y);
                        clickableRT.SetParent(arrow.transform);
                        points.Add(clickableRT.anchoredPosition);
                        gridDot = clickableRT.GetComponent<Image>();
                        arrow.clickableImages.Add(gridDot);
                        if (gridDots.ContainsKey(xyList[index].Item2))
                            gridDots[xyList[index].Item2].Add(gridDot);
                        else
                            gridDots.Add(xyList[index].Item2, new() { gridDot });
                    }

                    arrow.uiLine.SetPoints(GenerateRoundedPath(points, cellSize * 0.2f));
                }

                if ((isOldLevel && !CurrentLevelData.ContainsKey(arrowData.Indices[0])) || (isOldShapedLevel && !CurrentShapeLevelData.ContainsKey(arrowData.Indices[0])))
                {
                    foreach (int index in arrowData.Indices)
                    {
                        RectTransform clickableRT = Instantiate(GameManager.Inst.arrowClickablePrefab, gridDotsRT);
                        clickableRT.sizeDelta = new Vector2(cellSize * 2, cellSize * 2);
                        clickableRT.anchoredPosition = new Vector2(xyList[index].Item1 * cellSize + (cellSize / 2) - (gridRT.rect.width / 2), -xyList[index].Item2 * cellSize - (cellSize / 2) + (gridRT.rect.height / 2));
                        if (!dotYPosPerRow.ContainsKey(xyList[index].Item2))
                            dotYPosPerRow.Add(xyList[index].Item2, clickableRT.anchoredPosition.y);
                        gridDot = clickableRT.GetComponent<Image>();
                        SetDot(gridDot, GridManager.gridDot);
                        if (gridDots.ContainsKey(xyList[index].Item2))
                            gridDots[xyList[index].Item2].Add(gridDot);
                        else
                            gridDots.Add(xyList[index].Item2, new() { gridDot });
                    }
                }
            }

            if (myGameType == GameManager.GameType.Daily)
            {
                isDailyLevelGenerated = true;
            }

            if (!AdsManager.IsBannerAdAvailable && GameManager.activeScreen != GameManager.Screens.Launch)
                AdsManager.Inst.RequestBannerAd();
        }

        internal ArrowController GetArrowForPower(bool forHint)
        {
            foreach (Transform tr in gridRT)
            {
                ArrowController arrow = tr.GetComponent<ArrowController>();
                if (arrow.isAnim || (arrow.isUsedAsHint && forHint))
                    continue;
                if (CanMoveOut(arrow, out float moveDistance))
                    return arrow;
            }
            return null;
        }

        internal bool CanMoveOut(ArrowController arrowController, out float moveDistance)
        {
            int dir = GetNormalDirection(arrowController.arrowData.Dx, arrowController.arrowData.Dy);
            int min, max, step;
            switch (dir)
            {
                case 0:
                    step = xSize;
                    min = 0;
                    max = occupiedDict.Count - 1;
                    break;
                case 1:
                    step = 1;
                    min = arrowController.arrowData.Y * xSize;
                    max = min + xSize - 1;
                    break;
                case 2:
                    step = -xSize;
                    min = 0;
                    max = occupiedDict.Count - 1;
                    break;
                default:
                    step = -1;
                    min = arrowController.arrowData.Y * xSize;
                    max = min + xSize - 1;
                    break;
            }
            ;
            int curIndex = arrowController.arrowData.Indices[0];

        CheckAgain:
            curIndex += step;
            if (curIndex < min || curIndex > max)
            {
                moveDistance = 100 * cellSize;
                return true;
            }
            else
            {
                if (occupiedDict[curIndex])
                {
                    int dis = Mathf.Abs(arrowController.arrowData.Indices[0] - curIndex);
                    if (dir is 0 or 2)
                        dis /= xSize;
                    moveDistance = dis * cellSize - cellSize * 0.15f;
                    return false;
                }
                else goto CheckAgain;
            }
        }

        internal void RefreshScaleAndPosOfOthers()
        {
            gridLineParent.position = gridDotsRT.position = GameManager.Inst.particleParentRT.position = gridRT.position;
            gridLineParent.localScale = gridDotsRT.localScale = gridRT.localScale;
        }

        internal void ToggleGridLines()
        {
            if (gridLineParent.childCount == 0)
            {
                GameManager.Inst.gamePlay.isGridUsed = GameManager.Inst.gamePlay.isGridOn = true;
                if (GameManager.gameType == GameManager.GameType.Difficulty)
                    IsGridUsed = IsGridOn = true;
                else if (GameManager.gameType == GameManager.GameType.Shape)
                    IsShapeGridUsed = IsShapeGridOn = true;

                foreach (Transform tr in gridRT)
                {
                    ArrowController arrow = tr.GetComponent<ArrowController>();
                    if (!occupiedDict[arrow.arrowData.Indices[0]])
                        continue;

                    RectTransform lineRt = Instantiate(GameManager.Inst.gridLinePrefab, arrow.transform);
                    lineRt.rotation = arrow.arrowRT.rotation;
                    lineRt.anchoredPosition = Vector2.zero;
                    lineRt.sizeDelta = new Vector2(cellSize * 0.17f, lineRt.sizeDelta.y);
                    arrow.gridLineImg = lineRt.GetComponent<Image>();
                    arrow.gridLineImg.color = gridLine;
                    lineRt.SetParent(gridLineParent);
                }
                gridLineParent.gameObject.SetActive(true);
                gridLineCg.DOFade(1, 0.5f);
            }
            else
            {
                gridLineCg.DOKill();
                if (GameManager.Inst.gamePlay.isGridOn)
                {
                    GameManager.Inst.gamePlay.isGridOn = false;
                    if (myGameType == GameManager.GameType.Difficulty)
                        IsGridOn = false;
                    else if (myGameType == GameManager.GameType.Shape)
                        IsShapeGridOn = false;
                    gridLineCg.DOFade(0, 0.5f).OnComplete(() => { gridLineParent.gameObject.SetActive(false); });
                }
                else
                {
                    GameManager.Inst.gamePlay.isGridOn = true;
                    if (myGameType == GameManager.GameType.Difficulty)
                        IsGridOn = true;
                    else if (myGameType == GameManager.GameType.Shape)
                        IsShapeGridOn = true;
                    gridLineParent.gameObject.SetActive(true);
                    gridLineCg.DOFade(1, 0.5f);
                }
            }
            GameManager.Inst.gamePlay.SetEyeToggle(GameManager.Inst.gamePlay.isGridOn);
        }

        internal void TurnOffGridLines()
        {
            gridLineParent.gameObject.SetActive(false);
            GameManager.Inst.gamePlay.SetEyeToggle(false);
        }

        internal void OnArrowClick(ArrowController arrowController, bool isHammerPower, bool isMagicWandPower, [Optional] Vector3 clickPos)
        {
            if (arrowController.isAnim)
                return;

            GameManager.Inst.gamePlay.RestartHintInvoke();
            arrowController.isAnim = true;
            LineMover lineMover = arrowController.gameObject.AddComponent<LineMover>();

            if (CanMoveOut(arrowController, out float moveDistance) || isHammerPower)
            {
                foreach (int index in arrowController.arrowData.Indices)
                    occupiedDict[index] = false;

                if (myGameType == GameManager.GameType.Difficulty)
                {
                    CurrentLevelData.Remove(arrowController.arrowData.Indices[0]);
                    IsLevelStarted = true;
                }
                else if (myGameType == GameManager.GameType.Shape)
                {
                    CurrentShapeLevelData.Remove(arrowController.arrowData.Indices[0]);
                    IsShapeLevelStarted = true;
                }

                if (arrowController.gridLineImg != null)
                    arrowController.gridLineImg.DOFade(0, 0.5f);

                if (arrowController.isUsedAsHint && arrowController.TryGetComponent(out HintAnim hintAnim))
                    Destroy(hintAnim);

                List<Image> hammerParticlePoses = new();
                int dotAnimIndex = 0;
                int dotCount = arrowController.clickableImages.Count;
                foreach (Image dotImg in arrowController.clickableImages)
                {
                    hammerParticlePoses.Add(dotImg);
                    if (!isHammerPower)
                    {
                        dotImg.transform.SetParent(gridDotsRT);
                        SetDot(dotImg, gridDot);

                        // Pulse the dot: it stays at its normal scale (1), then right when
                        // its turn comes it bumps up to 2x and eases back down to 1 — a
                        // little "thump" per dot instead of a grow-from-nothing pop.
                        // Reversed: the LAST dot pulses first (delay 0), the FIRST dot pulses last.
                        dotImg.transform.localScale = Vector3.one;
                        Sequence dotPulse = DOTween.Sequence();
                        dotPulse.SetDelay((dotCount - 1 - dotAnimIndex) * 0.03f);
                        dotPulse.Append(dotImg.transform.DOScale(Vector3.one * 1.5f, 0.25f).SetEase(Ease.OutQuad));
                        dotPulse.Append(dotImg.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack));
                        dotAnimIndex++;
                    }
                }
                if (!isHammerPower)
                    Canvas.ForceUpdateCanvases();

                bool isLevelComplete = !occupiedDict.Values.Any((value) => value);
                if (!isMagicWandPower)
                    DeductMove(!isLevelComplete, isHammerPower ? 1.8f : 0.5f);

                if (isLevelComplete)
                    GameManager.Inst.StartCoroutine(LevelComplete(isHammerPower ? 1.1f : 0.2f));

                if (isHammerPower)
                {
                    GameManager.Inst.gamePlay.HammerConfirmSetActive(false);
                    GameManager.Inst.StartCoroutine(MakeHammer(arrowController.gameObject, isLevelComplete, clickPos, hammerParticlePoses));
                }
                else
                {
                    DOTween.To(() => 0f, (value) => { lineMover.movedDistance = value; }, moveDistance, (moveDistance / cellSize) * 0.03f).SetEase(Ease.Linear).OnComplete(() =>
                    {
                        Destroy(arrowController.gameObject);
                    });
                    if (!isMagicWandPower)
                        SoundManager.Inst.Play("ArrowSlide");
                    arrowController.PlayColorAnimOnRelease();
                }
            }
            else
            {
                if (Moves <= 1 && !arrowController.isSetAsWrong)
                    GameManager.Inst.StartCoroutine(OutOfMoves((moveDistance / cellSize) * 0.03f * 2));
                SoundManager.Inst.Play("Wrong", false, Mathf.Max((moveDistance / cellSize) * 0.03f - 0.1f, 0));

                DOTween.To(() => 0f, (value) => { lineMover.movedDistance = value; }, moveDistance, (moveDistance / cellSize) * 0.03f).SetEase(Ease.Linear).OnComplete(() =>
                {
                    if (!arrowController.isSetAsWrong)
                    {
                        arrowController.isSetAsWrong = true;
                        Moves--;
                        arrowController.RefreshForColor();
                        if (myGameType == GameManager.GameType.Difficulty)
                        {
                            CurrentLevelData[arrowController.arrowData.Indices[0]] = -1;
                            IsLevelStarted = true;
                        }
                        else if (myGameType == GameManager.GameType.Shape)
                        {
                            CurrentShapeLevelData[arrowController.arrowData.Indices[0]] = -1;
                            IsShapeLevelStarted = true;
                        }
                    }
                    GameManager.Inst.gamePlay.PlayGridIconAnim();

                    SoundManager.Inst.MediumVibrate();
                    arrowController.arrowRT.anchoredPosition = new Vector2(arrowController.arrowData.Dx * (moveDistance + (cellSize * 0.15f)), arrowController.arrowData.Dy * (moveDistance + (cellSize * 0.15f)));
                    GameManager.Inst.gamePlay.ShowCollideParticle(arrowController.arrowRT.position);
                    DOTween.To(() => moveDistance, (value) => { lineMover.movedDistance = value; }, 0f, (moveDistance / cellSize) * 0.03f).SetEase(Ease.Linear).OnComplete(() =>
                    {
                        Destroy(lineMover);
                        arrowController.isAnim = false;
                    });
                });
            }
        }

        internal void DestroyAllHints()
        {
            foreach (Transform tr in gridRT)
            {
                ArrowController arrow = tr.GetComponent<ArrowController>();
                if (arrow.isUsedAsHint && arrow.TryGetComponent(out HintAnim hintAnim))
                {
                    arrow.isUsedAsHint = false;
                    DestroyImmediate(hintAnim);
                    arrow.RefreshForColor();
                }
            }
        }

        internal void MoveGridToCenterAndResetScale()
        {
            gridRT.DOKill();
            gridRT.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            gridRT.DOMove(GameManager.Inst.gridBoundsRT.position, 1f);
            gridRT.DOScale(1f, 1f).OnComplete(() =>
            {
                if (GameManager.Inst.gamePlay.isGridOn)
                {
                    GridManager.Inst.gridLineCg.DOKill();
                    GridManager.Inst.gridLineCg.alpha = 0;
                    GameManager.Inst.gamePlay.isGridOn = false;
                    ToggleGridLines();
                }
            });
        }

        internal IEnumerator FocusOnHintUse(ArrowController arrow)
        {
            GameManager.Inst.No_Click_Panel_On_Off(true);
            float time = 0;
            Vector3 scale = Vector3.one * 1.5f;
            while (time < 0.5f)
            {
                gridRT.localScale = Vector3.Lerp(gridRT.localScale, scale, time * 2);
                gridRT.position = Vector3.Lerp(gridRT.position, gridRT.position + (GameManager.Inst.gridBoundsRT.position - gridRT.position) + (gridRT.position - arrow.transform.position), time * 2);
                time += Time.deltaTime;
                yield return null;
            }
            GameManager.Inst.No_Click_Panel_On_Off(false);
        }

        internal static void DeductMove(bool canShowGameOver, float delay)
        {
            Moves--;
            if (Moves <= 0 && canShowGameOver)
                GameManager.Inst.StartCoroutine(OutOfMoves(delay));
        }

        internal int GetNormalDirection(int Dx, int Dy)
        {
            if (Dx > 0) return 1;
            else if (Dx < 0) return 3;
            else if (Dy > 0) return 0;
            else return 2;
        }
    }
}