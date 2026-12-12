using UnityEngine;

using Zombie.Character;

namespace Zombie.Character
{
    /// <summary>
    /// 플레이어 총알 컨트롤러
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BulletController : MonoBehaviour
    {
        #region 변수
        [Header("총알 세팅")]
        [Tooltip("총알 속도")]
        [SerializeField] private float speed = 1500f;
        [Tooltip("총알이 어디에도 맞지 않았을 시 지속 시간")]
        [SerializeField] private float lifeTime = 3f;

        [Header("피격 판정")]
        [Tooltip("총알 판정 반지름")]
        [SerializeField] private float hitRadius = 0.2f;
        [Tooltip("총알이 맞을 수 있는 레이어 (Player, Bullet 레이어는 빼기)")]
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("프리팹")]
        [SerializeField] private GameObject hitEffect = null;

        // 매개변수
        private Rigidbody rb;

        private float damage;

        private Vector3 lastPos;
        #endregion

        #region 유니티 메서드
        void OnEnable()
        {
            Destroy(this.gameObject, lifeTime);
        }

        void OnDisable() {}

        void Start()
        {
            if (rb == null) { rb = GetComponent<Rigidbody>(); }
            if (rb == null) { Debug.LogError($"{gameObject.name}에 Rigidbody 컴포넌트가 없습니다."); }

            rb.linearVelocity = transform.up * speed;
            lastPos = rb.position;
        }

        void FixedUpdate()
        {
            Vector3 current = rb.position;
            Vector3 delta = current - lastPos;
            float dist = delta.magnitude;

            if (dist > 0f &&
                Physics.SphereCast(lastPos, hitRadius, delta / dist, out RaycastHit hit,
                                dist, hitLayers, QueryTriggerInteraction.Ignore))
            {
                OnHit(hit.collider);
                return;
            }

            lastPos = current;
        }
        #endregion

        #region 초기화
        /// <summary>
        /// 값 초기화
        /// </summary>
        public void Init(float damage) => this.damage = damage;
        #endregion

        #region 충돌 판정
        /// <summary>
        /// 총알의 충돌 판정
        /// </summary>
        void OnHit(Collider col)
        {
            EnemyController enemy = col.GetComponentInParent<EnemyController>();
            if (enemy != null) { enemy.TakeDamage(damage); }

            Destroy(gameObject);
        }
        #endregion

        #region 디버그
        /// <summary>
        /// 피격 범위 디버그
        /// </summary>
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, hitRadius);
        }
        #endregion
    }
}
