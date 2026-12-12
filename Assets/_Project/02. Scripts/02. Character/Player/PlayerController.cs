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
        public static float gravity = -20f;
        public static int magazineSize = 30;

        [Header("컴포넌트")]
        [Tooltip("플레이어 데이터 SO")]
        [SerializeField] private Data_PlayerStats data = null;
        [SerializeField] private Animator anim = null;

        [Header("입력")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference fireAction;
        [SerializeField] private InputActionReference reloadAction;

        [Header("카메라")]
        [Tooltip("플레이어의 에임 타겟 오브젝트")]
        [SerializeField] private Transform aimTarget;
        [Tooltip("마우스 감도")]
        [SerializeField] private float lookSensitivity = 0.1f;
        [SerializeField] private float minPitch = -40f;
        [SerializeField] private float maxPitch = 60f;

        [Header("애니메이션")]
        [Tooltip("작을수록 빠르게 전환")]
        [SerializeField] private float animDampTime = 0.1f;

        [Header("사격")]
        [SerializeField] private Transform firePoint = null;
        [SerializeField] private float maxAimDistance = 200f;
        [Tooltip("조준 레이가 맞을 레이어 (Player 레이어는 빼기)")]
        [SerializeField] private LayerMask aimLayers = ~0;

        [Header("프리팹")]
        [SerializeField] private GameObject bulletPrefab = null;
        [SerializeField] private GameObject fireVFXPrefab = null;

        // 매개변수
        private CharacterController cc;

        private float hp, stamina, damage, defense;
        private float speed, moveSpeed, sprintSpeed;
        private int bulletCount, remainBullet;
        private float requestedVelocity, verticalVelocity;

        private Vector3 moveDir = Vector3.zero;

        private Vector2 moveInput, lookInput;
        private float sprintInput;

        private float pitch;

        // 참조용 변수
        public float HpRatio => hp / data.hp;
        public float StaminaRatio => stamina / data.stamina;
        public int BulletCount => bulletCount;
        public int RemainBulletCount => remainBullet;
        public float Damage => damage;
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (cc == null) { Debug.LogError($"{gameObject.name}에 CharacterController 컴포넌트가 없습니다."); }
        }

        void OnEnable()
        {
            moveAction?.action.Enable();
            lookAction?.action.Enable();
            sprintAction?.action.Enable();
            fireAction?.action.Enable();
            reloadAction?.action.Enable();

            // 임시방편
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        void OnDisable()
        {
            moveAction?.action.Disable();
            lookAction?.action.Disable();
            sprintAction?.action.Disable();
            fireAction?.action.Disable();
            reloadAction?.action.Disable();
        }

        void Start()
        {
            if (anim == null) { anim = GetComponent<Animator>(); }
            if (anim == null) { Debug.LogError($"{gameObject.name}에 Animator 컴포넌트가 없습니다."); }
            
            if (data != null)
            {
                this.hp = data.hp;
                this.stamina = data.stamina;
                this.damage = data.damage;
                this.defense = data.defense;
                this.moveSpeed = data.moveSpeed;
                this.sprintSpeed = data.sprintSpeed;
                this.remainBullet = data.maxBulletCount;
            }
            else { Debug.LogError($"{gameObject.name}에 Data_PlayerStats가 할당되지않았습니다."); }

            // 초기 탄창 장전.
            // 최대 총알 수가 탄창 수보다 적으면 전부 장전.
            HandleReLoad();
        }

        void Update()
        {
            ReadInput();
            HandleLook();
            HandleStamina();
            if (fireAction.action.WasPressedThisFrame()) { HandleFire(); }
            if (reloadAction.action.WasPressedThisFrame()) { HandleReLoad(); }
            HandleAnim();

            hp = Mathf.Clamp(hp, 0f, data.hp);
            stamina = Mathf.Clamp(stamina, 0f, data.stamina);
        }

        void LateUpdate()
        {
            HandleMovement();
        }
        #endregion

        #region 캐릭터 인터페이스 함수
        public void Heal(float amount) => hp += amount;

        public void TakeDamage(float amount)
        {
            if (hp <= 0f) return;
            
            hp -= amount;

            if (hp <= 0f) { Die(); }
        }

        public void ChangeDamage(float amount) => damage += amount;

        public void ChangeDefense(float amount) => defense += amount;

        //-----달리기-----//
        void HandleStamina()
        {
            if (moveInput != Vector2.zero && sprintInput > 0.01f)
            {
                if (stamina > 0f) { stamina -= data.usePerStamina * Time.deltaTime; }
            }
            else
            {
                if (stamina < data.stamina) { stamina += data.chargePerStamina * Time.deltaTime; }
            }
        }
        //---------------//

        public void Die() {}
        #endregion

        #region 이동
        /// <summary>
        /// 플레이어 이동
        /// </summary>
        void HandleMovement()
        {
            Vector3 dir = transform.forward * moveInput.y + transform.right * moveInput.x;
            moveDir = Vector3.ClampMagnitude(dir, 1f) * speed;

            if (cc.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            cc.Move((moveDir + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
        #endregion

        #region 카메라
        /// <summary>
        /// 카메라 회전
        /// </summary>
        void HandleLook()
        {
            float yaw = lookInput.x * lookSensitivity;
            pitch -= lookInput.y * lookSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            transform.Rotate(0f, yaw, 0f);

            if (aimTarget != null)
                aimTarget.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
        #endregion

        #region 총 발사
        /// <summary>
        /// 총알 발사
        /// </summary>
        void HandleFire()
        {
            if (bulletCount <= 0) return;
            bulletCount -= 1;
            
            Vector3 targetPoint = GetAimPoint();
            Vector3 dir = (targetPoint - firePoint.position).normalized;

            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir);
            Instantiate(bulletPrefab, firePoint.position, rot);

            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, rot);
            bullet.GetComponent<BulletController>().Init(damage);

            if (fireVFXPrefab == null) return;
            GameObject fireVFX = Instantiate(fireVFXPrefab, firePoint.position, rot);
            Destroy(fireVFX, 0.1f);
        }

        void HandleReLoad()
        {
            if (remainBullet <= 0) return;

            var disCount = magazineSize - bulletCount;

            if (remainBullet >= disCount)
            {
                bulletCount = magazineSize;
                remainBullet -= disCount;
            }
            else
            {
                bulletCount = remainBullet;
                remainBullet = 0;
            }
        }

        /// <summary>
        /// 화면 중앙(크로스헤어)이 가리키는 월드 좌표
        /// </summary>
        Vector3 GetAimPoint()
        {
            Transform cam = Camera.main.transform;
            Ray ray = new Ray(cam.position, cam.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimLayers, QueryTriggerInteraction.Ignore))
                return hit.point;

            return ray.GetPoint(maxAimDistance);
        }
        #endregion

        #region 애니메이션
        /// <summary>
        /// 애니메이션 컨트롤
        /// </summary>
        void HandleAnim()
        {
            if (anim == null) return;

            float target = 0f;
            if (moveInput.sqrMagnitude > 0.01f)
                target = (sprintInput > 0.01f) ? 1f : 0.5f;
            
            if (moveInput.y > 0f) anim.SetFloat("Move", target, animDampTime, Time.deltaTime);
            else anim.SetFloat("Move", -target, animDampTime, Time.deltaTime);
        }

        /// <summary>
        /// 애니메이션 IK
        /// </summary>
        void OnAnimatorIK(int layerIndex)
        {
            if (anim == null || aimTarget == null) return;
            Vector3 lookPos = aimTarget.position + aimTarget.forward * 10f;
            anim.SetLookAtWeight(1f, 0.6f, 0f, 0f, 0.5f); // 전체, 몸통, 머리, 눈, 제한
            anim.SetLookAtPosition(lookPos);
        }
        #endregion

        #region 입력
        void ReadInput()
        {
            if (moveAction == null) { moveInput = Vector2.zero; }
            else { moveInput = moveAction.action.ReadValue<Vector2>(); }

            if (lookAction == null) { lookInput = Vector2.zero; }
            else { lookInput = lookAction.action.ReadValue<Vector2>(); }

            if (sprintAction == null) { sprintInput = 0f; }
            else
            {
                sprintInput = sprintAction.action.ReadValue<float>();
                speed = (sprintInput > 0.01f) ? sprintSpeed : moveSpeed;
            }
        }
        #endregion
    }
}
