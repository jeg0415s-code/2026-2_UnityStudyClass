using UnityEngine;
using UnityEngine.UI;
using TMPro;

using Zombie.Core;
using Zombie.Character;

namespace Zombie.UI
{
    /// <summary>
    /// 플레이어 UI 매니저.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PlayerUI : MonoBehaviour
    {
        #region 변수
        [Header("UI 오브젝트")]
        [SerializeField] private TextMeshProUGUI bulletText;
        [SerializeField] private Slider hpBar;
        [SerializeField] private Slider staminaBar;
        [SerializeField] private TextMeshProUGUI hpText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI playerStatsText;
        [SerializeField] private TextMeshProUGUI coinText;

        [Header("스태미나 바")]
        [Tooltip("값이 멈춘 뒤 사라지기 시작할 때까지 기다리는 시간")]
        [SerializeField] private float staminaHideDelay = 1f;
        [Tooltip("초당 알파 변화량 (클수록 빠르게 나타나고 사라짐)")]
        [SerializeField] private float staminaFadeSpeed = 3f;
        [Tooltip("따라다닐 본 (Humanoid)")]
        [SerializeField] private HumanBodyBones followBone = HumanBodyBones.Head;
        [Tooltip("클수록 빠르게 따라감")]
        [SerializeField] private float followSpeed = 10f;

        // 매개변수
        private CanvasGroup group;

        private GameManager gameManager;
        private PlayerController playerController;

        private CanvasGroup staminaGroup;
        private float lastStamina = -1f;
        private float staminaHideTimer = 0f;
        private Transform boneTransform;
        private RectTransform staminaRect;
        private RectTransform staminaParentRect;
        private Vector3 staminaOffset;
        private Camera cam;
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

            cam = Camera.main;

            if (staminaBar != null)
            {
                staminaGroup = staminaBar.GetComponent<CanvasGroup>();
                if (staminaGroup != null) { staminaGroup.alpha = 0f; }
                else { Debug.Log($"{gameObject.name} | 플레이어 스태미나바 오브젝트에 CanvasGroup 컴포넌트가 없습니다."); }

                staminaRect = staminaBar.GetComponent<RectTransform>();
                staminaParentRect = staminaRect.parent as RectTransform;
                staminaOffset = staminaRect.localPosition;
            }

            Animator playerAnim = playerController != null ? playerController.GetComponent<Animator>() : null;
            if (playerAnim != null) { boneTransform = playerAnim.GetBoneTransform(followBone); }
            if (boneTransform == null) { Debug.LogError($"{followBone} 본을 찾지 못했습니다."); }
        }

        void Update()
        {
            HandlePlayerUI();
            HandleStaminaBar();
        }

        void LateUpdate()
        {
            FollowBone();
        }
        #endregion

        #region UI
        /// <summary>
        /// 플레이어 관련 UI 컨트롤
        /// </summary>
        void HandlePlayerUI()
        {
            if (playerController == null || gameManager == null) return;

            if (hpText != null) { hpText.text = $"{playerController.CurHp} / {playerController.MaxHp}"; }
            if (bulletText != null) { bulletText.text = $"{playerController.BulletCount} / {playerController.RemainBulletCount}"; }
            if (hpBar != null) { hpBar.value = playerController.HpRatio; } 
            if (staminaBar != null) { staminaBar.value = playerController.StaminaRatio; }
            if (scoreText != null) { scoreText.text = $"Score : {gameManager.Score}"; }
            if (waveText != null) { waveText.text = $"Wave : {gameManager.Wave}"; }
            if (playerStatsText != null) { playerStatsText.text = $"Damage: {playerController.Damage}\n Defense: {playerController.Defense}"; }
            if (coinText != null) { coinText.text = $"Coin: {gameManager.Coin}"; }
        }

        /// <summary>
        /// 스태미나바 컨트롤
        /// </summary>
        void HandleStaminaBar()
        {
            if (staminaBar == null || staminaGroup == null || playerController == null) return;

            float current = playerController.StaminaRatio;

            if (!Mathf.Approximately(current, lastStamina))
            {
                staminaHideTimer = staminaHideDelay;
                lastStamina = current;
            }
            else
            {
                staminaHideTimer -= Time.deltaTime;
            }

            float targetAlpha = (staminaHideTimer > 0f) ? 1f : 0f;
            staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, staminaFadeSpeed * Time.deltaTime);
        }

        /// <summary>
        /// 스태미나 바가 본의 화면 위치 + 원래 위치를 부드럽게 따라가게 함
        /// </summary>
        void FollowBone()
        {
            if (boneTransform == null || staminaRect == null || cam == null) return;

            Vector3 screenPos = cam.WorldToScreenPoint(boneTransform.position);
            if (screenPos.z < 0f) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                staminaParentRect, screenPos, null, out Vector2 localPoint);

            Vector3 target = (Vector3)localPoint + staminaOffset;
            float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            staminaRect.localPosition = Vector3.Lerp(staminaRect.localPosition, target, t);
        }
        #endregion
    }
}
