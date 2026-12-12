namespace Zombie.Character
{
    /// <summary>
    /// 캐릭터에 필수로 들어가는 인터페이스
    /// </summary>
    public interface ICharacter
    {
        /// <summary> 체력을 충전하는 메서드 </summary>
        void Heal(float amount);
        /// <summary> 데미지를 받는 메서드 </summary>
        void TakeDamage(float amount);
        /// <summary> 캐릭터가 주는 데미지 값을 변동 해주는 메서드 </summary>
        void ChangeDamage(float amount);
        /// <summary> 캐릭터의 방어력 값을 변동 해주는 메서드 </summary>
        void ChangeDefense(float amount);
        /// <summary> 캐릭터의 죽음을 관리하는 메서드 </summary>
        void Die();
    }
}
