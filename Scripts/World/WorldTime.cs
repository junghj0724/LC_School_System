using System;
using UnityEngine;

[Serializable]
public class WorldTime
{
    [Range(StartYear, MaxOfYear)] public int year = StartYear;  // 현재 년도 [ n ~ 9999 ]
    [Range(1, QuatersOfYear)] public int quater = 1;        // 현재 분기 [ 1 ~ 4 ]
    [Range(1, DaysOfQuater)] public int day = 1;           // 현재 일
    [Range(0f, MinutesOfDay)] public float timeofday = StartHour * 60f;  // 현재 시간 (min) [ 0.0 ~ 1440.0 ] (오전 6시 시작)
    public float timescale = 1f;                                 // 시간 흐름 속도 (0.0 == 정지)

    // ----- ----- Managed ----- -----
    public void Tick(float deltaTime) => timeofday = Mathf.Clamp(timeofday + deltaTime * timescale * (10f / 60f), 0f, MinutesOfDay);
    public void SetTime(int t) => timeofday = t;
    public void Pause() => timescale = 0f;
    public void Start() => Resume(1f);
    public void Resume(float scale) => timescale = scale;

    // ----- ----- Properties (static) ----- -----
    public static int Year => Instance != null ? Instance.year : StartYear;
    public static int Quater => Instance != null ? Instance.quater : 1;
    public static int Day => Instance != null ? Instance.day : 1;
    public static float TimeOfDay => Instance != null ? Instance.timeofday : StartHour * 60f;
    public static float TimeScale => Instance != null ? Instance.timescale : 0f;

    public static int Hour => (int)(TimeOfDay / 60);
    public static int Hour12 => Hour % 12 == 0 ? 12 : Hour % 12; // 0시는 12시로 표시
    public static int Minutes => (int)(TimeOfDay % 60);

    public static DayOfWeek DayOfWeek => (DayOfWeek)((Day - 1) % 7);
    public static string DayOfWeekString
    {
        get
        {
            return DayOfWeek switch
            {
                DayOfWeek.Sunday => "일",
                DayOfWeek.Monday => "월",
                DayOfWeek.Tuesday => "화",
                DayOfWeek.Wednesday => "수",
                DayOfWeek.Thursday => "목",
                DayOfWeek.Friday => "금",
                DayOfWeek.Saturday => "토",
                _ => string.Empty,
            };
        }
    }


    public static bool IsPaused => Mathf.CeilToInt(TimeScale) == 0;
    public static bool IsDayEnded => Mathf.FloorToInt(TimeOfDay) == MinutesOfDay;

    public static bool IsInitialized => Instance != null;

    // ----- ----- Constants ----- -----
    public const int MinutesOfDay = 1440;   // 하루의 max time 값
    public const int DaysOfQuater = 91; // 쿼터의 max day 값 ( 91.25f )
    public const int QuatersOfYear = 4; // 1년의 max quater 값

    public const int MaxOfYear = 9999;  // 최대 년도 값
    public const int StartYear = 192;   // 시작 년도

    public const int StartHour = 6; // 시작 시간 (오전 6시)

    // ----- ----- Init ----- -----
    private static WorldTime Instance { get; set; }
    public void Init()
    {
        if (Instance == null)
        {
            Instance = this;
            Application.quitting += Dispose; // 종료 이벤트를 구독
        }
        else Debug.LogWarning("WorldTime을 여러 번 할당 중입니다.");
    }
    private void Dispose()
    {
        Application.quitting -= Dispose; // 종료 이벤트 구독 해제
        Instance = null;
    }

}