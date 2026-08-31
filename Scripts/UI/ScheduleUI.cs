using UnityEngine;
using UnityEngine.UIElements;
using LC.Systems;
using LC.Data;
using LC.Character;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LC.UI
{
    public class ScheduleUI : MonoBehaviour
    {
        [SerializeField] private UIDocument uiDocument;
        
        private VisualElement root;
        private VisualElement gridContent;
        private VisualElement lessonList;
        private VisualElement studentList;
        private VisualElement timeLabels;
        private Label selectedStudentNameLabel;

        private Student selectedStudent;
        private Lesson selectedLesson;
        private List<Lesson> availableLessons = new List<Lesson>();

        private void OnEnable()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            root = uiDocument.rootVisualElement;

            // --- 런타임 레이아웃 강제 고정 (전체 화면 스트레칭 보장) ---
            if (root != null)
            {
                root.style.position = Position.Absolute;
                root.style.top = 0;
                root.style.left = 0;
                root.style.right = 0;
                root.style.bottom = 0;
                root.style.justifyContent = Justify.Center;
                root.style.alignItems = Align.Center;
                root.style.backgroundColor = new StyleColor(new Color(0, 0, 0, 0.7f));
            }
            // ------------------------------

            gridContent = root.Q<ScrollView>("GridContent");
            lessonList = root.Q<ScrollView>("LessonList");
            studentList = root.Q<ScrollView>("StudentList");
            timeLabels = root.Q("TimeLabels");
            selectedStudentNameLabel = root.Q<Label>("SelectedStudentName");
            
            var closeBtn = root.Q<Button>("CloseButton");
            if (closeBtn != null) closeBtn.clicked += () => gameObject.SetActive(false);

            // 매니저가 준비될 시간을 벌기 위해 아주 약간의 지연 후 실행
            Invoke(nameof(InitializeUI), 0.1f);
        }

        private void InitializeUI()
        {
            LoadData();
            CreateHeaders();
            CreateTimeLabels();
            RefreshStudentList();
            RefreshLessonList();
            RefreshGrid();
        }

        private void LoadData()
        {
            availableLessons = Resources.LoadAll<Lesson>("Lessons").ToList();
        }

        private void CreateHeaders()
        {
            var headerContainer = root.Q("DayHeaders");
            headerContainer.Clear();

            string[] days = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            foreach (var day in days)
            {
                var label = new Label(day);
                label.AddToClassList("day-header");
                headerContainer.Add(label);
            }
        }

        private void CreateTimeLabels()
        {
            if (timeLabels == null) return;
            timeLabels.Clear();
            foreach (TimeOfDay phase in Enum.GetValues(typeof(TimeOfDay)))
            {
                string labelText = phase switch
                {
                    TimeOfDay.Meal1 => "식사",
                    TimeOfDay.Meal2 => "식사",
                    _ => phase.ToString()
                };
                var label = new Label(labelText);
                label.AddToClassList("time-label");
                timeLabels.Add(label);
            }
        }

        public void RefreshStudentList()
        {
            if (studentList == null) return;
            studentList.Clear();

            var manager = ScheduleManager.Instance;
            if (manager == null) manager = GameObject.FindObjectOfType<ScheduleManager>();
            
            if (manager == null) {
                Debug.LogError("ScheduleUI: ScheduleManager not found!");
                return;
            }

            Debug.Log($"ScheduleUI: Refreshing student list. Found {manager.students.Count} students in manager.");

            if (manager.students == null || manager.students.Count == 0) {
                Debug.LogWarning("ScheduleUI: Student list is empty in manager.");
                return;
            }

            foreach (var student in manager.students)
            {
                var btn = new Button();
                btn.text = student.studentName;
                btn.AddToClassList("student-button");
                
                if (selectedStudent == student)
                    btn.AddToClassList("selected-student");
                
                btn.clicked += () => {
                    selectedStudent = student;
                    selectedStudentNameLabel.text = $"{student.studentName} ({student.futureJob})'s Timetable";
                    RefreshStudentList();
                    RefreshGrid();
                };
                studentList.Add(btn);
            }
        }

        public void RefreshUI()
        {
            RefreshStudentList();
            RefreshLessonList();
            RefreshGrid();
        }

        public void RefreshGrid()
        {
            if (gridContent == null) return;
            gridContent.Clear();
            
            if (selectedStudent == null)
            {
                selectedStudentNameLabel.text = "Please select a student";
                return;
            }

            // 현재 일요일인지 확인 (일요일에만 다음 주 시간표 편집 가능)
            bool isSunday = (TimeManager.Instance != null) && (TimeManager.Instance.currentDay % 7 == 0);

            // 라벨 텍스트에 상태 표시
            selectedStudentNameLabel.text = $"{selectedStudent.studentName} ({selectedStudent.futureJob})'s Schedule " + 
                (isSunday ? "(Planning Next Week)" : "(Current Week - View Only)");

            foreach (TimeOfDay phase in Enum.GetValues(typeof(TimeOfDay)))
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;

                for (int d = 0; d < 7; d++)
                {
                    DayOfWeek day = (DayOfWeek)d;
                    var cell = new Button();

                    if (phase == TimeOfDay.Meal1 || phase == TimeOfDay.Meal2)
                    {
                        cell.text = "식사";
                        cell.AddToClassList("meal-cell");
                        cell.focusable = false;
                    }
                    else
                    {
                        // 일요일이면 다음 주 시간표(nextWeek = true), 평일이면 이번 주 시간표(nextWeek = false)를 보여줌
                        var lesson = ScheduleManager.Instance.GetLessonAt(selectedStudent, day, phase, isSunday);
                        cell.text = lesson != null ? lesson.lessonName : "-";
                        cell.AddToClassList("grid-cell");
                        
                        if (lesson != null)
                            cell.AddToClassList("filled-cell");

                        cell.clicked += () => OnCellClicked(day, phase);
                    }
                    row.Add(cell);
                }
                gridContent.Add(row);
            }
        }

        private void OnCellClicked(DayOfWeek day, TimeOfDay phase)
        {
            if (selectedStudent == null || ScheduleManager.Instance == null || TimeManager.Instance == null) return;

            // 일요일이 아니면 편집 차단
            bool isSunday = (TimeManager.Instance.currentDay % 7 == 0);
            if (!isSunday)
            {
                Debug.LogWarning("[ScheduleUI] 시간표 편집은 일요일에만 가능합니다! (평일에는 조회만 가능)");
                return;
            }

            ScheduleManager.Instance.AssignLesson(selectedStudent, day, phase, selectedLesson);
            RefreshGrid();
        }

        private void RefreshLessonList()
        {
            if (lessonList == null) return;
            lessonList.Clear();
            foreach (var lesson in availableLessons)
            {
                var btn = new Button();
                btn.text = lesson.lessonName;
                btn.AddToClassList("lesson-item");
                
                if (selectedLesson == lesson)
                {
                    btn.AddToClassList("selected-lesson");
                }

                btn.clicked += () => {
                    selectedLesson = lesson;
                    RefreshLessonList();
                };
                lessonList.Add(btn);
            }

            var clearBtn = new Button();
            clearBtn.text = "[ REMOVE ]";
            clearBtn.AddToClassList("lesson-item");
            clearBtn.style.marginTop = 20;
            clearBtn.style.backgroundColor = new StyleColor(new Color(0.4f, 0.15f, 0.15f));
            clearBtn.clicked += () => {
                selectedLesson = null;
                RefreshLessonList();
            };
            lessonList.Add(clearBtn);
        }
    }
}
