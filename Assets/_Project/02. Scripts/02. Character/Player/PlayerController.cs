using UnityEngine;
using UnityEngine.InputSystem;

using Zombie.Core;

namespace Zombie.Character
{
    /// <summary>
    /// 플레이어 컨트롤러.
    /// ICharacter 인터페이스를 반드시 참조한다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(AudioSource))]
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
        [Tooltip("초당 발사 수 (발사 버튼을 누르고 있으면 이 속도로 연사)")]
        [SerializeField] private float fireRate = 10f;
        [SerializeField] private Transform firePoint = null;
        [SerializeField] private float maxAimDistance = 200f;
        [Tooltip("조준 레이가 맞을 레이어 (Player 레이어는 빼기)")]
        [SerializeField] private LayerMask aimLayers = ~0;

        [Header("프리팹")]
        [SerializeField] private GameObject bulletPrefab = null;
        [SerializeField] private GameObject fireVFXPrefab = null;
        [SerializeField] private GameObject enemyHitEffect = null;

        [Header("오디오")]
        [SerializeField] private AudioClip fireSFX = null;
        [SerializeField] private AudioClip reloadSFX = null;
        [SerializeField] private AudioClip hitSFX = null;
        [SerializeField] private AudioClip dieSFX = null;

        // 매개변수
        private CharacterController cc;
        private AudioSource audio;
        private GameManager gameManager;

        private float hp, stamina, damage, defense;
        private float maxHp; // 기본 체력 + 상점 업그레이드
        private float speed, moveSpeed, sprintSpeed;
        private int bulletCount, remainBullet;
        private bool isReloading = false;
        private float nextFireTime; // 다음 발사가 가능한 시간
        private float requestedVelocity, verticalVelocity;

        private Vector3 moveDir = Vector3.zero;

        private Vector2 moveInput, lookInput;
        private float sprintInput;
        private bool isExhausted; // 스태미나를 다 써서 지친 상태 (회복 전까지 달리기 불가)

        private float pitch;

        // 참조용 변수
        public float HpRatio => hp / maxHp;
        public float StaminaRatio => stamina / data.stamina;
        public bool IsExhausted => isExhausted;

        // 움직이는 중 + 달리기 키 + 지치지 않았을 때만 달림
        private bool IsSprinting => moveInput != Vector2.zero && sprintInput > 0.01f && !isExhausted;
        public int CurHp => (int)hp;
        public int MaxHp => (int)maxHp;
        public int BulletCount => bulletCount;
        public int RemainBulletCount => remainBullet;
        public float Damage => damage;
        public float Defense => defense;

        public void SetLookSensitivity(float value) => lookSensitivity = value;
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
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }
            if (gameManager != null) { gameManager.HandleCursor(false); }

            audio = GetComponent<AudioSource>();
            if (audio == null) { Debug.LogError($"{gameObject.name}에 AudioSource 컴포넌트가 없습니다."); }

            if (anim == null) { anim = GetComponent<Animator>(); }
            if (anim == null) { Debug.LogError($"{gameObject.name}에 Animator 컴포넌트가 없습니다."); }
            
            if (data != null)
            {
                this.maxHp = data.hp;
                this.stamina = data.stamina;
                this.damage = data.damage;
                this.defense = data.defense;
                this.moveSpeed = data.moveSpeed;
                this.sprintSpeed = data.sprintSpeed;
                this.remainBullet = data.maxBulletCount;

                ApplyUpgrades();
                this.hp = maxHp;
            }
            else { Debug.LogError($"{gameObject.name}에 Data_PlayerStats가 할당되지않았습니다."); }

            // 초기 탄창 장전.
            // 최대 총알 수가 탄창 수보다 적으면 전부 장전.
            Reload();
        }

        void Update()
        {
            if (gameManager != null && gameManager.IsPause) return;

            ReadInput();
            HandleLook();
            HandleStamina();
            if (fireAction.action.IsPressed()) { TryFire(); }
            if (reloadAction.action.WasPressedThisFrame()) { HandleReLoad(); }
            HandleAnim();
            
            stamina = Mathf.Clamp(stamina, 0f, data.stamina);
        }

        /// <summary>
        /// 상점에서 산 업그레이드를 시작 스탯에 더함
        /// </summary>
        void ApplyUpgrades()
        {
            if (gameManager == null) return;

            remainBullet += Mathf.RoundToInt(gameManager.GetUpgradeBonus(UpgradeType.Ammo));
            damage       += gameManager.GetUpgradeBonus(UpgradeType.Damage);
            defense      += gameManager.GetUpgradeBonus(UpgradeType.Defense);
            maxHp        += gameManager.GetUpgradeBonus(UpgradeType.Health);
        }

        void LateUpdate()
        {
            HandleMovement();
        }
        #endregion

        #region 캐릭터 인터페이스 함수
        public void Heal(float amount) => hp = Mathf.Min(hp + amount, maxHp);

        public void TakeDamage(float amount)
        {
            hp = Mathf.Clamp(hp, 0f, maxHp);

            if (hp <= 0f) return;
            
            hp -= amount;
            if (audio != null) { audio.PlayOneShot(hitSFX); }

            if (hp <= 0f) { Die(); }
        }

        public void ChangeDamage(float amount) => damage += amount;

        public void ChangeDefense(float amount) => defense += amount;

        //-----달리기-----//
        void HandleStamina()
        {
            if (IsSprinting)
            {
                stamina -= data.usePerStamina * Time.deltaTime;

                // 다 쓰면 지친 상태 → 달리기 불가
                if (stamina <= 0f)
                {
                    stamina = 0f;
                    isExhausted = true;
                }
            }
            else
            {
                if (stamina < data.stamina) { stamina += data.chargePerStamina * Time.deltaTime; }

                // 지친 상태에서 일정 비율(기본 30%) 이상 회복하면 다시 달릴 수 있음
                if (isExhausted && stamina >= data.stamina * data.sprintRecoverRatio) { isExhausted = false; }
            }

            speed = IsSprinting ? sprintSpeed : moveSpeed;
        }
        //---------------//

        public void AddAmmo(int amount) => remainBullet += amount;

        public void AddCoin(int amount) => gameManager.AddCoin(amount);

        public void Die()
        {
            gameManager.GameOver();
            if (gameManager != null) { gameManager.HandleCursor(true); }
            if (audio != null) { audio.PlayOneShot(dieSFX); }
        }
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
        /// <summary>
        /// 연사: 버튼을 누르고 있는 동안 fireRate 간격으로 발사
        /// </summary>
        void TryFire()
        {
            if (Time.time < nextFireTime) return;

            nextFireTime = Time.time + 1f / fireRate;
            HandleFire();
        }

        void HandleFire()
        {
            if (bulletCount <= 0 || isReloading) return;
            bulletCount -= 1;

            Transform cam = Camera.main.transform;
            Ray ray = new Ray(cam.position, cam.forward);
            Vector3 endPoint;

            if (Physics.Raycast(ray, out RaycastHit hit, maxAimDistance, aimLayers, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;

                EnemyController enemy = hit.collider.GetComponentInParent<EnemyController>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);

                    if (enemyHitEffect != null)
                    {
                        // 맞은 면에서 튀어나오는 방향으로
                        GameObject hitVFX = Instantiate(enemyHitEffect, hit.point, Quaternion.LookRotation(hit.normal));
                        Destroy(hitVFX, 0.5f);
                    }
                }
            }
            else
            {
                endPoint = ray.GetPoint(maxAimDistance);
            }

            Vector3 dir = (endPoint - firePoint.position).normalized;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir);

            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, rot);
            bullet.GetComponent<BulletController>().Init(endPoint);

            if (audio != null) { audio.PlayOneShot(fireSFX); }

            if (fireVFXPrefab == null) return;
            GameObject fireVFX = Instantiate(fireVFXPrefab, firePoint.position, rot);
            Destroy(fireVFX, 0.1f);
        }

        /// <summary>
        /// 장전 트리거
        /// </summary>
        void HandleReLoad()
        {
            if (remainBullet <= 0) return;

            isReloading = true;
            anim.SetTrigger("Reload");
            if (audio != null) { audio.PlayOneShot(reloadSFX); }
        }

        /// <summary>
        /// 장전 구현.
        /// 애니메이션에 트리거를 넣어 트리거가 발동되면 실행.
        /// </summary>
        public void Reload()
        {
            if (remainBullet <= 0) return;

            isReloading = false;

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
                target = IsSprinting ? 1f : 0.5f;
            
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

            // 실제 속도(speed)는 스태미나 상태까지 보고 HandleStamina에서 정함
            if (sprintAction == null) { sprintInput = 0f; }
            else { sprintInput = sprintAction.action.ReadValue<float>(); }
        }
        #endregion
    }
}
