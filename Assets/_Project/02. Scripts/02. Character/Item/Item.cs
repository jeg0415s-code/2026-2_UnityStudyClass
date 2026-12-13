using UnityEngine;

namespace Zombie.Character
{
    public enum ItemType { Heal, Ammo, Damage, Defense, Coin }

    /// <summary>
    /// 드롭 아이템.
    /// 플레이어가 닿으면 스탯을 올리고 사라짐.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(AudioSource))]
    public class Item : MonoBehaviour
    {
        #region 변수
        [Header("아이템 세팅")]
        [SerializeField] private ItemType type = ItemType.Heal;
        [Tooltip("회복량 / 탄약 수 / 공격력·방어력 증가량")]
        [SerializeField] private float amount = 20f;
        [Tooltip("먹지 않으면 사라지는 시간")]
        [SerializeField] private float lifeTime = 20f;

        [Header("연출")]
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float bobHeight = 0.15f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private AudioClip pickUpSFX;

        // 매개변수
        private AudioSource audio;

        private Vector3 startPos;
        #endregion

        #region 유니티 메서드
        void Start()
        {
            audio = GetComponent<AudioSource>();
            if (audio == null) { Debug.LogError($"{gameObject.name}에 AudioSource 컴포넌트가 없습니다."); }

            startPos = transform.position;
            Destroy(gameObject, lifeTime);
        }

        void Update()
        {
            // 아이템 애니메이션
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }

        void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            if (audio != null) { audio.PlayOneShot(pickUpSFX); }

            Apply(player);
            Destroy(gameObject);
        }
        #endregion

        #region 아이템 효과
        void Apply(PlayerController player)
        {
            switch (type)
            {
                case ItemType.Heal:    player.Heal(amount);              break;
                case ItemType.Ammo:    player.AddAmmo((int)amount);      break;
                case ItemType.Damage:  player.ChangeDamage(amount);      break;
                case ItemType.Defense: player.ChangeDefense(amount);     break;
                case ItemType.Coin:    player.AddCoin((int)amount);      break;
            }
        }
        #endregion
    }
}
