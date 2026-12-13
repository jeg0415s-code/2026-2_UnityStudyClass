using UnityEngine;

[CreateAssetMenu(fileName = "Player Stats", menuName = "Data/Player", order = int.MaxValue)]
public class Data_PlayerStats : ScriptableObject
{
    [Header("체력")]
    public float hp;

    [Header("스태미나 (초)")]
    public float stamina;
    [Tooltip("달리는 중 초당 스태미나 사용량")]
    public float usePerStamina;
    [Tooltip("달리지 않을 때 초당 스태미나 충전량")]
    public float chargePerStamina;
    [Tooltip("스태미나를 다 쓴 뒤, 이 비율(0~1)만큼 다시 차야 달릴 수 있음")]
    [Range(0f, 1f)] public float sprintRecoverRatio = 0.3f;

    [Header("스탯")]
    public float damage;
    public float defense;

    [Header("이동 속도")]
    public float moveSpeed;
    public float sprintSpeed;

    [Header("무기")]
    public int maxBulletCount;
}
