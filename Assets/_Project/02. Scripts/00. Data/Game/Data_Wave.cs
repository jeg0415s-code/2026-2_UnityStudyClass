using UnityEngine;

[CreateAssetMenu(fileName = "Wave Data", menuName = "Data/Game", order = int.MaxValue)]
public class Data_Wave : ScriptableObject
{
    [Header("게임 세팅")]
    [Tooltip("게임 최대 라운드 수")]
    public int maxWaveCount;
    [Tooltip("기본 적 스폰 수")]
    public int standardEnemyCount;
    [Tooltip("웨이브 마다 늘어날 적의 수 (배율)")]
    public float increaseEnemyCount;
}
