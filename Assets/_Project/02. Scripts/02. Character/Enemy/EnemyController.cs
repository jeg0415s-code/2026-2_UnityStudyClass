using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

using Random = UnityEngine.Random;

using Zombie.Core;

namespace Zombie.Character
{
    /// <summary>
    /// 적 상태 enum
    /// </summary>
    public enum State
    {
        Idle,
        Chase,
        Attack,
        Dead
    }

    /// <summary>
    /// 적(좀비) 컨트롤러.
    /// ICharacter 인터페이스를 반드시 참조한다.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(AudioSource))]
    public class EnemyController : MonoBehaviour, ICharacter
    {
        #region 변수
        [Header("컴포넌트")]
        [Tooltip("적 데이터 SO")]
        [SerializeField] private Data_EnemyStats data = null;
        [SerializeField] private Animator anim = null;
        [Tooltip("데이터에 따라 머티리얼이 바뀔 메시 랜더러")]
        [SerializeField] private Renderer bodyRenderer = null;

        [Header("애니메이션")]
        [Tooltip("작을수록 빠르게 전환")]
        [SerializeField] private float animDampTime = 0.1f;

        [Header("공격 범위 표시")]
        [Tooltip("희미한 바탕 발판 (Quad)")]
        [SerializeField] private Transform attackIndicator;
        [Tooltip("차오르는 발판 (Quad)")]
        [SerializeField] private Transform attackIndicatorFill;

        [Header("오디오")]
        [SerializeField] private AudioClip hitSFX = null;
        [SerializeField] private AudioClip dieSFX = null;

        // 매개변수
        public event Action OnDeath; // 사망시 발동할 이벤트
        
        private State state = State.Idle;

        private NavMeshAgent agent;
        private PlayerController player;
        private GameManager gameManager;
        private AudioSource audio;

        private float hp, damage, defense;
        private float speed, moveSpeed;

        private float attackTimer;
        private bool isDetected, isAttacking;
        private float attackProgress; // 공격 경고 진행도 (0 → 1이 되는 순간 판정)
        private float aggroTimer; // 0보다 크면 거리와 상관없이 추격
        private const float loseRangeMultiplier = 1.2f; // 감지 거리의 1.2배를 벗어나면 놓침

        // 참조용 변수
        public float HpRatio => hp / data.hp;
        public Data_EnemyStats Data => data;
        public bool IsDetected => isDetected;
        public bool IsAttacking => isAttacking;
        public float AttackProgress => attackProgress;

        public void SetUp(Data_EnemyStats data) => this.data = data;
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent == null) { Debug.LogError($"{gameObject.name}에 NavMeshAgent 컴포넌트가 없습니다."); }
        }

        void OnEnable()
        {
            OnDeath += Die;
        }

        void OnDisable()
        {
            OnDeath -= Die;
        }

        void Start()
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }

            if (anim == null) { anim = GetComponent<Animator>(); }
            if (anim == null) { Debug.LogError($"{gameObject.name}에 Animator 컴포넌트가 없습니다."); }

            audio = GetComponent<AudioSource>();
            if (audio == null) { Debug.LogError($"{gameObject.name}에 AudioSource 컴포넌트가 없습니다."); }
            
            if (data != null)
            {
                this.hp = data.hp;
                this.damage = data.damage;
                this.defense = data.defense;
                this.moveSpeed = data.moveSpeed;
            }
            else { Debug.LogError($"{gameObject.name}에 Data_EnemyStats가 할당되지않았습니다."); }

            player = FindFirstObjectByType<PlayerController>();
            agent.speed = moveSpeed;
            agent.stoppingDistance = data.attackRange * 0.9f;

            bodyRenderer.material = data.meshMaterial;
            if (data.characterScale != Vector3.zero) { transform.localScale = data.characterScale; }
            else { transform.localScale = new Vector3(1f, 1f, 1f); }

            HideIndicator();
        }

        void Update()
        {
            if (state == State.Dead || player == null || gameManager.IsPause) return;

            attackTimer -= Time.deltaTime;
            if (isAttacking) return;

            UpdateState();

            switch (state)
            {
                case State.Idle:   HandleIdle();   break;
                case State.Chase:  HandleChase();  break;
                case State.Attack: HandleAttack(); break;
            }

            hp = Mathf.Clamp(hp, 0f, data.hp);
        }

        void LateUpdate() {}
        #endregion

        #region 캐릭터 인터페이스 함수
        public void Heal(float amount) => hp += amount;

        public void TakeDamage(float amount)
        {
            if (hp <= 0f) return;

            hp -= amount;
            if (audio != null) { audio.PlayOneShot(hitSFX); }

            if (hp <= 0f) { Die(); return; }

            // 맞으면 감지 범위·시야각과 상관없이 플레이어를 발견한 것으로 처리
            isDetected = true;
            aggroTimer = data.aggroDuration;
        }

        public void ChangeDamage(float amount) => damage += amount;

        public void ChangeDefense(float amount) => defense += amount;

        public void Die()
        {
            if (state == State.Dead) return;

            foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;
    
            state = State.Dead;
            StopAllCoroutines(); // 경고 중에 죽으면 공격 취소
            HideIndicator();

            isAttacking = false;
            attackProgress = 0f;
            agent.isStopped = true;

            anim.SetTrigger("Die");
            if (audio != null) { audio.PlayOneShot(dieSFX); }

            gameManager.AddScore(1);

            DropItem();

            OnDeath?.Invoke();
        }
        #endregion

        #region 죽음 상태
        public void AfterDie()
        {
            Destroy(this.gameObject, 0.3f);
        }
        #endregion

        #region AI
        /// <summary>
        /// 플레이어와의 거리·시야각으로 상태 결정
        /// </summary>
        void UpdateState()
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            float sqrDist = toPlayer.sqrMagnitude;
            float detectSqr = data.detectRange * data.detectRange;
            float loseRange = data.detectRange * loseRangeMultiplier;

            if (aggroTimer > 0f) aggroTimer -= Time.deltaTime;

            // 아직 못 찾았으면: 감지 거리 안 + 시야각 안이어야 발견
            if (!isDetected)
                isDetected = sqrDist <= detectSqr && IsInSight(toPlayer);
            // 어그로 시간이 끝났고, 놓치는 거리 밖이면 포기
            else if (aggroTimer <= 0f && sqrDist > loseRange * loseRange)
                isDetected = false;

            if (!isDetected)                                          state = State.Idle;
            else if (sqrDist <= data.attackRange * data.attackRange)  state = State.Attack;
            else                                                      state = State.Chase;
        }

        /// <summary>
        /// 대기 상태
        /// </summary>
        void HandleIdle()
        {
            agent.isStopped = true;
            anim.SetBool("HasTarget", false);
        }

        /// <summary>
        /// 추격 상태
        /// </summary>
        void HandleChase()
        {
            agent.isStopped = false;
            agent.SetDestination(player.transform.position);
            anim.SetBool("HasTarget", true);
        }
    
        /// <summary>
        /// 플레이어가 시야각 안에 있는지
        /// </summary>
        bool IsInSight(Vector3 toPlayer)
        {
            toPlayer.y = 0f;
            return Vector3.Angle(transform.forward, toPlayer) <= data.sightAngle * 0.5f;
        }

        /// <summary>
        /// 공격 구현
        /// </summary>
        void HandleAttack()
        {
            agent.isStopped = true;
            anim.SetBool("HasTarget", false);

            Vector3 dir = player.transform.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);

            if (attackTimer <= 0f)
                StartCoroutine(AttackRoutine());
        }

        /// <summary>
        /// 경고 발판 표시 → 차오름 → 판정 → 숨김
        /// </summary>
        IEnumerator AttackRoutine()
        {
            isAttacking = true;
            attackProgress = 0f;

            float length = data.attackRange;
            float width  = data.attackWidth;

            // 좀비 앞쪽에 박스 크기로 깔기
            if (attackIndicator != null)
            {
                attackIndicator.gameObject.SetActive(true);
                attackIndicator.localPosition = new Vector3(0f, 0.02f, length * 0.5f);
                attackIndicator.localScale    = new Vector3(width, length, 1f);
            }
            if (attackIndicatorFill != null) attackIndicatorFill.gameObject.SetActive(true);

            // 차오르기
            float t = 0f;
            while (t < data.attackWindup)
            {
                t += Time.deltaTime;
                attackProgress = Mathf.Clamp01(t / data.attackWindup);
                float fill = attackProgress * length;

                if (attackIndicatorFill != null)
                {
                    // 좀비 쪽에서 앞으로 자라도록
                    attackIndicatorFill.localPosition = new Vector3(0f, 0.03f, fill * 0.5f);
                    attackIndicatorFill.localScale    = new Vector3(width, fill, 1f);
                }
                yield return null;
            }

            // 판정
            if (IsPlayerInAttackBox()) { player.TakeDamage(damage); }

            HideIndicator();
            attackTimer = data.attackCooldown;
            attackProgress = 0f;
            isAttacking = false;
        }

        /// <summary>
        /// 플레이어가 좀비 앞의 박스 안에 있는지
        /// </summary>
        bool IsPlayerInAttackBox()
        {
            if (player == null) return false;

            Vector3 local = transform.InverseTransformPoint(player.transform.position);
            return Mathf.Abs(local.x) <= data.attackWidth * 0.5f
                && local.z >= 0f && local.z <= data.attackRange;
        }

        /// <summary>
        /// 공격 범위 숨기기
        /// </summary>
        void HideIndicator()
        {
            if (attackIndicator != null)     attackIndicator.gameObject.SetActive(false);
            if (attackIndicatorFill != null) attackIndicatorFill.gameObject.SetActive(false);
        }
        #endregion

        #region 드랍 아이템
        /// <summary>
        /// 확률에 따라 아이템 하나를 랜덤으로 떨굼
        /// </summary>
        void DropItem()
        {
            if (data.dropItems == null || data.dropItems.Length == 0) return;
            if (Random.value > data.dropChance) return;

            GameObject prefab = data.dropItems[Random.Range(0, data.dropItems.Length)];
            Vector3 pos = transform.position + Vector3.up * 0.6f; // 바닥에 묻히지 않게 살짝 위
            Instantiate(prefab, pos, Quaternion.identity);
        }
        #endregion

        #region 디버그
        void OnDrawGizmosSelected()
        {
            if (data == null) return;

            Vector3 pos = transform.position + Vector3.up * 0.05f; // 바닥에 묻히지 않게 살짝 위로

            // 감지 거리 (노랑)
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(pos, data.detectRange);

            // 놓치는 거리 (회색)
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(pos, data.detectRange * loseRangeMultiplier);

            // 공격 거리 (빨강)
            Gizmos.color = Color.red;
            Gizmos.matrix = transform.localToWorldMatrix; // 좀비 기준 좌표로 그리기
            Gizmos.DrawWireCube(new Vector3(0f, 0.05f, data.attackRange * 0.5f),
                                new Vector3(data.attackWidth, 0.01f, data.attackRange));
            Gizmos.matrix = Matrix4x4.identity;

            // 시야각 양쪽 경계선 (하늘색)
            float half = data.sightAngle * 0.5f;
            Vector3 leftDir  = Quaternion.AngleAxis(-half, Vector3.up) * transform.forward;
            Vector3 rightDir = Quaternion.AngleAxis( half, Vector3.up) * transform.forward;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pos, pos + leftDir  * data.detectRange);
            Gizmos.DrawLine(pos, pos + rightDir * data.detectRange);

        #if UNITY_EDITOR
            // 시야 부채꼴을 반투명하게 채우기 (에디터 전용 기능)
            UnityEditor.Handles.color = new Color(0f, 1f, 1f, 0.1f);
            UnityEditor.Handles.DrawSolidArc(pos, Vector3.up, leftDir, data.sightAngle, data.detectRange);
        #endif

            // 플레이 중: 플레이어까지 선 (발견하면 초록, 못 찾으면 흰색)
            if (Application.isPlaying && player != null)
            {
                Gizmos.color = isDetected ? Color.green : Color.white;
                Gizmos.DrawLine(pos, player.transform.position + Vector3.up * 0.05f);
            }
        }
        #endregion
    }
}
