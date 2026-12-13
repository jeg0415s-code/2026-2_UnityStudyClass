using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

using Zombie.Core;
using Zombie.Character;

namespace Zombie.UI
{
    /// <summary>
    /// 게임종료 시 UI 매니저.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class GameStateUI : MonoBehaviour
    {
        #region 변수
        [Header("씬")]
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private string titleSceneName = "Title";
        [SerializeField] private string shopSceneName = "Shop";

        [Header("UI 오브젝트")]
        [SerializeField] private TextMeshProUGUI gameEndText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI playerStatsText;
        [SerializeField] private TextMeshProUGUI coinText;

        // 매개변수
        private CanvasGroup group;

        private GameManager gameManager;
        private PlayerController playerController;

        private bool isShown = false;
        #endregion

        #region 유니티 메서드
        void OnEnable() {}

        void OnDisable() {}

        void Start()
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }
            
            playerController = FindFirstObjectByType<PlayerController>();
            if (playerController == null) { Debug.LogError("씬에서 PlayerController를 찾지 못했습니다."); }

            group = GetComponent<CanvasGroup>();
            if (group == null) { Debug.LogError($"{gameObject.name}에 CanvasGroup 컴포넌트가 없습니다."); }
            SetVisible(false);
        }

        void Update()
        {
            if (gameManager == null) return;

            if (gameManager.IsGameOver || gameManager.IsGameClear)
            {
                // 처음 뜨는 순간 한 번만: 보이기 + 버튼을 누를 수 있게 커서 표시 (클리어 때도)
                if (!isShown)
                {
                    isShown = true;
                    SetVisible(true);
                    gameManager.HandleCursor(true);
                }

                if (gameManager.IsGameOver) { gameEndText.text = "GameOver"; }
                if (gameManager.IsGameClear) { gameEndText.text = "Clear!"; }
                if (scoreText != null) { scoreText.text = $"Score : {gameManager.Score}"; }
                if (waveText != null) { waveText.text = $"Wave : {gameManager.Wave}"; }
                if (playerStatsText != null) { playerStatsText.text = $"Damage: {playerController.Damage}\n Defense: {playerController.Defense}"; }
                if (coinText != null) { coinText.text = $"Coin: {gameManager.Coin}"; }
            }
        }
        #endregion

        #region 컨트롤 메서드
        /// <summary>
        /// 보이기/숨기기. alpha만 바꾸면 안 보여도 클릭을 막으니까 둘 다 같이 바꿈
        /// </summary>
        void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }
        #endregion

        #region 버튼 함수
        /// <summary>
        /// 계속하기 버튼
        /// </summary>
        public void CountinueButton()
        {
            gameManager.RestartGame();
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameSceneName);
        }

        /// <summary>
        /// 상점으로 이동 버튼
        /// </summary>
        public void ShopButton()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(shopSceneName);
        }

        /// <summary>
        /// 타이틀로 이동 버튼
        /// </summary>
        public void TitleButton()
        {
            PlayerPrefs.Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(titleSceneName);
        }

        /// <summary>
        /// 게임종료 버튼
        /// </summary>
        public void ExitButton()
        {
            PlayerPrefs.Save();
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
        }
        #endregion
    }
}
