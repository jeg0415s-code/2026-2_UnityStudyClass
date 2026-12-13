namespace Zombie.Core
{
    /// <summary>
    /// 상점에서 살 수 있는 업그레이드 종류
    /// </summary>
    public enum UpgradeType
    {
        Ammo,      // 시작 시 최대 총알 수
        Damage,    // 공격력
        Defense,   // 방어력
        Health     // 최대 체력
    }

    /// <summary>
    /// 업그레이드 가격 / 증가량 / 최대 구매 횟수 표.
    /// 상점(ShopUI)과 플레이어(PlayerController)가 같은 값을 쓰도록 한곳에 모아 둠.
    /// </summary>
    public static class UpgradeTable
    {
        /// <summary> 모든 업그레이드의 최대 구매 횟수 </summary>
        public const int MaxCount = 5;

        /// <summary> 1회 구매 가격 (코인) </summary>
        public static int GetPrice(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Ammo:    return 12;
                case UpgradeType.Damage:  return 5;
                case UpgradeType.Defense: return 5;
                case UpgradeType.Health:  return 15;
                default:                  return 0;
            }
        }

        /// <summary> 1회 구매당 증가량 </summary>
        public static float GetAmount(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Ammo:    return 10f;
                case UpgradeType.Damage:  return 3f;
                case UpgradeType.Defense: return 3f;
                case UpgradeType.Health:  return 10f;
                default:                  return 0f;
            }
        }
    }
}
