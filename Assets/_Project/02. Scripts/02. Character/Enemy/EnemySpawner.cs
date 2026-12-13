using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Zombie.Core;

namespace Zombie.Character
{
    public class EnemySpawner : MonoBehaviour
    {
        #region 변수
        [Header("컴포넌트")]
        [Tooltip("게임 라운드 데이터 SO")]
        [SerializeField] private Data_Wave data = null;

        [Header("좀비 셋업")]
        public GameObject enemyPrefab;
        [Tooltip("소환할 적 데이터")]
        [SerializeField] private Data_EnemyStats[] enemyDatas;
        [Tooltip("적을 소환할 위치들")]
        [SerializeField] private Transform[] spawnPoints;

        // 매개변수
        private List<EnemyController> enemies = new List<EnemyController>();
        
        private GameManager gameManager;

        private int zombieCount = 0;
        private int wave;
        #endregion

        #region 유니티 메서드
        void Start()
        {
            gameManager = GameManager.Instance;
            if (gameManager == null) { Debug.LogError("GameManager가 없습니다. 씬에 Managers가 있는지 확인하세요."); }

            if (data == null) { Debug.LogError($"{gameObject.name}에 Data_Wave가 할당되지않았습니다."); }
        }

        void Update()
        {
            if (gameManager != null && gameManager.IsGameOver) return;

            if (enemies.Count <= 0 && wave < data.maxWaveCount)
            {
                SpawnWave();
            }

            if (enemies.Count <= 0 && wave >= data.maxWaveCount)
            {
                wave = data.maxWaveCount;
                gameManager.GameClear();
            }
        }
        #endregion

        #region 적 소환
        void SpawnWave()
        {
            wave++;
            gameManager.AddWave();

            int spawnCount = 0;
            if (wave == 1)
            {
                spawnCount = data.standardEnemyCount;
            }
            else
            {
                var increaseCount = 1 + (data.increaseEnemyCount * (wave - 1));
                spawnCount = Mathf.RoundToInt(data.standardEnemyCount * increaseCount);
            }

            for (int i = 0; i < spawnCount; i++)
            {
                CreateEnemy();
            }
        }

        void CreateEnemy()
        {
            Data_EnemyStats enemyData = enemyDatas[Random.Range(0, enemyDatas.Length)];

            Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];

            GameObject createdEnemy = Instantiate(enemyPrefab,
            spawnPoint.position,
            spawnPoint.rotation);

            EnemyController enemy = createdEnemy.GetComponent<EnemyController>();
            enemy.SetUp(enemyData);

            enemies.Add(enemy);

            enemy.OnDeath += () => enemies.Remove(enemy);
        }
        #endregion
    }
}
