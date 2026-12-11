using UnityEngine;
using UnityEngine.InputSystem;

namespace Zombie.Character
{
    /// <summary>
    /// 플레이어 컨트롤러.
    /// ICharacter 인터페이스를 반드시 참조한다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, ICharacter
    {
        #region 변수
        [Header("References")]
        [Tooltip("플레이어 데이터 SO")]
        [SerializeField] private Data_PlayerStats data = null;

        [Header("Input")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference fireAction;

        [Header("Stamina (초)")]
        [Tooltip("달리는 중 초당 스태미나 사용량")]
        [SerializeField] private float usePerStamina = 5f;
        [Tooltip("달리지 않을 때 초당 스태미나 충전량")]
        [SerializeField] private float chargePerStamina = 8f;

        [Header("캐릭터 세팅")]
        [SerializeField] private float gravity = -20f;

        // 매개변수
        private CharacterController cc = null;
        private Transform camTransform = null;

        private float hp = 0f;
        private float stamina = 0f;
        private float speed = 0f;
        private float requestedVelocity = 0f;

        private Vector3 moveDir = Vector3.zero;
        private float verticalVelocity = 0f;

        private Vector2 moveInput = Vector2.zero;
        private bool sprintInput = false;

        // UI 참조용 hp, stamina 값
        public float HpRatio => hp / data.hp;
        public float StaminaRatio => stamina / data.stamina;
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cc == null) Debug.LogError("Player에 CharacterController 컴포넌트가 빠졌습니다.");
            
            if (camTransform == null) camTransform = Camera.main.transform;
            if (camTransform == null) Debug.LogError("현재 씬에 카메라가 배치 되어있지 않습니다.");
        }

        void OnEnable()
        {
            moveAction?.action.Enable();
            sprintAction?.action.Enable();
            lookAction?.action.Enable();
            fireAction?.action.Enable();
        }

        void OnDisable()
        {
            moveAction?.action.Disable();
            sprintAction?.action.Disable();
            lookAction?.action.Disable();
            fireAction?.action.Disable();
        }

        void Start()
        {
            if (data != null)
            {
                this.hp = data.hp;
                this.stamina = data.stamina;
            }
        }

        void Update()
        {
            ReadInput();
        }

        void LateUpdate()
        {
            HandleMovement();
        }
        #endregion

        #region 캐릭터 인터페이스 함수
        public void Heal(float amount)
        {}

        public void TakeDamage(float amount)
        {}

        public void ChangeDamage()
        {}

        public void ChangeDefense()
        {}

        public void Die()
        {}
        #endregion

        #region 이동
        /// <summary>
        /// 입력을 카메라 기준 월드 방향으로 변환함.
        /// </summary>
        Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (camTransform == null)
            {
                return Vector3.ClampMagnitude(new Vector3(input.x, 0f, input.y), 1f);
            }

            Vector3 forward = camTransform.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = camTransform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 direction = (forward * input.y + right * input.x);
            return Vector3.ClampMagnitude(direction, 1f);
        }

        /// <summary>
        /// 플레이어 이동
        /// </summary>
        void HandleMovement()
        {
            Vector3 dir = GetCameraRelativeDirection(moveInput);
            moveDir = dir * speed;

            if (dir != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(dir);

            if (cc.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;            // 바닥에 붙여두기
            verticalVelocity += gravity * Time.deltaTime;

            cc.Move((moveDir + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
        #endregion

        #region 입력
        void ReadInput()
        {
            if (moveAction == null)
            {
                moveInput = Vector2.zero;
            }
            else
            {
                moveInput = moveAction.action.ReadValue<Vector2>();
            }

            if (sprintAction == null)
            {
                sprintInput = false;
            }
            else
            {
                sprintInput = sprintAction.action.ReadValue<bool>();

                speed = sprintInput ? data.sprintSpeed : data.moveSpeed;
            }
        }
        #endregion
    }
}
