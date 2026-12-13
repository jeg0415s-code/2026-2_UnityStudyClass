using UnityEngine;
using UnityEngine.UI;

using Zombie.Character;

namespace Zombie.UI
{
    /// <summary>
    /// 적 HP바 컨트롤러.
    /// </summary>
    public class EnemyHpBar : MonoBehaviour
    {
        #region 변수
        [Header("UI 오브젝트")]
        [SerializeField] private Slider hpBar;

        // 매개변수
        private EnemyController enemyController;
        #endregion

        #region 유니티 메서드
        void OnEnable() {}

        void OnDisable() {}

        void Start()
        {
            enemyController = GetComponentInParent<EnemyController>();
            if (enemyController == null) { Debug.LogError($"{gameObject.name} 부모 오브젝트에 EnemyController가 없습니다."); }
        }

        void Update()
        {
            hpBar.value = enemyController.HpRatio;
            
            if (Camera.main != null) { transform.forward = Camera.main.transform.forward; }
        }
        #endregion
    }
}
