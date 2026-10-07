using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TheVayuputra.Core;


namespace ArrowPuzzle
{
    public class GeneralDataManager : MonoBehaviour
    {
        internal static GeneralDataManager Inst;
        internal static bool IsQuittingGame;
        internal static string androidShareLink = "https://play.google.com/store/apps/details?id=",
                                iPhoneShareLink = "";

        internal const int TotalDailyLevels = 300, TotalNormalLevels = 1000, TotalShapeLevels = 372;
        internal static Dictionary<int, int> CurrentLevelData = new();
        internal static Dictionary<int, int> CurrentShapeLevelData = new();
        private static int dailyMoves;
        internal static DateTime NewLifeAddTime;

        private const string SAVE_PREFIX = "ArrowGame_";

        public static ObservableValue<bool> IsDayTheme = new ObservableValue<bool>(false);
        private static bool SavedTheme
        {
            get => PlayerPrefs.GetInt($"{SAVE_PREFIX}IsDayTheme", 0) == 1;
            set
            {
                PlayerPrefs.SetInt($"{SAVE_PREFIX}IsDayTheme", value ? 1 : 0);
            }
        }
        
        private void Awake()
        {
            Inst = this;
            IsDayTheme.AddListener(v => SavedTheme = v, false);
            IsDayTheme.Value = SavedTheme;
            if (!PlayerPrefs.HasKey(nameof(RateUsShowedDate)))
            {
                RateUsShowedDate = DailyChallengeCompleteDate = DailyLevelChangeDate = DateTime.Now.AddDays(-1);
                NewLifeAddTime = DateTime.Now;
            }
            else
            {
                CurrentLevelData = JsonConvert.DeserializeObject<Dictionary<int, int>>(PlayerPrefs.GetString(nameof(CurrentLevelData)));
                CurrentShapeLevelData = JsonConvert.DeserializeObject<Dictionary<int, int>>(PlayerPrefs.GetString(nameof(CurrentShapeLevelData)));
                if (CurrentLevelData == null) CurrentLevelData = new();
                if (CurrentShapeLevelData == null) CurrentShapeLevelData = new();
                NewLifeAddTime = new(long.Parse(PlayerPrefs.GetString(nameof(NewLifeAddTime))));

                if (!IsOutOfMovesClosed)
                {
                    GameManager.gameType = (GameManager.GameType)PlayerPrefs.GetInt("GameType", 0);
                    IsOutOfMovesClosed = true;
                    GamePlayController.OnGameRestart();
                    GameManager.gameType = GameManager.GameType.None;
                }
            }
        }

        private void Start()
        {
            androidShareLink = "https://play.google.com/store/apps/details?id=" + Application.identifier;
        }

        internal static int Level
        {
            get { return PlayerPrefs.GetInt(nameof(Level), 1); }
            set
            {
                if (value > TotalNormalLevels)
                    value = 400;

                PlayerPrefs.SetInt(nameof(Level), value);
            }
        }

        internal static int LevelToShow
        {
            get { return PlayerPrefs.GetInt(nameof(LevelToShow), 1); }
            set { PlayerPrefs.SetInt(nameof(LevelToShow), value); }
        }

        internal static int ShapeLevel
        {
            get { return PlayerPrefs.GetInt(nameof(ShapeLevel), 1); }
            set
            {
                if (value > TotalShapeLevels)
                    value = 50;

                PlayerPrefs.SetInt(nameof(ShapeLevel), value);
            }
        }

        internal static int ShapeLevelToShow
        {
            get { return PlayerPrefs.GetInt(nameof(ShapeLevelToShow), 1); }
            set { PlayerPrefs.SetInt(nameof(ShapeLevelToShow), value); }
        }

        internal static int DailyLevel
        {
            get { return PlayerPrefs.GetInt(nameof(DailyLevel), 0); }
            set
            {
                if (value > TotalDailyLevels)
                    value = 200;

                PlayerPrefs.SetInt(nameof(DailyLevel), value);
            }
        }

        internal static int Moves
        {
            get
            {
                return GameManager.gameType == GameManager.GameType.Difficulty ? PlayerPrefs.GetInt(nameof(Moves), 0) :
                    GameManager.gameType == GameManager.GameType.Shape ? PlayerPrefs.GetInt("ShapeMoves", 0) :
                    dailyMoves;
            }
            set
            {
                if (GameManager.gameType == GameManager.GameType.Difficulty)
                    PlayerPrefs.SetInt(nameof(Moves), Mathf.Max(0, value));
                else if (GameManager.gameType == GameManager.GameType.Shape)
                    PlayerPrefs.SetInt("ShapeMoves", Mathf.Max(0, value));
                else
                    dailyMoves = Mathf.Max(0, value);
                GameManager.Inst.gamePlay.RefreshMoves();
            }
        }

        internal static int Life
        {
            get { return PlayerPrefs.GetInt(nameof(Life), 5); }
            set
            {
                PlayerPrefs.SetInt(nameof(Life), Mathf.Clamp(value, 0, 5));
                GameManager.Inst.homeScreen.RefreshLifeText();
            }
        }

        internal static int Coins
        {
            get { return PlayerPrefs.GetInt(nameof(Coins), 50); }
            set
            {
                PlayerPrefs.SetInt(nameof(Coins), value);
                GameManager.Inst.gamePlay.RefreshCoinOrAdForPower();
            }
        }

        internal static int DailyCompleteReward
        {
            get { return PlayerPrefs.GetInt(nameof(DailyCompleteReward), 100); }
            set { PlayerPrefs.SetInt(nameof(DailyCompleteReward), value); }
        }

        internal static int TutorialIndex
        {
            get { return PlayerPrefs.GetInt(nameof(TutorialIndex), 0); }
            set { PlayerPrefs.SetInt(nameof(TutorialIndex), value); }
        }

        internal static bool UserAlreadyGiveRating
        {
            get => PlayerPrefs.GetInt(nameof(UserAlreadyGiveRating), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(UserAlreadyGiveRating), value ? 1 : 0);
        }

        internal static bool PurchaseAdsRemove
        {
            get => PlayerPrefs.GetInt(nameof(PurchaseAdsRemove), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(PurchaseAdsRemove), value ? 1 : 0);
        }

        internal static bool IsOutOfMovesClosed
        {
            get => PlayerPrefs.GetInt(nameof(IsOutOfMovesClosed), 1) == 1;
            set => PlayerPrefs.SetInt(nameof(IsOutOfMovesClosed), value ? 1 : 0);
        }

        internal static bool IsGridUsed
        {
            get => PlayerPrefs.GetInt(nameof(IsGridUsed), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsGridUsed), value ? 1 : 0);
        }

        internal static bool IsShapeGridUsed
        {
            get => PlayerPrefs.GetInt(nameof(IsShapeGridUsed), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsShapeGridUsed), value ? 1 : 0);
        }

        internal static bool IsGridOn
        {
            get => PlayerPrefs.GetInt(nameof(IsGridOn), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsGridOn), value ? 1 : 0);
        }

        internal static bool IsShapeGridOn
        {
            get => PlayerPrefs.GetInt(nameof(IsShapeGridOn), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsShapeGridOn), value ? 1 : 0);
        }

        internal static bool IsLevelStarted
        {
            get => PlayerPrefs.GetInt(nameof(IsLevelStarted), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsLevelStarted), value ? 1 : 0);
        }

        internal static bool IsShapeLevelStarted
        {
            get => PlayerPrefs.GetInt(nameof(IsShapeLevelStarted), 0) == 1;
            set => PlayerPrefs.SetInt(nameof(IsShapeLevelStarted), value ? 1 : 0);
        }

        internal static string ShopSaveData
        {
            get { return PlayerPrefs.GetString(nameof(ShopSaveData), ""); }
            set { PlayerPrefs.SetString(nameof(ShopSaveData), value); }
        }

        internal static DateTime RateUsShowedDate
        {
            get { return new(long.Parse(PlayerPrefs.GetString(nameof(RateUsShowedDate)))); }
            set { PlayerPrefs.SetString(nameof(RateUsShowedDate), value.Ticks.ToString()); }
        }

        internal static DateTime DailyLevelChangeDate
        {
            get { return new(long.Parse(PlayerPrefs.GetString(nameof(DailyLevelChangeDate)))); }
            set { PlayerPrefs.SetString(nameof(DailyLevelChangeDate), value.Ticks.ToString()); }
        }

        internal static DateTime DailyChallengeCompleteDate
        {
            get { return new(long.Parse(PlayerPrefs.GetString(nameof(DailyChallengeCompleteDate)))); }
            set { PlayerPrefs.SetString(nameof(DailyChallengeCompleteDate), value.Ticks.ToString()); }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveData();
        }

        private void OnApplicationQuit()
        {
            IsQuittingGame = true;
            SaveData();
        }

        internal bool RefreshDailyLevel(bool fromLevelComplete)
        {
            if ((DateTime.Now.Date - DailyLevelChangeDate.Date).Days > 0 || fromLevelComplete)
            {
                DailyLevel++;
                DailyLevelChangeDate = fromLevelComplete ? DateTime.Now.AddDays(1) : DateTime.Now;
                LevelData levelData = JsonConvert.DeserializeObject<LevelData>(Resources.Load<TextAsset>("DailyLevels/DailyLevels_" + DailyLevel).text);
                int reward = Mathf.CeilToInt(levelData.Arrows.Count * 1.25f);
                if (reward > 150)
                    reward = UnityEngine.Random.Range(148, 152);
                DailyCompleteReward = reward;
                GridManager.isDailyLevelGenerated = false;
                return true;
            }
            return false;
        }

        internal void SaveData()
        {
            PlayerPrefs.SetString(nameof(CurrentLevelData), JsonConvert.SerializeObject(CurrentLevelData));
            PlayerPrefs.SetString(nameof(CurrentShapeLevelData), JsonConvert.SerializeObject(CurrentShapeLevelData));
            PlayerPrefs.SetString(nameof(NewLifeAddTime), NewLifeAddTime.Ticks.ToString());
            PlayerPrefs.SetInt("GameType", (int)GameManager.gameType);
            PlayerPrefs.Save();
        }

        public class Arrow
        {
            public int Dx { get; set; }
            public int Dy { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
            public List<int> Indices { get; set; }
        }

        public class LevelData
        {
            public int XSize { get; set; }
            public int YSize { get; set; }
            public List<Arrow> Arrows { get; set; }
        }
    }
}