using System.Collections;
using UnityEngine;

namespace ArrowPuzzle
{
    public class RestartGamePopUp : MonoBehaviour
    {
        public void On_Close_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;
            GameManager.Inst.HidePopUp(gameObject);
        }

        public void On_Restart_Btn_Click()
        {
            if (Input.touchCount > 1)
                return;

            AdsManager.Inst.ShowInterstitialAd(() => { GameManager.Inst.StartCoroutine(Restart()); });
        }

        private IEnumerator Restart()
        {
            GamePlayController.OnGameRestart();
            if (GameManager.gameType == GameManager.GameType.Difficulty)
                GeneralDataManager.CurrentLevelData.Clear();
            else if (GameManager.gameType == GameManager.GameType.Shape)
                GeneralDataManager.CurrentShapeLevelData.Clear();

            if (GeneralDataManager.Life == 0)
            {
                if (GameManager.activeScreen == GameManager.Screens.Home)
                    GameManager.Inst.homeScreen.OnEnable();
                else
                    GameManager.Inst.Show_Screen(GameManager.Screens.Home);
                yield return new WaitForEndOfFrame();
                GameManager.Inst.HidePopUp(gameObject);
                FindAnyObjectByType<MenuPopUp>()?.On_Close_Btn_Click();
                GameManager.Inst.homeScreen.On_Life_Btn_Click();
            }
            else
            {
                if (GameManager.activeScreen == GameManager.Screens.Home && GameManager.gameType == GameManager.GameType.Difficulty)
                    GameManager.Inst.homeScreen.OnEnable();
                else if (GameManager.activeScreen == GameManager.Screens.GamePlay)
                    GridManager.Inst.GenerateLevel();
                yield return new WaitForEndOfFrame();

                GameManager.Inst.HidePopUp(gameObject);
                if (GameManager.activeScreen == GameManager.Screens.Home)
                {
                    if (GameManager.gameType == GameManager.GameType.Difficulty)
                        GameManager.Inst.homeScreen.Play_Callback();
                    else if (GameManager.gameType == GameManager.GameType.Shape)
                        GameManager.Inst.homeScreen.ShapePlay_Callback();
                }
                else
                {
                    FindAnyObjectByType<MenuPopUp>()?.On_Close_Btn_Click();
                    GridManager.Inst.MoveGridToCenterAndResetScale();
                }
            }
        }
    }
}