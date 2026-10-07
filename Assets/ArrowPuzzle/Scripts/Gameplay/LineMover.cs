using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowPuzzle
{
    public class LineMover : MonoBehaviour
    {
        internal float totalDis = 0, movedDistance;
        private ArrowController arrowController;
        private List<Tuple<Vector2, float>> posWithDis = new();
        private List<Vector2> animPoints = new();

        private void Awake()
        {
            arrowController = GetComponent<ArrowController>();
            posWithDis.Add(new(arrowController.uiLine.LinePoints[0], 0));
            for (int i = 0; i < arrowController.uiLine.LinePoints.Count - 1; i++)
            {
                totalDis += Vector2.Distance(arrowController.uiLine.LinePoints[i], arrowController.uiLine.LinePoints[i + 1]);
                posWithDis.Add(new(arrowController.uiLine.LinePoints[i + 1], totalDis));
            }
            animPoints = new(arrowController.uiLine.LinePoints);
        }

        private void Update()
        {
            float currentDis = totalDis - movedDistance;
            bool isLastSetted = false;
            Vector2 lastPos = Vector2.zero;
            Vector2 startDir = (posWithDis[0].Item1 - posWithDis[1].Item1).normalized;
            animPoints[0] = posWithDis[0].Item1 + (startDir * movedDistance);
            for (int i = 1; i < animPoints.Count; i++)
            {
                if (currentDis < posWithDis[i].Item2)
                {
                    if (isLastSetted)
                    {
                        animPoints[i] = lastPos;
                    }
                    else
                    {
                        isLastSetted = true;
                        float diff = posWithDis[i].Item2 - currentDis;
                        Vector2 dir = (posWithDis[i].Item1 - posWithDis[i - 1].Item1).normalized;
                        float subDiff = (posWithDis[i].Item2 - posWithDis[i - 1].Item2) - diff;
                        Vector2 finalPos = posWithDis[i - 1].Item1 + (dir * subDiff);
                        lastPos = finalPos;
                        animPoints[i] = finalPos;
                    }
                }
                else
                {
                    animPoints[i] = posWithDis[i].Item1;
                }
            }
            arrowController.uiLine.SetPoints(animPoints);
            arrowController.arrowRT.anchoredPosition = startDir * movedDistance;
        }

        private void OnDestroy()
        {
            if (arrowController != null)
            {
                for (int i = 0; i < animPoints.Count; i++)
                    animPoints[i] = posWithDis[i].Item1;

                arrowController.uiLine.SetPoints(animPoints);
                arrowController.arrowRT.anchoredPosition = Vector2.zero; ;
            }
        }
    }
}