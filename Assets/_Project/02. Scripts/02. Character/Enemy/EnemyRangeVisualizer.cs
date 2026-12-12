using UnityEngine;

namespace Zombie.Character
{
    /// <summary>
    /// 적의 공격 타이밍을 게임 화면에 선으로 표시.
    /// 공격 경고 중에만 박스가 보이고, 안쪽 선이 앞쪽 끝에 닿는 순간 공격이 들어간다.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyRangeVisualizer : MonoBehaviour
    {
        #region 변수
        [Header("표시 설정")]
        [SerializeField] private bool show = true;
        [Tooltip("선 머티리얼 (비우면 기본 머티리얼 사용)")]
        [SerializeField] private Material lineMaterial;
        [SerializeField] private float lineWidth = 0.05f;
        [Tooltip("공격이 들어간 순간 번쩍이는 시간")]
        [SerializeField] private float hitFlashTime = 0.15f;

        [Header("색상")]
        [Tooltip("경고 시작 색")]
        [SerializeField] private Color warnColor = Color.yellow;
        [Tooltip("공격 직전 색")]
        [SerializeField] private Color attackColor = Color.red;
        [Tooltip("공격이 들어간 순간 색")]
        [SerializeField] private Color hitColor = Color.white;

        // 매개변수
        private EnemyController enemy;
        private LineRenderer boxLine, sweepLine;

        private bool wasAttacking;
        private float lastProgress;
        private float flashTimer;

        private const float lineHeight = 0.05f; // 바닥에 묻히지 않게 살짝 위로
        #endregion

        #region 유니티 메서드
        void Start()
        {
            enemy = GetComponent<EnemyController>();
            if (lineMaterial == null) { lineMaterial = new Material(Shader.Find("Sprites/Default")); }

            boxLine   = CreateLine("Attack Box", true);
            sweepLine = CreateLine("Attack Sweep", false);
            SetVisible(false);
        }

        void LateUpdate()
        {
            Data_EnemyStats data = enemy.Data;
            if (!show || data == null) { SetVisible(false); return; }

            bool isAttacking = enemy.IsAttacking;

            // 경고가 끝까지 차고 공격이 끝난 순간 → 번쩍임 시작
            if (wasAttacking && !isAttacking && lastProgress >= 0.99f)
                flashTimer = hitFlashTime;

            wasAttacking = isAttacking;
            lastProgress = enemy.AttackProgress;

            if (isAttacking)
            {
                DrawWarning(data, enemy.AttackProgress);
            }
            else if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                DrawHitFlash(data);
            }
            else
            {
                SetVisible(false);
            }
        }
        #endregion

        #region 공격 타이밍 표시
        /// <summary>
        /// 자식 오브젝트로 LineRenderer 생성
        /// </summary>
        LineRenderer CreateLine(string lineName, bool loop)
        {
            GameObject go = new GameObject(lineName);
            go.transform.SetParent(transform, false);

            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;   // 좀비를 따라 같이 움직이고 회전함
            line.loop = loop;
            line.material = lineMaterial;
            line.startWidth = line.endWidth = lineWidth;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        void SetVisible(bool visible)
        {
            boxLine.enabled = visible;
            sweepLine.enabled = visible;
        }

        /// <summary>
        /// 경고 중: 박스 테두리 + 좀비 쪽에서 앞으로 밀려나가는 선.
        /// 선이 박스 앞쪽 끝에 닿는 순간 공격 판정.
        /// </summary>
        void DrawWarning(Data_EnemyStats data, float progress)
        {
            boxLine.enabled = true;
            sweepLine.enabled = true;

            float w = data.attackWidth * 0.5f;
            float l = data.attackRange;
            Color c = Color.Lerp(warnColor, attackColor, progress);

            DrawBox(w, l, c, lineWidth);

            float z = progress * l;
            sweepLine.positionCount = 2;
            sweepLine.SetPosition(0, new Vector3(-w, lineHeight, z));
            sweepLine.SetPosition(1, new Vector3( w, lineHeight, z));
            sweepLine.startColor = sweepLine.endColor = c;
        }

        /// <summary>
        /// 공격이 들어간 순간: 박스를 굵고 밝게 번쩍임
        /// </summary>
        void DrawHitFlash(Data_EnemyStats data)
        {
            boxLine.enabled = true;
            sweepLine.enabled = false;

            DrawBox(data.attackWidth * 0.5f, data.attackRange, hitColor, lineWidth * 2f);
        }

        /// <summary>
        /// 좀비 앞쪽 사각형
        /// </summary>
        void DrawBox(float halfWidth, float length, Color color, float width)
        {
            boxLine.positionCount = 4;
            boxLine.SetPosition(0, new Vector3(-halfWidth, lineHeight, 0f));
            boxLine.SetPosition(1, new Vector3(-halfWidth, lineHeight, length));
            boxLine.SetPosition(2, new Vector3( halfWidth, lineHeight, length));
            boxLine.SetPosition(3, new Vector3( halfWidth, lineHeight, 0f));
            boxLine.startColor = boxLine.endColor = color;
            boxLine.startWidth = boxLine.endWidth = width;
        }
        #endregion
    }
}
