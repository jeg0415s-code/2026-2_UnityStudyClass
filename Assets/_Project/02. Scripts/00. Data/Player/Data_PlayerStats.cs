using UnityEngine;

[CreateAssetMenu(fileName = "Player Stats", menuName = "Data/Player", order = int.MaxValue)]
public class Data_PlayerStats : ScriptableObject
{
    [Header("플레이어 능력치")]
    public float hp;
    public float stamina;
    public float attackDamage;
    public float defense;
    public int maxBulletCount;

    [Header("플레이어 설정값")]
    public float moveSpeed;
    public float sprintSpeed;
    public float rotationSpeed;
}
