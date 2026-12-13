using UnityEngine;

namespace Zombie.Character
{
    /// <summary>
    /// 총알 연출 전용. 총구에서 목표 지점까지 날아가고 도착하면 사라짐.
    /// 실제 판정은 PlayerController가 조준선 Raycast로 처리함.
    /// </summary>
    public class BulletController : MonoBehaviour
    {
        #region 변수
        [Header("총알 세팅")]
        [Tooltip("눈에 보이는 총알 속도 (m/s)")]
        [SerializeField] private float speed = 300f;
        [Tooltip("혹시 도착하지 못했을 때 사라지는 시간")]
        [SerializeField] private float lifeTime = 3f;

        // 매개변수
        private Vector3 endPoint;
        private bool initialized;
        #endregion

        #region 유니티 메서드
        void OnEnable()
        {
            Destroy(gameObject, lifeTime);
        }

        void Update()
        {
            if (!initialized) return;

            transform.position = Vector3.MoveTowards(transform.position, endPoint, speed * Time.deltaTime);

            // 목표 지점에 도착하면 제거
            if ((transform.position - endPoint).sqrMagnitude < 0.0001f)
                Destroy(gameObject);
        }
        #endregion

        #region 초기화
        /// <summary>
        /// 날아갈 목표 지점 설정
        /// </summary>
        public void Init(Vector3 endPoint)
        {
            this.endPoint = endPoint;
            initialized = true;
        }
        #endregion
    }
}
