# 개발 작업 계획서 (`development/plan.md`)

본 문서는 Unity FPS 프로젝트의 **Clean Architecture 기반 코딩 및 스테이지 1 구축 작업 목록(WBS)**을 정의합니다.

---

## 작업 진행 현황 요약

> **현재 진행 상태**: FPS 전투 핵심 프로토타입 구현 완료 (1인칭 손/총기 뷰모델, 우클릭 정조준 조리쇠 정렬, 절차적 물리 반동, 탄창 분리 리로드 애니메이션, 피탄/폭발 타격 VFX 및 사운드, 몬스터 피격 피드백, 사이버네틱 HUD 구현 완료).

```mermaid
gantt
    title 개발 스프린트 로드맵
    dateFormat  YYYY-MM-DD
    section 완료 작업
    Blender 에셋 익스포트 및 1인칭 손 리그 :done, d0, 2026-11-14, 1d
    FPS 컨트롤러 및 정조준(ADS) 조리쇠 정렬 :done, d1, 2026-11-14, 1d
    절차적 스프링 반동 & 탄창 교체 리로드 :done, d2, 2026-11-14, 1d
    피탄 스파크/폭발 타격감 VFX 및 사운드 연동 :done, d3, 2026-11-14, 1d
    몬스터 피격 반응(경직/점멸) & 사이버네틱 HUD :done, d4, 2026-11-14, 1d
    section 후속 고도화
    다층 수직 아레나 확장 및 순수 C# 도메인 분리 :active, p1, 2026-11-15, 2d
    DeepSeek LLM 전술 AI 어댑터 연동 :p2, after p1, 1d
```

---

## 핵심 프로토타입 구현 완료 체크리스트 (Current Sprint)

- [x] **1인칭 플레이어 & 무기 뷰모델 (`Assets/Scripts/Combat/`)**
  - [x] `FPSController.cs`: WASD 이동, 달리기(`Shift`, 속도 증가 + FOV 부스트 + 무기 틸트), 앉기(`C` 토글 / `Ctrl` 홀드, 콜라이더·카메라 높이 부드러운 전환 + 천장 충돌 검사), 점프(`Space`), 마우스 회전(Pitch/Yaw), 카메라 수직 반동 흡수
  - [x] `FPSWeaponView.cs`: 1인칭 전술 손/팔 + ARC-42 발키리 소총 뷰모델 렌더링
  - [x] **Mixamo Vanguard 공용 1인칭 팔·손 & 무기 소켓 연동 (`FPSVanguardHands.cs`, `FPS_Vanguard.controller`)**:
    - 임시 도형 팔/손을 제거하고 Mixamo `Vanguard` Humanoid 리그(손가락 포함) + `Rifle Aiming Idle` / `Firing Rifle` / `Reloading` 애니메이션 클립 적용
    - `RightHand/WeaponHandSocket` 공용 소켓 구조로 모든 총기에 왼손 전방 파지·사격·재장전 자동 연동
  - [x] **전술 재장전 (`reloadDuration = 4.2s`, Mixamo 클립 배속 자동 동기화)**:
    - `reloadDuration`에 맞춰 `Reloading` 클립 재생 속도를 자동 계산하고, 장전 구간 동안 탄창이 왼손을 따라 분리·삽입되며 `kick.wav` 노리쇠 타격음과 동기화
  - [x] **총구 MuzzlePoint 정렬 교정**: 이전 `Socket_Muzzle`이 개머리판 뒤쪽 좌측에 치우쳐 있어 총알이 화면 왼쪽에서 나가던 축 불일치 결함을 해결하고, 소총 메쉬 앞쪽 끝 실측 좌표(`Real_MuzzlePoint`, Viewport: 0.57, 0.34, 0.85m 전방)를 신규 생성·연결하여 **총알(예광탄)이 소총 총구 정위치에서 크로스헤어를 향해 시원하게 뻗어나가도록 완벽 교정**
  - [x] **정조준(ADS) 영점 정렬 & 투명 방지**: Vanguard 손 각도 오차(좌 `11.88°`/상 `5.14°`)를 `adsRotation = (5.75, 11.88, 1.08)`, `adsPosition = (0.1117, -0.206, 0.56)`으로 보정해 조준경·총열 방향과 실제 레이캐스트 탄착점(화면 중앙)을 정확히 일치시킴. 카메라 FOV 줌(60 → 45), `WeaponCamera`(NearClip `0.01m`) 분리 및 불투명 PBR 머티리얼로 에임 시 메쉬 잘림·투명화 원천 차단
  - [x] **절차적 반동(Recoil)**: 사격 시 총기 후방 킥백 및 상탄 들림 스프링 물리, 카메라 쉐이크
  - [x] **흔들림(Sway & Bobbing)**: 시점 회전 및 이동에 따른 자연스러운 관성 뷰모델 모션
- [x] **피탄 타격감 & 이펙트 시스템 (`HitImpactSystem.cs`)**
  - [x] 레이캐스트 탄착 판정 및 사이언 전자기 궤적(Cyan Tracer) 렌더링
  - [x] 금속/벽면 충돌 시: `Hit_01.prefab`, `Hit_02.prefab` 스파크 및 폭발 파티클
  - [x] 생체 몬스터 피격 시: `BloodEffect1.prefab` 혈흔 파티클 + 묵직한 타격음(`kick.wav`)
  - [x] 사격 시 총구 화염 광원 및 탄피 배출 사운드(`bulletshells01.mp3`)
- [x] **타겟 몬스터 시스템 (`TargetMonster.cs`)**
  - [x] `CH_Monster_GuardianBeast.fbx` 전방 배치 및 플레이어 시선 추적
  - [x] 피격 시 충격 넉백(Flinch) 및 외골격 적색 점멸(Hit Flash)
  - [x] 체력 관리, 사망 시 쓰러짐 및 4초 후 자동 리스폰
- [x] **사이버네틱 HUD (`FPSHUD.cs`)**
  - [x] 지향사격 십자 크로스헤어 (정조준 ADS 시 시야 확보를 위해 자동 숨김)
  - [x] 명중 시 화면 중앙 X자 히트마커(Hitmarker) 점멸
  - [x] 우측 하단 탄약 디스플레이(`30 / 120`) 및 리로드 상태 표시
  - [x] 상단 몬스터 체력 바(HP Bar) 및 좌측 하단 조작 가이드 오버레이


---

## 세부 작업 목록 (Checklist)

### Phase 1: Domain Layer (순수 C# - `Assets/Scripts/1_Domain/`)
> Unity 엔진 의존성이 없는 핵심 비즈니스 로직 및 수치 규칙

- [x] **자세 & 이동 도메인 (`Entities/PlayerStance.cs`)**
  - [x] `PlayerStance` (Stand, Crouch, Prone 열거형) & `StanceModifier` (이동 속도/콜라이더·카메라 높이/탄퍼짐 계수)
  - [x] `SpreadCalculator` (`Services/SpreadAndRecoil.cs`)
  - [ ] `HeadBobCalculator.cs` (추후 3단계 자세별 발소리 접지점 고도화)
- [x] **무기 · 체력 · 스테이지 진행 도메인**
  - [x] `WeaponType`, `FireMode`, `WeaponStats`, `AmmoState` (`Entities/WeaponTypes.cs`)
  - [x] `RecoilPattern`, `HealthRegenService` (`Services/SpreadAndRecoil.cs`)
  - [x] `HitboxType`, `DamageInfo`, `Health`(원샷 보호 OSP), `BossEntity`(2페이즈 전환·원킬 면제) (`Entities/Health.cs`)
  - [x] `StageZone`, `StageProgressionState` (`Entities/StageZone.cs` — 4개 구역 진행 및 보스 클리어 상태)
  - [ ] `LaserSightState.cs` / `BossAttackPatternUseCase.cs` (후속 고도화)
- [ ] **AI 전술 도메인**
  - [ ] `TacticalSituation.cs` (플레이어 거리, 체력, 주변 엄폐물 목록 데이터)
  - [ ] `TacticalPlan.cs` (행동 타입 TAKE_COVER/FLANK/CHARGE, 목표 좌표, LLM 대사)

---

### Phase 2: Application Layer (유스케이스 및 포트 - `Assets/Scripts/2_Application/`)
> 시스템 경계 및 비즈니스 흐름 제어

- [x] **유스케이스 (`UseCases/CombatUseCases.cs`)**
  - [x] `TakeDamageUseCase` (피격 부위 배율 계산 -> 체력 차감 -> 사망/페이즈 브로드캐스트)
  - [x] `StageProgressionUseCase` (구역 진입/섬멸 판정 -> 방폭문 개방 -> 최종 보스전 & 미션 클리어)
  - [ ] `FireWeaponUseCase.cs` / `ChangeStanceUseCase.cs` / `RequestTacticalDecisionUseCase.cs` (후속 분리)
- [x] **포트 인터페이스 (`Ports/CombatPorts.cs`)**
  - [x] `IHUDViewPort` (구역 목표, 플레이어 HP, 보스 HP/페이즈, 히트마커, 배너, 클리어 결과)
  - [x] `IAudioPort` (적중음, 방폭문 개방음, 보스 페이즈음, 클리어음)
  - [ ] `ILLMGateway.cs` / `INavMeshPort.cs` / `IWeaponViewPort.cs` / `ILaserSightPort.cs`

---

### Phase 3: Interface Adapters (`Assets/Scripts/3_Adapters/`)
> 데이터 변환 및 외부-내부 매개

- [x] **프레젠터 (`Presenters/StageHUDPresenter.cs`)**
  - [x] `StageHUDPresenter`: 플레이어 체력, 구역 진행도, 보스 체력/페이즈, 히트마커, 클리어 배너를 `IHUDViewPort`/`IAudioPort`에 바인딩
- [ ] **게이트웨이 & 전술 AI 컨트롤러 (후속)**
  - [ ] `DeepSeekLLMGateway.cs` / `TacticalEnemyAIController.cs`

---

### Phase 4: Infrastructure Layer (`Assets/Scripts/4_Infrastructure/`)
> Unity 엔진 컴포넌트 구현 및 의존성 주입

- [x] **전투 & 스테이지 뷰 (`UnityViews/`)**
  - [x] `EnemyCombatAI.cs`: Blender 키프레임 기반 `AnimatorController`(`Anim_Stalker`, `Anim_GuardianBeast`) 연동(`Idle`/`Run`/`Attack`), 전신 PBR `_EmissionColor` 피격 플래시, `LateUpdate` 방향성 상체·머리 본 플린치, 히트스톱·경직·넉백 슬라이드, 총알 방향 사망 붕괴 및 헤드샷 크리티컬
  - [x] `DragonFlightBreathController.cs`: Blender `Dragon_Fly`/`Dragon_Breath` 클립 기반 `Anim_ArchDreadRaze` 연동, `MouthSocket` 정밀 스케일 볼류메트릭 화염 브레스(`FlameEmissionEffect` + `FireEffect2`), 상공 선회·급강하 및 사망 추락 제어
  - [x] **피탄 VFX 정밀 보정 & 월드스페이스 전투 HUD (`HitImpactSystem.cs`, `TutorialStageHUD.cs`)**: 과도한 3m 혈흔 블롭을 `Hierarchy` 스케일 콤팩트 다크 크림슨 스프레이 + 사이버 장갑 스파크로 정밀화, 피격 몬스터 머리 위 실시간 HP 바(잔상 트레일) 및 플로팅 데미지(`-35` / `CRIT`) 추가
  - [x] **원본 PBR 텍스처 전체 추출·복원 & 야간 SF 라이팅**: `.blend` 원본 9종의 Albedo/Normal/Metallic 텍스처를 전부 추출해 드래곤(10슬롯)·Stalker(19슬롯)·GuardianBeast(49슬롯)·무기 3종·환경(바닥/벽/바리케이드)에 바인딩, Soft Shadows 및 외계 행성 야간 스카이박스(`M_Skybox_AlienNight`) 적용
- [x] **4구역 튜토리얼 진행 맵 빌더 (`Assets/Editor/BuildTutorialStageMap.cs`)**
  - [x] `Tartarus/Build 4-Zone Tutorial Stage Map`: 기본 도형 0개(실제 FBX 모델만 사용)로 ZONE 1(기동) → ZONE 2(Stalker 3기) → ZONE 3(Stalker 2기 + 정예 Guardian 1기) → ZONE 4(최종 보스 GUARDIAN BEAST ALPHA 2페이즈) 조립 및 `FPS_Player` Vanguard 뷰모델 보존

---

### Phase 5: Stage 1 Level & 통합 검증 (3D 다층 수직 아레나)
> 3D 오픈스카이 아레나 맵 배치 및 완성도 테스트

- [ ] **3D 아레나 레벨 조립**
  - [ ] 8m 단위 분화구 바닥 및 외곽 4m 방폭벽 배치
  - [ ] 4m 수직 계단, 30도 램프, 2층 공중 캣워크(6m) 및 저격 타워(8m) 배치
  - [ ] 오픈 트러스 아치 골조를 세워 상공 개방형 공간 확보
  - [ ] 하프 엄폐물(1.0m) 8개, 풀 엄폐물(2.4m) 6개, 공중 크레인 컨테이너 전술적 배치
  - [ ] 다층 3D Unity NavMesh 베이킹 (지상 및 2층 캣워크/계단 연결)
  - [ ] 플레이어 스폰 포인트 및 적 5종/비행 드래곤 보스 스폰 지점 설정
- [ ] **전투 루프 통합 테스트**
  - [ ] 지상-2층 캣워크 간 고저차 사격 및 시야각 검증
  - [ ] 플레이어 서기/앉기/포복, 점프 및 우클릭 조준 동작 검증
  - [ ] 무기군(메인/보조/발사체) 사격, 물리 반동 및 고저차 탄도 검증
  - [ ] 적 5종의 다층 NavMesh 전술(엄폐, 캣워크 우회, 돌격) 및 공중 보스 활공/브레스 패턴 검증
