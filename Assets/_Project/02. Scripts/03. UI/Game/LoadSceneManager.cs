using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zombie.UI
{
    /// <summary>
    /// 씬 전환을 위한 매니저.
    /// </summary>
    public class LoadSceneManager : MonoBehaviour
    {
        #region 버튼 함수
        /// <summary>
        /// 씬 이동 버튼
        /// </summary>
        public void LoadSceneButton(string name)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(name);
        }

        /// <summary>
        /// 게임종료 버튼
        /// </summary>
        public void ExitButton()
        {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
        }
        #endregion
    }
}
