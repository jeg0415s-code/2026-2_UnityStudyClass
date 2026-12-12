using UnityEngine;

[CreateAssetMenu(fileName = "Enemy Stats", menuName = "Data/Enemy", order = int.MaxValue)]
public class Data_EnemyStats : ScriptableObject
{
    [Header("체력")]
    public float hp;

    [Header("스탯")]
    public float damage;
    public float defense;

    [Header("이동 속도")]
    public float moveSpeed;

    [Header("AI")]
    [Tooltip("플레이어를 감지하는 거리")]
    public float detectRange = 10f;
    [Tooltip("시야각")]
    public float sightAngle = 80f;
    [Tooltip("공격받은 뒤 거리와 상관없이 쫓아가는 시간(초)")]
    public float aggroDuration = 5f;
    [Tooltip("공격을 시작하는 거리")]
    public float attackRange = 1.5f;
    [Tooltip("공격 간격(초)")]
    public float attackCooldown = 1.5f;
    [Tooltip("공격 범위 박스의 폭")]
    public float attackWidth = 1.5f;
    [Tooltip("경고 표시 후 공격까지 걸리는 시간")]
    public float attackWindup = 0.8f;
}
