using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

using Zombie.Core;

namespace Zombie.UI
{
    /// <summary>
    /// 상점 UI. 게임에서 모은 코인으로 업그레이드를 구매한다.
    /// 구매 기록은 GameManager에 저장되고, 다음 게임 시작 시 PlayerController가 적용한다.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        /// <summary>
        /// 상점 아이템 카드 하나에 대한 참조
        /// </summary>
        [Serializable]
        public class ShopSlot
        {
            public UpgradeType type;
            public Button buyButton;
            public TextMeshProUGUI priceText;
            public TextMeshProUGUI countText;
            public Image[] pips;
            [Tooltip("구매한 칸에 채울 색")]
            public Color pipColor = new Color(1f, 0.85f, 0f, 1f);
        }

        #region 변수
        [Header("씬")]
        [SerializeField] private string gameSceneName = "Game";
        [SerializeField] private string titleSceneName = "Title";

        [Header("UI 오브젝트")]
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private ShopSlot[] slots;
        [SerializeField] private Button startButton;
        [SerializeField] private Button titleButton;

        [Header("연출")]
        [Tooltip("구매하지 않은 칸 색")]
        [SerializeField] private Color pipEmptyColor = new Color(1f, 1f, 1f, 0.12f);
        [Tooltip("안내 메시지가 보이는 시간")]
        [SerializeField] private float messageTime = 1.5f;

        // 매개변수
        private GameManager gameManager;
        private float messageTimer;
        #endregion

        #region 유니티 메서드
        void Start()
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }

            Time.timeScale = 1f;
            gameManager?.HandleCursor(true);

            foreach (ShopSlot slot in slots)
            {
                ShopSlot target = slot; // 람다에서 쓸 지역 변수로 복사
                if (target.buyButton != null) { target.buyButton.onClick.AddListener(() => Buy(target)); }
            }
            if (startButton != null) { startButton.onClick.AddListener(StartGame); }
            if (titleButton != null) { titleButton.onClick.AddListener(GoTitle); }

            if (messageText != null) { messageText.text = ""; }
            Refresh();
        }

        void Update()
        {
            if (messageTimer <= 0f) return;

            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f && messageText != null) { messageText.text = ""; }
        }
        #endregion

        #region 구매
        void Buy(ShopSlot slot)
        {
            if (gameManager == null) return;

            if (gameManager.IsUpgradeMaxed(slot.type))      { ShowMessage("ALREADY MAXED"); }
            else if (!gameManager.CanAfford(slot.type))      { ShowMessage("NOT ENOUGH COIN"); }
            else if (gameManager.TryPurchaseUpgrade(slot.type))
            {
                ShowMessage($"+{UpgradeTable.GetAmount(slot.type)} {GetUpgradeName(slot.type)}");
            }

            Refresh();
        }

        /// <summary>
        /// 코인, 구매 횟수, 가격, 버튼 상태를 현재 값으로 갱신
        /// </summary>
        void Refresh()
        {
            if (gameManager == null) return;

            if (coinText != null) { coinText.text = gameManager.Coin.ToString(); }

            foreach (ShopSlot slot in slots)
            {
                int count = gameManager.GetUpgradeCount(slot.type);
                bool maxed = gameManager.IsUpgradeMaxed(slot.type);

                if (slot.countText != null) { slot.countText.text = $"{count} / {UpgradeTable.MaxCount}"; }
                if (slot.priceText != null) { slot.priceText.text = maxed ? "MAX" : $"{UpgradeTable.GetPrice(slot.type)} COIN"; }

                // 산 횟수만큼 칸 채우기
                for (int i = 0; i < slot.pips.Length; i++)
                {
                    if (slot.pips[i] != null) { slot.pips[i].color = i < count ? slot.pipColor : pipEmptyColor; }
                }

                // 최대로 샀거나 코인이 부족하면 버튼 비활성화 (회색)
                if (slot.buyButton != null) { slot.buyButton.interactable = !maxed && gameManager.CanAfford(slot.type); }
            }
        }

        void ShowMessage(string message)
        {
            if (messageText == null) return;

            messageText.text = message;
            messageTimer = messageTime;
        }

        string GetUpgradeName(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Ammo:    return "BULLETS";
                case UpgradeType.Damage:  return "DAMAGE";
                case UpgradeType.Defense: return "DEFENSE";
                case UpgradeType.Health:  return "HEALTH";
                default:                  return "";
            }
        }
        #endregion

        #region 버튼 함수
        public void StartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameSceneName);
        }

        public void GoTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(titleSceneName);
        }
        #endregion
    }
}
