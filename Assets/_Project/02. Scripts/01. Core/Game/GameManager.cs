using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zombie.Core
{
    public class GameManager : MonoBehaviour
    {
        #region 싱글톤
        public static GameManager Instance { get; private set; }
        #endregion

        #region 변수
        [Header("씬")]
        [Tooltip("이 씬에 들어올 때마다 한 판 기록을 초기화")]
        [SerializeField] private string gameSceneName = "Game";

        // 매개변수
        private int score, coin;
        private int wave = 0;
        private int thisRoundEnemyCount;

        private bool isPause = false;
        private bool isGameOver = false;
        private bool isGameClear = false;

        // 업그레이드 구매 횟수 (UpgradeType 순서대로). 씬이 바뀌어도 유지됨
        private readonly int[] upgradeCounts = new int[System.Enum.GetValues(typeof(UpgradeType)).Length];

        // 참조용 변수
        public bool IsPause => isPause;
        public bool IsGameOver => isGameOver;
        public bool IsGameClear => isGameClear;
        public bool IsGameEnded => isGameOver || isGameClear;
        public int Score => score;
        public int Wave => wave;
        public int Coin => coin;
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            // 이미 있으면(다른 씬에서 넘어온 게 있으면) 새로 생긴 쪽을 지움
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject); // 씬이 바뀌어도 유지 (루트 오브젝트여야 함)
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start() {}

        void Update()
        {
            
        }
        #endregion

        #region 게임 상태
        public void GameOver()
        {
            isGameOver = true;
            GamePause();
        }

        public void GamePause()
        {
            Time.timeScale = 0f;
            isPause = true;
        }

        public void GameCountinue()
        {
            if (isGameClear || isGameOver) return;

            Time.timeScale = 1f;
            isPause = false;
        }

        public void GameClear()
        {
            GamePause();
            isGameClear = true;
        }

        public void RestartGame()
        {
            isGameOver = false;
            isGameClear = false;
        }

        /// <summary>
        /// 한 판 기록 초기화 (코인은 상점에서 써야 하니까 유지)
        /// </summary>
        public void ResetGame()
        {
            score = 0;
            wave = 0;
            isPause = false;
            isGameOver = false;
            isGameClear = false;
            Time.timeScale = 1f;
        }

        /// <summary>
        /// 게임 씬에 들어올 때마다 한 판 기록 초기화
        /// </summary>
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == gameSceneName) { ResetGame(); }
        }
        #endregion

        #region 라운드
        public void AddWave()
        {
            wave++;
        }
        #endregion

        #region 참조용 함수
        public void AddScore(int amount)
        {
            score += amount;
        }

        public void AddCoin(int amount)
        {
            coin += amount;
        }
        #endregion

        #region 상점 업그레이드
        /// <summary>
        /// 지금까지 구매한 횟수
        /// </summary>
        public int GetUpgradeCount(UpgradeType type) => upgradeCounts[(int)type];

        /// <summary>
        /// 구매한 만큼의 총 증가량 (예: 공격력 2회 구매 → 6)
        /// </summary>
        public float GetUpgradeBonus(UpgradeType type) => upgradeCounts[(int)type] * UpgradeTable.GetAmount(type);

        public bool IsUpgradeMaxed(UpgradeType type) => upgradeCounts[(int)type] >= UpgradeTable.MaxCount;

        public bool CanAfford(UpgradeType type) => coin >= UpgradeTable.GetPrice(type);

        /// <summary>
        /// 구매 시도. 최대 횟수가 아니고 코인이 충분하면 코인을 쓰고 횟수를 올림
        /// </summary>
        public bool TryPurchaseUpgrade(UpgradeType type)
        {
            if (IsUpgradeMaxed(type) || !CanAfford(type)) return false;

            coin -= UpgradeTable.GetPrice(type);
            upgradeCounts[(int)type]++;
            return true;
        }
        #endregion

        #region 커서
        public void HandleCursor(bool visible)
        {
            if (visible)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
        }
        #endregion
    }
}
