using UnityEngine;

// 사용법:
// Main Camera에 붙입니다.
// Target이 비어 있으면 시작 시 PlayerController2D를 찾아 따라갑니다.
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;

    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Min(0f)]
    [SerializeField] private float smoothTime = 0.12f;

    private Vector3 velocity;

    private void Start()
    {
        if (target == null)
        {
            if (PlayerController2D.Instance != null)
            {
                target = PlayerController2D.Instance.transform;
            }
            else
            {
                PlayerController2D player = FindFirstObjectByType<PlayerController2D>();
                if (player != null)
                {
                    target = player.transform;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            if (PlayerController2D.Instance != null)
            {
                target = PlayerController2D.Instance.transform;
            }
            else
            {
                return;
            }
        }

        Vector3 targetPosition = target.position + offset;

        if (smoothTime <= 0f)
        {
            transform.position = targetPosition;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
    }
}
