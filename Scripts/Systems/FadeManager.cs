using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace LC.Systems
{
    public class FadeManager : MonoBehaviour
    {
        public static FadeManager Instance { get; private set; }

        private UnityEngine.UI.Image fadeImage;
        private bool isFading = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                CreateFadeUI();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void CreateFadeUI()
        {
            // 1. Create Canvas Game Object
            GameObject canvasGo = new GameObject("FadeCanvas");
            canvasGo.transform.SetParent(this.transform);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999; // Render on top of everything

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // 2. Create Black Screen Image Game Object
            GameObject imageGo = new GameObject("FadeImage");
            imageGo.transform.SetParent(canvasGo.transform);

            fadeImage = imageGo.AddComponent<UnityEngine.UI.Image>();
            fadeImage.color = new Color(0f, 0f, 0f, 0f); // Start completely transparent
            fadeImage.raycastTarget = false; // Do not block raycasts initially

            // Fill the whole screen
            RectTransform rect = imageGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Transitions to target scene with Fade Out and Fade In effects.
        /// </summary>
        public void FadeAndLoadScene(string sceneName, float duration = 0.5f)
        {
            if (isFading) return;
            StartCoroutine(FadeAndLoadSceneRoutine(sceneName, duration));
        }

        private IEnumerator FadeAndLoadSceneRoutine(string sceneName, float duration)
        {
            isFading = true;

            // 1. Fade Out (Fade to Black)
            yield return StartCoroutine(FadeRoutine(0f, 1f, duration));

            // 2. Load Target Scene Async
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            // Move player to spawn point in the loaded scene
            MovePlayerToSpawnPoint();

            // Small delay to let the scene fully initialize and render its first frame
            yield return new WaitForSeconds(0.1f);

            // 3. Fade In (Restore Screen)
            yield return StartCoroutine(FadeRoutine(1f, 0f, duration));

            isFading = false;
        }

        private void MovePlayerToSpawnPoint()
        {
            GameObject spawnPoint = GameObject.Find("SpawnPoint");
            PlayerController2D player = FindFirstObjectByType<PlayerController2D>();

            if (player != null)
            {
                if (spawnPoint != null)
                {
                    player.transform.position = spawnPoint.transform.position;
                    
                    Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        rb.position = spawnPoint.transform.position;
                        rb.linearVelocity = Vector2.zero;
                    }
                    Debug.Log($"[FadeManager] Moved player to SpawnPoint at {spawnPoint.transform.position}");
                }
                else
                {
                    Debug.LogWarning("[FadeManager] SpawnPoint not found in the loaded scene.");
                }
            }
        }

        private IEnumerator FadeRoutine(float startAlpha, float targetAlpha, float duration)
        {
            float elapsed = 0f;
            
            // Block user input while fading (e.g. clicks behind the black screen)
            fadeImage.raycastTarget = true;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                fadeImage.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }

            fadeImage.color = new Color(0f, 0f, 0f, targetAlpha);

            // Unblock raycast targets if screen is completely transparent
            if (targetAlpha <= 0f)
            {
                fadeImage.raycastTarget = false;
            }
        }
    }
}
