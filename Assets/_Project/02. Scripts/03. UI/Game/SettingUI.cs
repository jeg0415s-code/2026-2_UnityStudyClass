using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

using Zombie.Core;
using Zombie.Character;

namespace Zombie.UI
{
    /// <summary>
    /// 세팅 UI 매니저.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SettingUI : MonoBehaviour
    {
        #region 변수
        // PlayerPrefs 저장 키 (오타 방지용 상수)
        private const string MasterKey = "MasterVolume";
        private const string BGMKey = "BGMVolume";
        private const string SFXKey = "SFXVolume";
        private const string SensitivityKey = "MouseSensitivity";

        [Header("입력")]
        [SerializeField] private InputActionReference menuAction;

        [Header("오디오")]
        [SerializeField] private AudioMixer audioMixer;

        [Header("UI 오브젝트")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider bgmVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider mouseSensitivity;

        [Header("씬")]
        [SerializeField] private string titleSceneName = "Title";

        // 매개변수
        private GameManager gameManager;
        private PlayerController player;
        private CanvasGroup group;

        private bool isOpenUI = false;

        // 참조용 변수
        public bool IsOpen => isOpenUI;
        #endregion

        #region 싱글톤
        public static SettingUI Instance { get; private set; }
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            // 씬마다 하나만 (DontDestroyOnLoad는 안 함: Canvas 자식이라 씬마다 새 패널을 씀)
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnEnable()  { menuAction?.action.Enable(); }
        void OnDisable() { menuAction?.action.Disable(); }

        void Start()
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }

            player = FindFirstObjectByType<PlayerController>();
            if (player == null) { Debug.LogError("씬에서 PlayerController를 찾지 못했습니다."); }

            group = GetComponent<CanvasGroup>();
            if (group == null) { Debug.LogError($"{gameObject.name}에 CanvasGroup 컴포넌트가 없습니다."); }
            SetVisible(false);

            LoadSettings();
            RegisterSliderEvents();
        }

        void Update()
        {
            if (menuAction.action.WasPressedThisFrame()) { HandleSetting(); }
        }
        #endregion

        #region 세팅 UI 컨트롤
        /// <summary>
        /// UI 열고 닫기
        /// </summary>
        void HandleSetting()
        {
            if (isOpenUI) { CloseSetting(); }
            else  { OpenSetting(); }
        }

        void OpenSetting()
        {
            isOpenUI = true;
            transform.SetAsLastSibling(); // Game End Panel 등 다른 패널보다 위에 그리기
            SetVisible(true);
            gameManager?.HandleCursor(true);
            gameManager?.GamePause();
        }

        void CloseSetting()
        {
            isOpenUI = false;
            SetVisible(false);

            // 게임이 끝난 상태(Game End Panel이 떠 있음)면 커서를 그대로 보이게 둠
            bool gameEnded = gameManager != null && gameManager.IsGameEnded;
            if (player != null && !gameEnded) { gameManager?.HandleCursor(false); }

            gameManager?.GameCountinue(); // 게임이 끝난 상태면 GameManager가 알아서 무시함
            PlayerPrefs.Save();
        }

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

        #region 설정 값
        /// <summary>
        /// 저장된 값을 불러와서 슬라이더와 실제 값에 적용
        /// </summary>
        void LoadSettings()
        {
            masterVolumeSlider.value = PlayerPrefs.GetFloat(MasterKey, 1f);
            bgmVolumeSlider.value = PlayerPrefs.GetFloat(BGMKey, 1f);
            sfxVolumeSlider.value = PlayerPrefs.GetFloat(SFXKey, 1f);
            mouseSensitivity.value = PlayerPrefs.GetFloat(SensitivityKey, 0.1f);

            SetMasterVolume(masterVolumeSlider.value);
            SetBGMVolume(bgmVolumeSlider.value);
            SetSFXVolume(sfxVolumeSlider.value);
            SetSensitivity(mouseSensitivity.value);
        }

        void RegisterSliderEvents()
        {
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
            bgmVolumeSlider.onValueChanged.AddListener(SetBGMVolume);
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
            mouseSensitivity.onValueChanged.AddListener(SetSensitivity);
        }

        void SetMasterVolume(float value) => SetVolume("MasterVolume", MasterKey, value);
        void SetBGMVolume(float value) => SetVolume("BGMVolume", BGMKey, value);
        void SetSFXVolume(float value) => SetVolume("SFXVolume", SFXKey, value);

        /// <summary>
        /// 슬라이더(0~1) 값을 데시벨로 바꿔서 믹서에 적용
        /// </summary>
        void SetVolume(string mixerParam, string saveKey, float value)
        {
            float dB = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
            audioMixer.SetFloat(mixerParam, dB);
            PlayerPrefs.SetFloat(saveKey, value);
        }

        void SetSensitivity(float value)
        {
            if (player != null) { player.SetLookSensitivity(value); }
            PlayerPrefs.SetFloat(SensitivityKey, value);
        }
        #endregion

        #region 버튼 함수
        /// <summary>
        /// 계속하기 버튼
        /// </summary>
        public void CountinueButton()
        {
            CloseSetting();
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
