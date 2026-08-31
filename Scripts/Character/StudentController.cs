using UnityEngine;
using LC.Systems;
using LC.Data;
using LC.Navigation;
using System.Collections.Generic;
using System;

namespace LC.Character
{
    public class StudentController : MonoBehaviour
    {
        [Header("Data")]
        public Student studentData;
        
        [Header("Movement Settings")]
        public float walkSpeed = 3f;
        public float runSpeed = 5.5f;
        public float runDistanceThreshold = 4f;
        [HideInInspector] public float moveSpeed = 3f; // 런타임 현재 속도로 활용
        private Transform targetTransform;
        private bool isMoving = false;

        public bool isAttending { get; private set; } = false;
        private Lesson currentActiveLesson;
        private bool wasAtMeal = false;
        private Animator cachedAnimator;
        private Rigidbody2D rb;

        // Navigation variables
        private List<WaypointNode> currentPath = new List<WaypointNode>();
        private int currentPathIndex = 0;
        private Vector3 finalDestination;
        private bool isFollowingPath = false;

        // Cross-Scene Travel Sync variables
        private string previousLocationName
        {
            get => (studentData != null) ? studentData.previousLocationName : "기숙사";
            set
            {
                if (studentData != null)
                {
                    studentData.previousLocationName = value;
                }
            }
        }
        private string currentLocationName = "기숙사";
        private bool isCrossingScenes = false;
        private string crossStartScene = "";
        private string crossDestScene = "";
        private string crossStartLocation = "";
        private string crossDestLocation = "";
        private int crossStartHour = 0;
        private int crossStartMinute = 0;
        
        // 동적 지연 시간 계산용 변수 (출발지/도착지 거리 비례 계산)
        private int crossSceneDelay = 15;
        private int destArrivalDelay = 15;
        private int totalTravelTime = 30;

        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            
            // 런타임에 NPC가 타일맵 벽이나 다리 모서리에 걸려 멈추지 않도록 콜라이더를 트리거로 설정
            var myCollider = GetComponent<Collider2D>();
            if (myCollider != null)
            {
                myCollider.isTrigger = true;
            }
            
            if (studentData != null)
            {
                studentData.Initialize();
                Debug.Log($"{studentData.studentName} Controller Initialized. Stamina: {studentData.stamina}");
                
                // Get or add Animator to the child Renderer
                SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    cachedAnimator = sr.gameObject.GetComponent<Animator>();
                    if (cachedAnimator == null)
                    {
                        cachedAnimator = sr.gameObject.AddComponent<Animator>();
                    }

                    // Load RuntimeAnimatorController dynamically
                    RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>($"Students/{studentData.studentName}Animator");
                    if (controller != null)
                    {
                        cachedAnimator.runtimeAnimatorController = controller;
                    }
                    else
                    {
                        sr.sprite = studentData.portrait;
                    }
                    sr.color = Color.white;
                }
            }
            
            // 시간 변경 이벤트 구독
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeOfDayChanged += HandleTimeChanged;
                TimeManager.Instance.OnTimeChanged += HandleTimeMinuteChanged; // 분 단위 변경 구독 추가
                
                // 게임 진입 시 현재 시간에 맞춰 HandleTimeChanged를 항상 호출합니다.
                // 최초 6시 정각에 수업이 없어 대기해야 하는 예외 처리는 HandleTimeChanged 내부에서 제어합니다.
                HandleTimeChanged(TimeManager.Instance.currentTimeOfDay);
            }
        }

        private void OnDestroy()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnTimeOfDayChanged -= HandleTimeChanged;
                TimeManager.Instance.OnTimeChanged -= HandleTimeMinuteChanged; // 분 단위 변경 해제 추가
            }
        }

        private void HandleTimeChanged(TimeOfDay newPhase)
        {
            if (studentData == null || ScheduleManager.Instance == null) return;

            // 1. 이전 페이즈의 활동 완료 처리 및 결과 반영
            ApplyPreviousPhaseEffects();

            // 현재 요일 확인
            int dayOfWeekInt = (TimeManager.Instance.currentDay - 1) % 7;
            DayOfWeek today = (DayOfWeek)dayOfWeekInt;

            // 주말(토, 일)에는 수업/행동 없음
            if (dayOfWeekInt == 5 || dayOfWeekInt == 6)
            {
                Debug.Log($"{studentData.studentName}: Weekend! Resting.");
                currentActiveLesson = null;
                wasAtMeal = false;

                // 최초 기동 시점(1일차 오전 6시 정각)에 주말이라면 기숙사로 바로 출발하지 않고 대기합니다.
                bool isInitialGameStart = (TimeManager.Instance.currentHour == 6 && TimeManager.Instance.currentMinute == 0 && TimeManager.Instance.currentDay == 1);
                if (isInitialGameStart)
                {
                    CheckInitialSceneVisibility();
                }
                else
                {
                    MoveToLessonLocation("기숙사");
                }
                return;
            }
            
            Lesson currentLesson = ScheduleManager.Instance.GetLessonAt(studentData, today, newPhase, false);

            if (currentLesson != null)
            {
                // 골드 비용 검사 및 지불
                if (currentLesson.goldCost > 0)
                {
                    if (CurrencyManager.Instance != null && !CurrencyManager.Instance.TrySpendGold(currentLesson.goldCost))
                    {
                        Debug.LogWarning($"{studentData.studentName} does not have enough gold for {currentLesson.lessonName}! Going to Dormitory instead.");
                        currentActiveLesson = null;
                        wasAtMeal = false;
                        MoveToLessonLocation("기숙사");
                        if (currentLesson.activityType == ActivityType.Class)
                        {
                            WeeklyReportManager.Instance?.LogLessonAttendance(studentData, currentLesson, false); // 결석 처리
                        }
                        return;
                    }
                }

                // 스태미나가 없으면 힘든 행동(staminaCost > 0) 수행 불가
                if (currentLesson.staminaCost > 0f && studentData.stamina <= 0f)
                {
                    Debug.LogWarning($"{studentData.studentName} is too tired to attend {currentLesson.lessonName}! Going to Dormitory.");
                    currentActiveLesson = null;
                    wasAtMeal = false;
                    MoveToLessonLocation("기숙사");
                    if (currentLesson.activityType == ActivityType.Class)
                    {
                        WeeklyReportManager.Instance?.LogLessonAttendance(studentData, currentLesson, false); // 결석 처리
                    }
                }
                else
                {
                    Debug.Log($"{studentData.studentName}: It's time for {currentLesson.lessonName}!");
                    currentActiveLesson = currentLesson;
                    wasAtMeal = false;
                    
                    // 지정된 locationName이 있으면 거기로 이동, 없으면 lessonName을 기본값으로 사용
                    string dest = string.IsNullOrEmpty(currentLesson.locationName) ? currentLesson.lessonName : currentLesson.locationName;
                    MoveToLessonLocation(dest);
                }
            }
            else
            {
                currentActiveLesson = null;
                // 수업이 없는 경우: 식사 시간인지 확인 (주석 처리)
                /*
                if (newPhase == TimeOfDay.Meal1 || newPhase == TimeOfDay.Meal2)
                {
                    Debug.Log($"{studentData.studentName}: Meal time! Going to Restaurant.");
                    wasAtMeal = true;
                    MoveToLessonLocation("식당");
                }
                else
                */
                {
                    Debug.Log($"{studentData.studentName}: Free time or resting.");
                    wasAtMeal = false;

                    // 최초 기동 시점(1일차 오전 6시 정각)에 수업이 없다면 기숙사로 바로 출발하지 않고 대기합니다.
                    bool isInitialGameStart = (TimeManager.Instance.currentHour == 6 && TimeManager.Instance.currentMinute == 0 && TimeManager.Instance.currentDay == 1);
                    if (isInitialGameStart)
                    {
                        CheckInitialSceneVisibility();
                    }
                    else
                    {
                        MoveToLessonLocation("기숙사");
                    }
                }
            }
        }

        private void ApplyPreviousPhaseEffects()
        {
            if (currentActiveLesson != null)
            {
                if (isAttending)
                {
                    // 정상적인 활동 수료 완료
                    float staminaChange = -currentActiveLesson.staminaCost + currentActiveLesson.staminaRecovery;
                    studentData.AddStat("stamina", staminaChange);

                    if (currentActiveLesson.goldGain > 0)
                    {
                        CurrencyManager.Instance?.AddGold(currentActiveLesson.goldGain);
                    }

                    if (!string.IsNullOrEmpty(currentActiveLesson.targetStat) && currentActiveLesson.statGain > 0f)
                    {
                        studentData.AddStat(currentActiveLesson.targetStat, currentActiveLesson.statGain);
                    }

                    // 수업인 경우에만 주간 리포트에 로깅
                    if (currentActiveLesson.activityType == ActivityType.Class)
                    {
                        WeeklyReportManager.Instance?.LogLessonAttendance(studentData, currentActiveLesson, true);
                    }
                    
                    Debug.Log($"[Effect] {studentData.studentName} completed {currentActiveLesson.lessonName} ({currentActiveLesson.activityType}). " +
                        $"Stamina change: {staminaChange:F1} (Current: {studentData.stamina:F1}), " +
                        $"Stat gain: +{currentActiveLesson.statGain} {currentActiveLesson.targetStat} (Current: {studentData.GetStat(currentActiveLesson.targetStat):F1}), " +
                        $"Gold change: +{currentActiveLesson.goldGain}");
                }
                else
                {
                    // 지각 / 결석
                    if (currentActiveLesson.activityType == ActivityType.Class)
                    {
                        WeeklyReportManager.Instance?.LogLessonAttendance(studentData, currentActiveLesson, false);
                    }
                    Debug.Log($"[Effect] {studentData.studentName} missed {currentActiveLesson.lessonName} (Absent/Late).");
                }
            }
            else if (wasAtMeal)
            {
                if (isAttending)
                {
                    // 식사 완료: 스태미나 회복
                    float recover = 20f;
                    studentData.AddStat("stamina", recover);
                    WeeklyReportManager.Instance?.LogRest(studentData, recover);
                    Debug.Log($"[Effect] {studentData.studentName} had a meal. Recovered {recover} stamina. Current: {studentData.stamina}");
                }
            }
            else
            {
                // 자유 시간/휴식 완료: 스태미나 약간 회복
                if (isAttending)
                {
                    float recover = 10f;
                    studentData.AddStat("stamina", recover);
                    WeeklyReportManager.Instance?.LogRest(studentData, recover);
                    Debug.Log($"[Effect] {studentData.studentName} rested. Recovered {recover} stamina. Current: {studentData.stamina}");
                }
            }

            // 상태 초기화
            isAttending = false;
            currentActiveLesson = null;
            wasAtMeal = false;
        }

        private void MoveToLessonLocation(string locationName)
        {
            currentLocationName = locationName;
            
            string startScene = GetSceneOfLocation(previousLocationName);
            string destScene = GetSceneOfLocation(locationName);
            string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            if (startScene == destScene)
            {
                // 같은 씬 내 이동
                isCrossingScenes = false;
                if (currentSceneName == startScene)
                {
                    if (LocationManager.Instance != null)
                    {
                        Transform target = LocationManager.Instance.GetLocation(locationName);
                        if (target != null)
                        {
                            SetVisibility(true);
                            MoveToTarget(target);
                        }
                        else
                        {
                            // LocationManager에 매핑이 누락된 경우라도 현재 자리에 보인 상태로 대기하도록 처리
                            SetVisibility(true);
                            isMoving = false;
                            isAttending = true;
                        }
                    }
                }
                else
                {
                    // 목적지가 다른 씬에 있음
                    SetVisibility(false);
                    isMoving = false;
                    isAttending = true;
                }
            }
            else
            {
                // 다른 씬으로 넘어가는 이동 (크로스 씬 이동)
                isCrossingScenes = true;
                crossStartScene = startScene;
                crossDestScene = destScene;
                crossStartLocation = previousLocationName;
                crossDestLocation = locationName;
                
                // 이동 시작 시각은 현재 시간의 TimeOfDay 페이즈 시작 정각으로 설정합니다. (씬 진입 시 시각 계산 왜곡 방지)
                GetPhaseStartHourAndMinute(TimeManager.Instance.currentTimeOfDay, out crossStartHour, out crossStartMinute);

                // 출발지 및 목적지 거리에 비례하여 능동적으로 이동 소요 시간 계산
                CalculateDynamicTravelTimes();

                UpdateCrossSceneStatus(TimeManager.Instance.currentHour, TimeManager.Instance.currentMinute);
            }
        }

        private void Update()
        {
            // 캐릭터가 숨겨진 상태(visible = false)인 경우 이동 연산을 완전히 건너뛰고 정지합니다.
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            bool isVisible = (sr != null && sr.enabled);
            
            if (!isVisible)
            {
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                if (cachedAnimator != null)
                {
                    cachedAnimator.SetBool("IsMoving", false);
                }
                return;
            }

            UpdateMovementSpeed();

            if (cachedAnimator != null)
            {
                cachedAnimator.SetBool("IsMoving", isMoving);
            }

            if (isMoving)
            {
                Vector3 currentTargetPos;

                if (isFollowingPath && currentPath != null && currentPathIndex < currentPath.Count)
                {
                    currentTargetPos = currentPath[currentPathIndex].transform.position;

                    // Check if arrived at current waypoint node
                    if (Vector3.Distance(transform.position, currentTargetPos) < 0.15f)
                    {
                        currentPathIndex++;
                        if (currentPathIndex >= currentPath.Count)
                        {
                            isFollowingPath = false;
                        }
                        if (rb != null)
                        {
                            rb.linearVelocity = Vector2.zero;
                        }
                        return; // Skip this frame to allow moving towards next node on next update
                    }
                }
                else
                {
                    currentTargetPos = finalDestination;

                    // Check if arrived at final destination
                    if (Vector3.Distance(transform.position, currentTargetPos) < 0.15f)
                    {
                        isMoving = false;

                        // 크로스 씬 이동 도중 첫 번째 게이트웨이에 도달한 경우 예외 처리
                        if (isCrossingScenes)
                        {
                            string gatewayNodeName = (crossStartScene == "School") ? "WP1-school" : "WP1-entrance";
                            if (targetTransform != null && targetTransform.name == gatewayNodeName)
                            {
                                SetVisibility(false);
                                if (rb != null)
                                {
                                    rb.linearVelocity = Vector2.zero;
                                }
                                return;
                            }
                        }

                        isAttending = true; // 타겟에 도착했으므로 참석 상태로 인정
                        string destName = targetTransform != null ? targetTransform.name : "destination";
                        Debug.Log($"{studentData.studentName} arrived at {destName}.");
                        
                        // 목적지 도착에 따른 이전 위치 캐싱 및 크로스 씬 상태 종료
                        previousLocationName = currentLocationName;
                        isCrossingScenes = false;

                        if (rb != null)
                        {
                            rb.linearVelocity = Vector2.zero;
                        }
                        return;
                    }
                }

                // Move towards currentTargetPos
                Vector3 moveDir = (currentTargetPos - transform.position).normalized;
                if (cachedAnimator != null && moveDir.sqrMagnitude > 0.01f)
                {
                    cachedAnimator.SetFloat("DirX", moveDir.x);
                    cachedAnimator.SetFloat("DirY", moveDir.y);
                }

                // Real-time movement via physics velocity
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(moveDir.x, moveDir.y) * moveSpeed;
                }
            }
            else
            {
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }

        public void MoveToTarget(Transform target)
        {
            if (target == null) return;

            targetTransform = target;
            finalDestination = target.position;
            isMoving = true;
            isAttending = false;

            // Find path using Waypoint system
            WaypointNode startNode = WaypointNavigator.GetClosestNode(transform.position);
            WaypointNode targetNode = WaypointNavigator.GetClosestNode(finalDestination);

            if (startNode != null && targetNode != null)
            {
                var path = WaypointNavigator.FindPath(startNode, targetNode);
                if (path != null && path.Count > 0)
                {
                    // Waypoint Skipping Logic:
                    // If the student is between path[0] and path[1], and is closer to path[1] than path[0] is,
                    // skip path[0] to prevent backtracking.
                    if (path.Count > 1)
                    {
                        float distToNextNode = Vector3.Distance(transform.position, path[1].transform.position);
                        float distBetweenNodes = Vector3.Distance(path[0].transform.position, path[1].transform.position);
                        if (distToNextNode < distBetweenNodes)
                        {
                            path.RemoveAt(0);
                        }
                    }

                    currentPath = path;
                    currentPathIndex = 0;
                    isFollowingPath = true;
                    return;
                }
            }

            // Fallback: Move straight if no path found
            currentPath.Clear();
            isFollowingPath = false;
        }



        private void UpdateMovementSpeed()
        {
            if (!isMoving)
            {
                if (cachedAnimator != null) cachedAnimator.speed = 1f;
                return;
            }

            float distanceToDest = Vector3.Distance(transform.position, finalDestination);
            if (distanceToDest > runDistanceThreshold)
            {
                moveSpeed = runSpeed;
            }
            else
            {
                moveSpeed = walkSpeed;
            }

            if (cachedAnimator != null)
            {
                if (HasAnimatorParameter("IsRunning"))
                {
                    cachedAnimator.SetBool("IsRunning", moveSpeed == runSpeed);
                    cachedAnimator.speed = 1f;
                }
                else
                {
                    // 애니메이터에 별도 달리기 파라미터가 없으면 걷기 모션 재생 속도를 속도 비율에 맞춰 빠르게 조정
                    cachedAnimator.speed = walkSpeed > 0f ? (moveSpeed / walkSpeed) : 1f;
                }
            }
        }

        private bool HasAnimatorParameter(string paramName)
        {
            if (cachedAnimator == null) return false;
            foreach (AnimatorControllerParameter param in cachedAnimator.parameters)
            {
                if (param.name == paramName) return true;
            }
            return false;
        }

        private void SetVisibility(bool visible)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.enabled = visible;
            }

            Collider2D coll = GetComponent<Collider2D>();
            if (coll != null)
            {
                coll.enabled = visible;
            }

            if (!visible && rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        private void CheckInitialSceneVisibility()
        {
            string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string homeScene = GetSceneOfLocation("기숙사");

            if (currentSceneName == homeScene)
            {
                SetVisibility(true);
            }
            else
            {
                if (LocationManager.Instance != null)
                {
                    Transform target = LocationManager.Instance.GetLocation("기숙사");
                    if (target == null)
                    {
                        SetVisibility(false);
                    }
                    else
                    {
                        SetVisibility(true);
                    }
                }
                else
                {
                    SetVisibility(false);
                }
            }
        }

        private void HandleTimeMinuteChanged(int hour, int minute)
        {
            if (isCrossingScenes)
            {
                UpdateCrossSceneStatus(hour, minute);
            }
        }

        private void UpdateCrossSceneStatus(int currentH, int currentM)
        {
            if (!isCrossingScenes) return;

            string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

            // 이동 개시 후 경과된 게임 시간(분) 계산
            int startTotalMinutes = crossStartHour * 60 + crossStartMinute;
            int currentTotalMinutes = currentH * 60 + currentM;
            
            int elapsedMinutes = currentTotalMinutes - startTotalMinutes;
            if (elapsedMinutes < 0) elapsedMinutes = 0; 

            int totalTravelTime = crossSceneDelay + destArrivalDelay;

            if (elapsedMinutes < crossSceneDelay)
            {
                // 1단계: 아직 출발 씬에서 게이트웨이로 향하는 시간대 (0 ~ 15분)
                if (currentSceneName == crossStartScene)
                {
                    string gatewayNodeName = (crossStartScene == "School") ? "WP1-school" : "WP1-entrance";
                    Transform gatewayTF = FindGatewayTransform(gatewayNodeName);
                    if (gatewayTF != null && targetTransform != gatewayTF)
                    {
                        SetVisibility(true);
                        MoveToTarget(gatewayTF);
                    }
                }
                else
                {
                    SetVisibility(false);
                    isMoving = false;
                }
            }
            else if (elapsedMinutes < totalTravelTime)
            {
                // 2단계: 목적 씬에 진입하여 목적지로 향하고 있는 시간대 (15 ~ 30분)
                
                // 만약 출발지 씬에 플레이어가 있고 힘멜이 여전히 게이트웨이로 이동 중인 경우(isMoving == true),
                // 강제로 투명화/정지시키지 않고 게이트웨이에 도착할 때까지 계속 걷도록 1단계 행동을 유지합니다.
                if (currentSceneName == crossStartScene && isMoving)
                {
                    string gatewayNodeName = (crossStartScene == "School") ? "WP1-school" : "WP1-entrance";
                    Transform gatewayTF = FindGatewayTransform(gatewayNodeName);
                    if (gatewayTF != null && targetTransform != gatewayTF)
                    {
                        SetVisibility(true);
                        MoveToTarget(gatewayTF);
                    }
                    return;
                }

                if (currentSceneName == crossDestScene)
                {
                    SetVisibility(true);
                    
                    // 목적 씬에 처음 진입하여 초기화되는 경우 위치 보간 스폰 (가운데 걷는 도중 마주치도록 보정)
                    if (!isMoving && !isAttending) 
                    {
                        string gatewayNodeName = (crossDestScene == "School") ? "WP1-school" : "WP1-entrance";
                        Transform gatewayTF = FindGatewayTransform(gatewayNodeName);
                        
                        Transform destTF = null;
                        if (LocationManager.Instance != null)
                        {
                            destTF = LocationManager.Instance.GetLocation(crossDestLocation);
                        }

                        if (gatewayTF != null && destTF != null)
                        {
                            // 시간 비례 보간 위치 계산
                            float ratio = (float)(elapsedMinutes - crossSceneDelay) / (destArrivalDelay > 0 ? destArrivalDelay : 1);
                            ratio = Mathf.Clamp01(ratio);
                            transform.position = Vector3.Lerp(gatewayTF.position, destTF.position, ratio);
                        }
                        else if (gatewayTF != null)
                        {
                            transform.position = gatewayTF.position;
                        }
                    }

                    // 최종 목적지로 이동 지시 (중복 호출 및 길찾기 리셋 방지)
                    if (LocationManager.Instance != null)
                    {
                        Transform target = LocationManager.Instance.GetLocation(crossDestLocation);
                        if (target != null && targetTransform != target)
                        {
                            MoveToTarget(target);
                        }
                    }
                }
                else
                {
                    SetVisibility(false);
                    isMoving = false;
                }
            }
            else
            {
                // 3단계: 목적지에 완전히 도착한 시간대 (30분 이상 경과)

                // 만약 출발지 씬에서 아직 게이트웨이에 덜 도착했다면 계속 이동하게 놔둠
                if (currentSceneName == crossStartScene && isMoving)
                {
                    return;
                }

                if (currentSceneName == crossDestScene)
                {
                    SetVisibility(true);
                    isMoving = false;
                    isAttending = true;

                    // 목적지 좌표로 즉시 순간이동 배치
                    if (LocationManager.Instance != null)
                    {
                        Transform target = LocationManager.Instance.GetLocation(crossDestLocation);
                        if (target != null)
                        {
                            transform.position = target.position;
                            targetTransform = target;
                            finalDestination = target.position;
                        }
                    }
                    
                    // 목적지에 도달했으므로 크로스 씬 상태 종료
                    previousLocationName = crossDestLocation;
                    isCrossingScenes = false;
                }
                else
                {
                    SetVisibility(false);
                    isMoving = false;
                    isAttending = true;
                }
            }
        }

        private Transform FindGatewayTransform(string nodeName)
        {
            GameObject go = GameObject.Find(nodeName);
            if (go != null) return go.transform;
            
            if (LocationManager.Instance != null)
            {
                string backupLoc = (nodeName.Contains("school")) ? "식당" : "로비";
                Transform target = LocationManager.Instance.GetLocation(backupLoc);
                if (target != null) return target;
            }
            return null;
        }

        private void MoveToGateway(string gatewayNodeName)
        {
            Transform gatewayTF = FindGatewayTransform(gatewayNodeName);
            if (gatewayTF != null)
            {
                MoveToTarget(gatewayTF);
            }
            else
            {
                isMoving = false;
            }
        }

        private string GetSceneOfLocation(string locationName)
        {
            if (locationName == "기숙사" || locationName == "식당" || locationName == "정문")
            {
                return "School";
            }
            if (locationName == "교실" || locationName == "검술 수업" || locationName == "수련장" || locationName == "KnightClass" || locationName == "기사 수업")
            {
                return "School_Internal";
            }
            return "School";
        }

        private void GetPhaseStartHourAndMinute(TimeOfDay phase, out int hour, out int minute)
        {
            minute = 0;
            switch (phase)
            {
                case TimeOfDay.Morning:
                    hour = 6;
                    break;
                case TimeOfDay.Meal1:
                    hour = 9;
                    break;
                case TimeOfDay.Afternoon:
                    hour = 10;
                    break;
                case TimeOfDay.Meal2:
                    hour = 13;
                    break;
                case TimeOfDay.Evening:
                    hour = 14;
                    break;
                case TimeOfDay.Night:
                default:
                    hour = 17;
                    break;
            }
        }

        private Vector3 GetRepresentativePosition(string locationName)
        {
            switch (locationName)
            {
                case "기숙사":
                    return new Vector3(-12f, -8f, 0f);
                case "식당":
                    return new Vector3(12f, -8f, 0f);
                case "정문":
                case "WP1-school":
                    return new Vector3(0f, 0f, 0f);
                
                case "로비":
                case "WP1-entrance":
                    return new Vector3(1f, -5.5f, 0f);
                case "교실":
                    return new Vector3(0f, 7f, 0f);
                case "검술 수업":
                case "수련장":
                case "KnightClass":
                    return new Vector3(8f, 6f, 0f);
                
                default:
                    return Vector3.zero;
            }
        }

        private void CalculateDynamicTravelTimes()
        {
            float timescale = (TimeManager.Instance != null) ? TimeManager.Instance.timeScale : 10f;
            if (timescale <= 0f) timescale = 10f;

            // 기본 배율 보정치 적용 (현실 1분 = 게임 10분, 즉 현실 1초 = timescale * (10/60) 게임 분)
            float gameMinutesPerRealSecond = timescale * (10f / 60f);

            // 1. 야외 출발지 -> 야외 게이트웨이 시간 계산
            Vector3 startPos = GetRepresentativePosition(crossStartLocation);
            Vector3 outGatewayPos = GetRepresentativePosition("WP1-school");
            float distOut = Vector3.Distance(startPos, outGatewayPos);
            
            float speedOut = (runSpeed > 0f) ? runSpeed : 5.5f;
            float timeSecOut = distOut / speedOut;
            crossSceneDelay = Mathf.CeilToInt(timeSecOut * gameMinutesPerRealSecond);

            // 2. 실내 게이트웨이 -> 실내 최종 목적지 시간 계산
            Vector3 inGatewayPos = GetRepresentativePosition("WP1-entrance");
            Vector3 destPos = GetRepresentativePosition(crossDestLocation);
            float distIn = Vector3.Distance(inGatewayPos, destPos);
            
            float speedIn = (walkSpeed > 0f) ? walkSpeed : 3f;
            float timeSecIn = distIn / speedIn;
            destArrivalDelay = Mathf.CeilToInt(timeSecIn * gameMinutesPerRealSecond);

            totalTravelTime = crossSceneDelay + destArrivalDelay;

            Debug.Log($"[TravelSync] Calculated Dynamic Delay for {studentData.studentName}: " +
                      $"OutDelay: {crossSceneDelay}m (dist: {distOut:F1}m), " +
                      $"InDelay: {destArrivalDelay}m (dist: {distIn:F1}m), " +
                      $"Total: {totalTravelTime}m");
        }
    }
}
