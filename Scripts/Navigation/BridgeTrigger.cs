using UnityEngine;

namespace LC.Navigation
{
    public class BridgeTrigger : MonoBehaviour
    {
        private Collider2D[] riverColliders;

        private void Start()
        {
            // School-River 타일맵의 모든 콜라이더를 찾습니다.
            GameObject riverGo = GameObject.Find("School-River");
            if (riverGo != null)
            {
                riverColliders = riverGo.GetComponents<Collider2D>();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 플레이어나 학생 캐릭터가 들어왔을 때 강물 콜라이더들과의 충돌을 무시합니다.
            if (riverColliders != null && (other.CompareTag("Player") || other.GetComponent<LC.Character.StudentController>() != null))
            {
                var charCollider = other.GetComponent<Collider2D>();
                if (charCollider != null)
                {
                    foreach (var riverCollider in riverColliders)
                    {
                        if (riverCollider != null)
                        {
                            Physics2D.IgnoreCollision(charCollider, riverCollider, true);
                        }
                    }
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            // 다리를 벗어날 때 충돌을 다시 복구합니다.
            if (riverColliders != null && (other.CompareTag("Player") || other.GetComponent<LC.Character.StudentController>() != null))
            {
                var charCollider = other.GetComponent<Collider2D>();
                if (charCollider != null)
                {
                    foreach (var riverCollider in riverColliders)
                    {
                        if (riverCollider != null)
                        {
                            Physics2D.IgnoreCollision(charCollider, riverCollider, false);
                        }
                    }
                }
            }
        }
    }
}
