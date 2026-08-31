using UnityEngine;

namespace LC.Systems
{
    public class ScenePortal : MonoBehaviour
    {
        [Header("Target Scene Configuration")]
        [Tooltip("이동하고자 하는 대상 씬의 이름입니다 (예: School_Internal)")]
        public string targetSceneName;

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Trigger transition only when the Player object enters the trigger area
            if (other.CompareTag("Player"))
            {
                Debug.Log($"Transitioning to scene with fade: {targetSceneName}");
                
                if (FadeManager.Instance != null)
                {
                    FadeManager.Instance.FadeAndLoadScene(targetSceneName);
                }
                else
                {
                    // Fallback to direct load if FadeManager is not present
                    UnityEngine.SceneManagement.SceneManager.LoadScene(targetSceneName);
                }
            }
        }
    }
}
