using System;
using System.Collections.Generic;
using UnityEngine;
using LC.Data;
using LC.Character;

namespace LC.Systems
{
    [Serializable]
    public class DaySchedule
    {
        public Lesson morningLesson;
        public Lesson afternoonLesson;
        public Lesson eveningLesson;
        public Lesson nightLesson;

        public Lesson GetLesson(TimeOfDay phase)
        {
            switch (phase)
            {
                case TimeOfDay.Morning: return morningLesson;
                case TimeOfDay.Afternoon: return afternoonLesson;
                case TimeOfDay.Evening: return eveningLesson;
                case TimeOfDay.Night: return nightLesson;
                default: return null;
            }
        }

        public void SetLesson(TimeOfDay phase, Lesson lesson)
        {
            switch (phase)
            {
                case TimeOfDay.Morning: morningLesson = lesson; break;
                case TimeOfDay.Afternoon: afternoonLesson = lesson; break;
                case TimeOfDay.Evening: eveningLesson = lesson; break;
                case TimeOfDay.Night: nightLesson = lesson; break;
            }
        }
    }

    public class ScheduleManager : MonoBehaviour
    {
        public static ScheduleManager Instance { get; private set; }

        [Header("Students")]
        public List<Student> students = new List<Student>();

        // 학생별로 수업이 시작될 때 발생하는 이벤트 (학생, 수업 정보 전달)
        public event Action<Student, Lesson> OnStudentLessonStarted;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            // 로드된 모든 학생의 시간표 초기화 확인
            foreach (var student in students)
            {
                if (student != null)
                {
                    student.Initialize();
                }
            }
        }

        private void Start()
        {
            // 모든 학생 초기화 (기존 스케줄 및 기본 스케줄 세팅)
            foreach (var student in students)
            {
                if (student != null)
                {
                    student.Initialize();
                }
            }

            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeOfDayChanged += HandleTimeOfDayChanged;
            }

            // 다른 매니저들이 모두 구독 완료하도록 1프레임 대기 후 초기 수업 이벤트 트리거
            StartCoroutine(TriggerInitialLessonsDeferred());
        }

        private System.Collections.IEnumerator TriggerInitialLessonsDeferred()
        {
            yield return null;
            if (TimeManager.Instance != null)
            {
                HandleTimeOfDayChanged(TimeManager.Instance.currentTimeOfDay);
            }
        }

        private void HandleTimeOfDayChanged(TimeOfDay timeOfDay)
        {
            int dayIndex = (TimeManager.Instance.currentDay - 1) % 7;

            // 주말에는 시간표 수업을 진행하지 않음
            if (dayIndex == 5 || dayIndex == 6) return;

            foreach (var student in students)
            {
                if (student == null) continue;
                Lesson lesson = student.currentSchedule[dayIndex].GetLesson(timeOfDay);
                if (lesson != null)
                {
                    OnStudentLessonStarted?.Invoke(student, lesson);
                    Debug.Log($"[Schedule] {student.studentName} - {timeOfDay} 수업 시작: {lesson.lessonName}");
                }
            }
        }

        public Lesson GetLessonAt(Student student, DayOfWeek day, TimeOfDay phase, bool nextWeek = false)
        {
            if (student == null) return null;

            DaySchedule[] scheduleArray = nextWeek ? student.nextWeekSchedule : student.currentSchedule;
            int dayIndex = (int)day;

            if (scheduleArray == null || dayIndex < 0 || dayIndex >= scheduleArray.Length || scheduleArray[dayIndex] == null)
            {
                return null;
            }

            Lesson lesson = scheduleArray[dayIndex].GetLesson(phase);
            if (lesson == null && !nextWeek)
            {
                Debug.Log($"[Schedule] {student.studentName} - {day} {phase} 현재 실행 중인 수업이 없습니다.");
            }
            return lesson;
        }

        public void AssignLesson(Student student, DayOfWeek day, TimeOfDay phase, Lesson lesson)
        {
            if (student == null) return;
            student.nextWeekSchedule[(int)day].SetLesson(phase, lesson);
            Debug.Log($"Schedule Planned (Next Week): {student.studentName} - {day} {phase} -> {(lesson != null ? lesson.lessonName : "None")}");
        }

        public void TransitionToNextWeek()
        {
            Debug.Log("[Schedule] Transitioning next week's schedule to current schedule...");
            foreach (var student in students)
            {
                if (student == null) continue;

                for (int i = 0; i < 7; i++)
                {
                    student.currentSchedule[i].morningLesson = student.nextWeekSchedule[i].morningLesson;
                    student.currentSchedule[i].afternoonLesson = student.nextWeekSchedule[i].afternoonLesson;
                    student.currentSchedule[i].eveningLesson = student.nextWeekSchedule[i].eveningLesson;
                    student.currentSchedule[i].nightLesson = student.nextWeekSchedule[i].nightLesson;
                }
            }
        }
    }
}
