using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Zombie.UI
{
    /// <summary>
    /// 슬라이더 값을 텍스트로 표시 (예: 100%, 0.10)
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class SliderValueText : MonoBehaviour
    {
        public enum Format
        {
            Percent,   // 최소~최대를 0~100%로 표시
            Decimal    // 값을 그대로 소수로 표시
        }

        #region 변수
        [SerializeField] private Slider slider;
        [SerializeField] private Format format = Format.Percent;
        [Tooltip("Decimal일 때 표시 형식")]
        [SerializeField] private string decimalFormat = "0.00";

        private TextMeshProUGUI text;
        #endregion

        #region 유니티 메서드
        void Awake()
        {
            text = GetComponent<TextMeshProUGUI>();
        }

        void OnEnable()
        {
            if (slider == null) return;

            slider.onValueChanged.AddListener(UpdateText);
            UpdateText(slider.value);
        }

        void OnDisable()
        {
            if (slider != null) { slider.onValueChanged.RemoveListener(UpdateText); }
        }
        #endregion

        #region 텍스트
        void UpdateText(float value)
        {
            if (format == Format.Percent)
            {
                float ratio = Mathf.InverseLerp(slider.minValue, slider.maxValue, value);
                text.text = $"{Mathf.RoundToInt(ratio * 100f)}%";
            }
            else
            {
                text.text = value.ToString(decimalFormat);
            }
        }
        #endregion
    }
}
