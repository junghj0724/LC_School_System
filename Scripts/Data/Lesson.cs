using UnityEngine;

namespace LC.Data
{
    public enum ActivityType
    {
        Class,         // 수업
        SelfStudy,     // 자습
        PartTimeJob,   // 아르바이트
        Rest,          // 휴식
        Play           // 여가/놀이
    }

    [CreateAssetMenu(fileName = "New Lesson", menuName = "LC/Lesson")]
    public class Lesson : ScriptableObject
    {
        public string lessonName;
        [TextArea] public string description;
        public Sprite icon;
        public string subjectType; // 예: 기사, 요리사

        [Header("Activity Settings")]
        public ActivityType activityType = ActivityType.Class;
        public string locationName; // 이동할 장소

        [Header("Simulation Effects")]
        public float staminaCost = 15f;      // 소모 스태미나 (양수일 때 소모)
        public float staminaRecovery = 0f;    // 회복 스태미나 (양수일 때 회복)
        public string targetStat = "Strength";
        public float statGain = 5f;

        [Header("Financial Effects")]
        public int goldCost = 0;  // 비용
        public int goldGain = 0;  // 수입
    }
}
