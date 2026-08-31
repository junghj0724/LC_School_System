using UnityEngine;
using UnityEngine.UIElements;
using LC.Systems;

namespace LC.UI
{
    public class TimeUI : MonoBehaviour
    {
        private Label dayLabel;
        private Label timeLabel;
        private Label timeOfDayLabel;
        private Label goldLabel;
        private Label goldEffectLabel;
        [SerializeField] private GameObject scheduleUIObject;

        private Coroutine fadeCoroutine;

        public static TimeUI Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            var uiDocument = GetComponent<UIDocument>();
            var root = uiDocument.rootVisualElement;

            dayLabel = root.Q<Label>("DayLabel");
            timeLabel = root.Q<Label>("TimeLabel");
            timeOfDayLabel = root.Q<Label>("TimeOfDayLabel");
            goldLabel = root.Q<Label>("GoldLabel");
            goldEffectLabel = root.Q<Label>("GoldEffectLabel");

            var scheduleBtn = root.Q<Button>("ScheduleButton");
            if (scheduleBtn != null)
            {
                scheduleBtn.clicked += () => {
                    Debug.Log($"[TimeUI] ScheduleButton Clicked! scheduleUIObject: {scheduleUIObject?.name}, activeSelf: {scheduleUIObject?.activeSelf}");
                    if (scheduleUIObject != null)
                    {
                        bool nextState = !scheduleUIObject.activeSelf;
                        scheduleUIObject.SetActive(nextState);
                        Debug.Log($"[TimeUI] Set Schedule_UI active state to: {nextState}");
                    }
                };
            }

            if (dayLabel == null) Debug.LogError("TimeUI: DayLabel not found in UXML!");
            if (timeLabel == null) Debug.LogError("TimeUI: TimeLabel not found in UXML!");
            if (timeOfDayLabel == null) Debug.LogError("TimeUI: TimeOfDayLabel not found in UXML!");
            if (goldLabel == null) Debug.LogWarning("TimeUI: GoldLabel not found in UXML!");
            if (goldEffectLabel == null) Debug.LogWarning("TimeUI: GoldEffectLabel not found in UXML!");

            TrySubscribe();
            TrySubscribeGold();
        }

        private void TrySubscribe()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeChanged += UpdateTimeDisplay;
                TimeManager.Instance.OnTimeOfDayChanged += UpdateTimeOfDayDisplay;
                TimeManager.Instance.OnDayChanged += UpdateDayDisplay;

                Debug.Log("TimeUI: Successfully subscribed to TimeManager events.");

                // 초기값 설정
                UpdateTimeDisplay(TimeManager.Instance.currentHour, TimeManager.Instance.currentMinute);
                UpdateTimeOfDayDisplay(TimeManager.Instance.currentTimeOfDay);
                UpdateDayDisplay(TimeManager.Instance.currentDay);
            }
            else
            {
                Debug.LogWarning("TimeUI: TimeManager instance still not found in Start. Will retry...");
                Invoke(nameof(TrySubscribe), 0.5f);
            }
        }

        private void TrySubscribeGold()
        {
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.OnGoldChanged += HandleGoldChanged;
                UpdateGoldDisplay(CurrencyManager.Instance.currentGold);
            }
            else
            {
                Invoke(nameof(TrySubscribeGold), 0.5f);
            }
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeChanged -= UpdateTimeDisplay;
                TimeManager.Instance.OnTimeOfDayChanged -= UpdateTimeOfDayDisplay;
                TimeManager.Instance.OnDayChanged -= UpdateDayDisplay;
            }

            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.OnGoldChanged -= HandleGoldChanged;
            }
        }

        private void UpdateDayDisplay(int day)
        {
            Debug.Log($"TimeUI: Updating Day Display: {day}");
            if (dayLabel != null)
                dayLabel.text = TimeManager.Instance.GetDayString();
        }

        private void UpdateTimeDisplay(int hour, int minute)
        {
            if (timeLabel != null)
                timeLabel.text = TimeManager.Instance.GetTimeString();
        }

        private void UpdateTimeOfDayDisplay(TimeOfDay timeOfDay)
        {
            Debug.Log($"TimeUI: Updating TimeOfDay Display: {timeOfDay}");
            if (timeOfDayLabel != null)
                timeOfDayLabel.text = timeOfDay.ToString();
        }

        private void UpdateGoldDisplay(int gold)
        {
            if (goldLabel != null)
                goldLabel.text = gold.ToString();
        }

        private int accumulatedChange = 0;

        private void HandleGoldChanged(int currentGold, int changeAmount)
        {
            UpdateGoldDisplay(currentGold);

            if (goldEffectLabel == null) return;

            // 이미 골드 이펙트 코루틴이 실행 중인 경우 누적 계산
            if (fadeCoroutine != null)
            {
                // 부호가 같으면 누적(소모+소모, 획득+획득)하고, 다르면 새로운 변화량으로 초기화
                if (accumulatedChange == 0 || Mathf.Sign(accumulatedChange) == Mathf.Sign(changeAmount))
                {
                    accumulatedChange += changeAmount;
                }
                else
                {
                    accumulatedChange = changeAmount;
                }
                StopCoroutine(fadeCoroutine);
            }
            else
            {
                accumulatedChange = changeAmount;
            }

            if (accumulatedChange > 0)
            {
                goldEffectLabel.text = $"+{accumulatedChange}";
                goldEffectLabel.style.color = new StyleColor(new Color(0.18f, 0.8f, 0.44f)); // Emerald Green
            }
            else if (accumulatedChange < 0)
            {
                goldEffectLabel.text = $"-{Mathf.Abs(accumulatedChange)}";
                goldEffectLabel.style.color = new StyleColor(new Color(0.9f, 0.3f, 0.23f)); // Alizarin Red
            }
            else
            {
                goldEffectLabel.text = "";
                return;
            }

            fadeCoroutine = StartCoroutine(FadeEffectLabel());
        }

        private System.Collections.IEnumerator FadeEffectLabel()
        {
            goldEffectLabel.style.opacity = 1f;
            yield return new WaitForSeconds(1.5f);

            float elapsed = 0f;
            float duration = 0.5f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                goldEffectLabel.style.opacity = Mathf.Lerp(1f, 0f, elapsed / duration);
                yield return null;
            }
            goldEffectLabel.style.opacity = 0f;
            goldEffectLabel.text = "";
            accumulatedChange = 0;
            fadeCoroutine = null;
        }
    }
}
