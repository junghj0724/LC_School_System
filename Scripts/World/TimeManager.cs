using System;
using UnityEngine;
using UnityEngine.Events;
using LC.Systems;

namespace LC.Systems
{
    public enum TimeOfDay
    {
        Morning,    // 06:00 - 09:00
        Meal1,      // 09:00 - 10:00
        Afternoon,  // 10:00 - 13:00
        Meal2,      // 13:00 - 14:00
        Evening,    // 14:00 - 17:00
        Night       // 17:00 - 22:00
    }

    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Header("World Time Reference")]
        public WorldTime m_time;
        public UnityEvent<int> OnHourChanged = new();

        public event Action<int, int> OnTimeChanged;
        public event Action<TimeOfDay> OnTimeOfDayChanged;
        public event Action<int> OnDayChanged;

        // Properties mapped directly to WorldTime
        public int currentDay => m_time != null ? m_time.day : 1;
        public int currentHour => m_time != null ? WorldTime.Hour : 6;
        public int currentMinute => m_time != null ? WorldTime.Minutes : 0;
        public int currentWeek => ((currentDay - 1) / 7) + 1;

        public TimeOfDay currentTimeOfDay;
        private bool isPaused = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (m_time != null)
            {
                // 이미 다른 씬에서 시간 데이터가 초기화되었었는지 체크 (씬 전환 간의 시간 데이터 리셋 방지)
                bool isAlreadyInitialized = WorldTime.IsInitialized;
                
                m_time.Init();
                
                if (!isAlreadyInitialized)
                {
                    m_time.SetTime(WorldTime.StartHour * 60); // 게임 최초 시작 시에만 오전 6시로 초기화
                }
                
                m_time.Start();
            }

            // 최초 로딩 시 OnTimeOfDayChanged 이벤트가 오발행되어 NPC가 즉시 이동하는 것을 방지
            int hour = currentHour;
            if (hour >= 6 && hour < 9) currentTimeOfDay = TimeOfDay.Morning;
            else if (hour >= 9 && hour < 10) currentTimeOfDay = TimeOfDay.Meal1;
            else if (hour >= 10 && hour < 13) currentTimeOfDay = TimeOfDay.Afternoon;
            else if (hour >= 13 && hour < 14) currentTimeOfDay = TimeOfDay.Meal2;
            else if (hour >= 14 && hour < 17) currentTimeOfDay = TimeOfDay.Evening;
            else currentTimeOfDay = TimeOfDay.Night;

            UpdateCurrentTimeOfDay();
        }

        private void Update()
        {
            if (isPaused || m_time == null) return;

            int prevH = WorldTime.Hour;
            int prevM = WorldTime.Minutes;
            int prevD = m_time.day;

            // Tick WorldTime
            m_time.Tick(Time.deltaTime);

            // Handle school-style 22:00 skip to 6:00 AM of next day
            if (WorldTime.Hour >= 22)
            {
                // Warp to 6:00 AM
                m_time.SetTime(WorldTime.StartHour * 60);

                // Advance day
                bool isWeekEnding = (m_time.day % 7 == 1);
                m_time.day++;

                // Handle Quarter rollover if days exceed DaysOfQuater (91 days)
                if (m_time.day > WorldTime.DaysOfQuater)
                {
                    m_time.day = 1;
                    m_time.quater++;
                    if (m_time.quater > WorldTime.QuatersOfYear)
                    {
                        m_time.quater = 1;
                        m_time.year++;
                    }
                }

                // Handle week transition in ScheduleManager
                if (isWeekEnding && ScheduleManager.Instance != null)
                {
                    ScheduleManager.Instance.TransitionToNextWeek();
                }

                OnDayChanged?.Invoke(m_time.day);
                
                // Force notify UI / character scripts of time leap
                OnTimeChanged?.Invoke(WorldTime.Hour, WorldTime.Minutes);
                UpdateCurrentTimeOfDay();
                OnHourChanged.Invoke(WorldTime.Hour);

                return;
            }

            // Normal time change detection
            if (WorldTime.Hour != prevH || WorldTime.Minutes != prevM)
            {
                OnTimeChanged?.Invoke(WorldTime.Hour, WorldTime.Minutes);
                UpdateCurrentTimeOfDay();
            }

            // Fire hour changed event for village systems
            if (prevH != WorldTime.Hour)
            {
                OnHourChanged.Invoke(WorldTime.Hour);
            }
        }

        private void UpdateCurrentTimeOfDay()
        {
            TimeOfDay nextTimeOfDay;
            int hour = currentHour;

            if (hour >= 6 && hour < 9) nextTimeOfDay = TimeOfDay.Morning;
            else if (hour >= 9 && hour < 10) nextTimeOfDay = TimeOfDay.Meal1;
            else if (hour >= 10 && hour < 13) nextTimeOfDay = TimeOfDay.Afternoon;
            else if (hour >= 13 && hour < 14) nextTimeOfDay = TimeOfDay.Meal2;
            else if (hour >= 14 && hour < 17) nextTimeOfDay = TimeOfDay.Evening;
            else nextTimeOfDay = TimeOfDay.Night;

            if (nextTimeOfDay != currentTimeOfDay)
            {
                currentTimeOfDay = nextTimeOfDay;
                OnTimeOfDayChanged?.Invoke(currentTimeOfDay);
                Debug.Log($"Time of Day Changed: {currentTimeOfDay}");
            }
        }

        public void SetPaused(bool paused)
        {
            isPaused = paused;
            if (m_time != null)
            {
                if (paused) m_time.Pause();
                else m_time.Resume(1f);
            }
        }

        public float timeScale
        {
            get => m_time != null ? m_time.timescale : 0f;
            set
            {
                if (m_time != null) m_time.timescale = value;
            }
        }

        public string GetTimeString() => $"{currentHour:D2}:{currentMinute:D2}";

        public string GetDayString()
        {
            DayOfWeek day = (DayOfWeek)(((int)DayOfWeek.Monday + (currentDay - 1)) % 7);
            return $"Week {currentWeek} - {day}";
        }
    }
}