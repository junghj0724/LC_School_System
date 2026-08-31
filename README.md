# 2D NPC Routine & School Simulation System

2D 탑다운 환경에서 시간 흐름에 따라 동작하는 NPC 일과(스케줄) 관리, FSM 기반 AI, 웨이포인트 네비게이션 및 다중 씬 이동 시스템을 구현한 프로젝트입니다.

> ※ 본 저장소는 외부 유료 리소스(스프라이트, 타일맵 등)를 제외하고, 직접 개발한 핵심 C# 스크립트와 시스템 구조를 공유하기 위해 분리한 코드 아카이브입니다.

---

## 1. 개요 (Overview)

* **엔진**: Unity 6 (6000.3.10f1)
* **언어**: C#
* **담당 역할**: 학교 시스템, NPC AI 및 네비게이션, 인게임 시간/스케줄 매니저, 데이터 구조 설계, 에디터 도구 개발
* **핵심 키워드**: ScriptableObject, Data-Driven Design, FSM, Event-Driven, Waypoint Navigation, World Time System, UI Toolkit, Unity Editor Extension

---

## 2. 시스템 아키텍처 (Architecture)

```mermaid
flowchart TD
    %% 1. Data Layer
    subgraph DataLayer ["Data Layer (ScriptableObject)"]
        direction LR
        StudentSO["Student.cs<br/>(학생 스탯 / 시간표)"]
        LessonSO["Lesson.cs<br/>(수업 / 활동 정의)"]
        DaySchedule["DaySchedule<br/>(일과 슬롯)"]
        StudentSO --> DaySchedule
        LessonSO --> DaySchedule
    end

    %% 2. Core System Layer
    subgraph CoreLayer ["Core System Layer"]
        TimeManager["TimeManager<br/>(시간 흐름 및 틱 제어)"]
        ScheduleManager["ScheduleManager<br/>(시간표 스케줄러)"]
        TimeManager -->|"시간 틱 이벤트"| ScheduleManager
    end

    %% 3. NPC & Navigation Layer
    subgraph ActionLayer ["NPC Behavior & Navigation Layer"]
        StudentController["StudentController<br/>(FSM 상태 머신)"]
        WaypointNavigator["WaypointNavigator<br/>(노드 경로 이동)"]
        ScenePortal["ScenePortal & FadeManager<br/>(씬 전환 / 페이드)"]

        StudentController -->|"이동 명령"| WaypointNavigator
        WaypointNavigator -->|"포탈 이동"| ScenePortal
    end

    %% 4. UI Layer
    subgraph UILayer ["UI Layer (UI Toolkit)"]
        direction LR
        TimeUI["TimeUI<br/>(인게임 시계)"]
        ScheduleUI["ScheduleUI<br/>(시간표 UI)"]
    end

    %% 계층 간 연동
    DataLayer -->|"데이터 참조"| StudentController
    ScheduleManager -->|"일과 변경 이벤트"| StudentController
    TimeManager -.->|"이벤트 구독"| TimeUI
    ScheduleManager -.->|"이벤트 구독"| ScheduleUI
```

---

## 3. 주요 구현 내용 (Key Features)

### 1) ScriptableObject 기반 데이터 주도 설계 (Data-Driven Architecture)
* **`Student.cs` (ScriptableObject)**
  * 학생별 기본 스탯, 성장 수치, 미래 직업 계산 로직 및 주간 시간표(`DaySchedule[]`)를 에셋 단위로 분리하여 관리
* **`Lesson.cs` (ScriptableObject)**
  * 수업/활동 유형(`ActivityType`: 수업, 자습, 아르바이트, 휴식 등), 목표 장소(`locationName`), 스태미나 소모/회복량, 스탯 상승치, 비용/수입 데이터를 독립된 에셋으로 정의
  * 코드 수정 없이 인스펙터에서 새로운 수업 및 학생 데이터를 손쉽게 확장할 수 있는 구조 확보

### 2) 웨이포인트 네비게이션 & 씬 간 이동 (Navigation)
* **`WaypointNavigator.cs` / `WaypointNode.cs`**
  * 노드 그래프 기반으로 2D 맵 상에서 NPC가 목적지까지 최단 경로로 이동하도록 구현
  * 다음 노드 방향을 계산하여 스프라이트 4방향 이동 애니메이션 파라미터(`DirX`, `DirY`, `IsMoving`) 자동 갱신
* **`ScenePortal.cs` / `BridgeTrigger.cs`**
  * 건물 내부(교실/복도)와 외부 맵 등 다중 씬 환경에서 스폰 지점과 목표 포탈 ID를 매핑하여 연속적인 경로 이동 지원
  * 씬 전환 시 `FadeManager`를 통한 자연스러운 화면 페이드 연동

### 3) FSM 기반 NPC 행동 및 스케줄 시스템 (Character & Systems)
* **`StudentController.cs`**
  * 상태 머신(FSM)을 기반으로 학생 NPC의 상태(`Idle`, `Walk`, `InClass`, `Rest` 등) 전이 관리
  * `ScheduleManager`로부터 시간대별 일과 이벤트를 수신하여 목표 지점 갱신 및 행동 수행
* **`ScheduleManager.cs`**
  * 주간 시간표 데이터를 관리하고, 인게임 시간 흐름에 따라 등록된 학생 인스턴스에 일괄 이벤트 전달

### 4) 인게임 시간 엔진 (World Time)
* **`TimeManager.cs` / `WorldTime.cs`**
  * 델타 타임 기반으로 게임 내 시간(분, 시, 일)을 연산하고 배속(1x, 2x, 4x) 조절 기능 지원
  * 시간이 변경될 때마다 C# Action 이벤트를 발생시켜 UI와 스케줄러가 느슨하게 결합(Loose Coupling)되도록 설계

### 5) UI Toolkit 기반 시간표 & 시계 UI (UI)
* **`ScheduleUI.cs` / `ScheduleUI.uss` / `TimeUI.cs`**
  * Unity UI Toolkit을 활용하여 반응형 시간표 인터페이스 구성
  * 현재 시간대에 진행 중인 수업을 강조 표시하고, 시간 변경 이벤트를 구독하여 실시간 갱신

### 6) 스프라이트시트 애니메이션 자동 생성 에디터 툴 (Editor)
* **`CharacterAnimationGenerator.cs`**
  * 2D 스프라이트시트의 인덱스를 정렬 및 분석하여 9개 모션 × 4방향 (총 36개 클립) 및 Blend Tree를 포함한 Animator Controller를 에디터 메뉴에서 일괄 생성하는 도구
  * 반복적인 2D 애니메이션 클립 생성 및 파라미터 연결 작업 간소화

---

## 4. 디렉토리 구조 (Directory Structure)

```text
Scripts/
├── Character/
│   ├── Student.cs                      # 학생 데이터 ScriptableObject
│   └── StudentController.cs            # FSM 기반 학생 행동 제어
├── Data/
│   └── Lesson.cs                       # 수업/활동 데이터 ScriptableObject
├── Navigation/
│   ├── WaypointNavigator.cs            # 경로 탐색 및 이동 제어
│   ├── WaypointNode.cs                 # 이동 경로 노드
│   ├── ScenePortal.cs                  # 씬 전환 및 스폰 포탈
│   └── BridgeTrigger.cs                # 지형 및 레이어 전환 트리거
├── World/
│   ├── WorldTime.cs                    # 시간 데이터 구조체
│   └── TimeManager.cs                  # 인게임 시간 매니저
├── Systems/
│   ├── ScheduleManager.cs              # 일과 스케줄 매니저
│   └── FadeManager.cs                  # 화면 페이드 전환 싱글톤
├── UI/
│   ├── ScheduleUI.cs                   # UI Toolkit 기반 스케줄 UI
│   ├── ScheduleUI.uss                  # 스케줄 UI 스타일시트
│   └── TimeUI.cs                       # 인게임 시계 UI
├── Gameplay/
│   ├── CameraFollow2D.cs               # 2D 타겟 추적 카메라
│   └── PlayerController2D.cs           # 플레이어 조작
└── Editor/
    └── CharacterAnimationGenerator.cs  # 2D 캐릭터 애니메이션 생성 에디터 툴
```
