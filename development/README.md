# FPS 게임 프로토타입 개발 가이드 (`development`)

본 프로젝트는 **Unity 6.3.8 (URP)** 환경에서 **`sample.md` (`PROJECT: TARTARUS / OMEGA PROTOCOL`)** 컨셉의 **3D 다층 수직 오픈스카이 아레나(`SEC-04 EXCAVATION CRATER`, 2층 캣워크/저격 타워, 생체비행 드래곤 보스 `ARCHDREADRAZE`, 펄스 카빈/무기군, 야간투시/열화상/택티컬 라이트, 사이버네틱 HUD)**과 **클라우드 LLM(DeepSeek) 기반 전술 적 AI**를 결합한 FPS 수직 슬라이스(Vertical Slice) 프로토타입입니다. 유지보수성과 확장성을 위해 **Clean Architecture** 원칙에 따라 설계되었습니다.

---

## 1. 아키텍처 개요 (Clean Architecture)

Unity 엔진 의존성(`MonoBehaviour`, 렌더링, UI, 프레임 라이프사이클)과 비즈니스 로직을 명확히 분리하여, 순수 도메인 로직의 독립성과 테스트 용이성을 보장합니다.

```mermaid
flowchart TD
    subgraph Infrastructure ["4. Infrastructure & Drivers (Unity Engine & External)"]
        UnityMB["MonoBehaviour View & Engine<br/>- ArenaEnvironmentView (오픈스카이/문라이트/캣워크/안개)<br/>- VisionModeView (NVG/Thermal/Flashlight)<br/>- WeaponView & BossFlightBreathView<br/>- CanvasHUDView (No-Wrap 전술 3D HUD)"]
        NetIO["External Drivers<br/>- UnityWebRequest (DeepSeek REST)<br/>- Local File IO (api_config.json)"]
    end

    subgraph Adapters ["3. Interface Adapters (Gateways & Presenters)"]
        DeepSeekGateway["DeepSeekLLMGateway<br/>(ILLMGateway 구현체)"]
        Presenters["HUDPresenter / VisionPresenter<br/>HitFeedbackPresenter / AudioPresenter"]
        InputAdapter["PlayerInputController<br/>(L-Click 사격, R 재장전, N/T 투시, F 라이트, Space 점프, C/Z 자세)"]
    end

    subgraph Application ["2. Application / Use Cases"]
        CombatUC["FireWeaponUseCase / ReloadWeaponUseCase<br/>TakeDamageUseCase"]
        TacticalUC["ToggleVisionModeUseCase (NVG/Thermal/Light)<br/>RequestTacticalDecisionUseCase"]
        Ports["경계 인터페이스 (Ports)<br/>- IHUDViewPort, IVisionModePort<br/>- IWeaponViewPort, IAudioPort, ILLMGateway"]
    end

    subgraph Domain ["1. Domain / Entities (Pure C# - No Unity Dependency)"]
        Entities["Entity & Value Objects<br/>- Health, ShieldMatrix, WeaponStats, AmmoState<br/>- VisionModeState (Normal/NVG/Thermal), TacticalFlashlight<br/>- BossDragonState, TacticalSituation, TacticalPlan"]
        Rules["비즈니스 규칙<br/>- 잔탄/재장전, 실드·체력 차감, 3D 고저차 위협도 연산<br/>- 탄퍼짐/반동 연산, 공중/부위별(Core/Head) 치명타"]
    end

    Infrastructure --> Adapters
    Adapters --> Application
    Application --> Domain
```

---

## 2. 폴더 구조 및 계층별 책임

```text
Assets/Scripts/
├── 1_Domain/                  # 순수 C# (UnityEngine 의존성 없음)
│   ├── Entities/              # Health, ShieldMatrix, WeaponStats, BossDragonEntity, TacticalPlan
│   ├── ValueObjects/          # DamageInfo, AmmoState, VisionModeType, ThreatProximityInfo, Vector3D
│   └── Services/              # SpreadCalculator, RecoilPattern, HeadBobCalculator, ThreatEvaluator
│
├── 2_Application/             # 유스케이스 및 인터페이스 포트
│   ├── UseCases/              # FireWeaponUseCase, ReloadWeaponUseCase, ToggleVisionModeUseCase,
│   │                          # ToggleFlashlightUseCase, TakeDamageUseCase, RequestTacticalDecisionUseCase
│   ├── Ports/                 # IHUDViewPort, IVisionModePort, IWeaponViewPort, IAudioPort, ILLMGateway
│   └── DTOs/                  # TacticalRequestDto, TacticalResponseDto, TelemetryStatusDto
│
├── 3_Adapters/                # 변환기 및 어댑터
│   ├── Gateways/              # DeepSeekLLMGateway (ILLMGateway 구현)
│   ├── Presenters/            # HUDPresenter, VisionModePresenter, HitFeedbackPresenter, AudioPresenter
│   └── Controllers/           # PlayerInputController, TacticalEnemyAIController
│
└── 4_Infrastructure/          # Unity Engine 의존 코드
    ├── UnityViews/            # ArenaEnvironmentView, VisionPostProcessView, WeaponView,
    │                          # DragonFlightBreathController, CharacterControllerView, CanvasHUDView
    ├── Config/                # ApiConfigLoader (api_config.json 로드)
    └── Composition/           # Stage1SceneContext (의존성 조립 및 DI Root)
```

---

## 3. 핵심 3D 입체 환경 & 전술 시스템 명세

### 1) 3D 수직 오픈스카이 아레나 & 비전 모드 (`SEC-04 EXCAVATION CRATER`)
- **개방형 3D 다층 지형**: 상공이 열린 거대 분화구 지면(8×8m 모듈), 2층 공중 캣워크(6m) 및 연결 계단(4m), 30도 접근 램프, 팔각형 저격 타워(8m), 오픈 트러스 아치 골조.
- **라이팅 & 스카이박스**: 외계 행성 상공 문라이트(Moonlight), 바닥 지수 안개(`FogExp2`, `#020408`), 캣워크 시안 LED 유도 스트립(`#06b6d4`), 보스 강하 경보 적색 점멸등(`#ff1e1e`), 플레이어 총기 부착 택티컬 스팟라이트(`#cffafe`).
- **3D 입체 전투 메커니즘**:
  - **수직성(Verticality)**: 2층 캣워크 및 타워를 통한 상하 사격각 확보, 난간 하프 엄폐를 활용한 고지대 방어.
  - **공중 결전 보스전**: 비행형 메카 드래곤(`CH_Boss_ArchDreadRaze`)이 열린 상공에서 활공하며 급강하 및 전방위 플라즈마 브레스 폭격 수행.
- **전술 투시 모드 전환 (`N` / `T` / `F` 키 및 하단 HUD 버튼 연동)**:
  - **야간투시 (`NVG`, `N` 키)**: 그린 나이트비전 오버레이(`#12ff6e`) 및 다크 그린 안개(`#063311`).
  - **열화상 (`Thermal`, `T` 키)**: 오렌지/바이올렛 열원 강조 오버레이 및 다크 바이올렛 안개(`#19082b`).
  - **택티컬 라이트 (`F` 키)**: 총열 하단 고광량 손전등 On/Off 토글.

### 2) 사이버네틱 HUD & 텍스트 잘림/세로 줄바꿈 방지 설계
- **상단 바 (Top Bar)**:
  - **좌측 작전 텔레메트리**: `SEC-04 EXCAVATION`, `REC [00:41:19]`, `O2: 97.4% | TEMP: -4.2°C | RAD: 14 mSv/h`, `ATMOSPHERE: CONTAMINATED / BIO-HAZARD L-4`.
  - **중앙 디지털 나침반**: 마우스 조준 각도에 실시간 반응하는 방위각(`NW 315 | N 004° | 045 NE`) 및 `TARGET: SPECIMEN-09 EXTERMINATION`.
  - **우측 근접 위협 경보**: `PROXIMITY ALERT : CRITICAL`, 5단 분할 위협 게이지, 실시간 괴수 거리(`HOSTILE TARGET / DIST: 14.2 M`).
- **중앙 조준기 (Center Reticle)**:
  - 시안 이중 회전 링, 4방향 시안 브래킷, 사격 시 확장 펄스, 적색 타깃 락 코너 브래킷 + `LOCKED: BIOTITAN // HOSTILE`.
- **하단 바 (Bottom Bar - 글자 세로 깨짐·잘림 원천 차단)**:
  - **하단 좌측**: `SHIELD MATRIX (85%)` 시안 바, `VITALITY (100%)` 에메랄드 바, `BATTERY: 98% | STAMINA: OPTIMAL`.
  - **하단 중앙**: 클릭 가능한 5종 전술 컨트롤 버튼(`[사격 FIRE]`, `[재장전]`, `[야간투시]`, `[열화상]`, `[택티컬 라이트]`) 및 키보드/마우스 조작 가이드 레전드.
  - **하단 우측**: 360도 스윕 라인이 회전하는 **30M 미니맵 레이더**(플레이어 시안 도트 & 몬스터 적색 블립) + **펄스 카빈 탄약 매트릭스**(`PULSE CARBINE / FULL-AUTO`, `36 / 45`, 잔탄 바, `MAG: 4/4 | TYPE: KINETIC-PL`).
  - **UI 텍스트 보호 규칙**: 샘플 화면에서 창 폭이 좁을 때 버튼 텍스트가 세로로 꺾이거나 잘리던 현상을 막기 위해, 모든 UI 텍스트에 **`TextWrappingMode.NoWrap`(단일 행 고정)**과 **`ContentSizeFitter` 가변 가로 폭 + 최소 패딩**을 적용하여 실제 화면에서는 모든 한글/영문 문구가 한 줄로 깔끔하게 출력됩니다.

---

## 4. 단계별 개발 마일스톤

| 단계 | 목표 | 주요 산출물 |
|:---:|:---|:---|
| **Phase 1** | **도메인 & 유스케이스 코어 정의** | 순수 C# 엔티티(체력/실드/탄약/비전/위협도), 유스케이스, 포트 인터페이스 |
| **Phase 2** | **지하 복도 환경 & 다크 호러 라이팅 구축** | 60m 복도 모듈, 다크 네이비 안개, 적색 비상 점멸등, 시안 네온, 택티컬 라이트 |
| **Phase 3** | **펄스 카빈 & 바이오타이탄(Specimen-09) 구현** | 1인칭 무기(홀로그램 탄약창/반동/머즐플래시), 생체 코어 발광 괴수 & 포자 미스트 |
| **Phase 4** | **사이버네틱 HUD (No-Wrap) & 비전 모드 연동** | 상/중/하단 HUD 전체, 30M 회전 레이더, NVG/열화상 오버레이, 합성 효과음 |
| **Phase 5** | **LLM 전술 AI 연동 & 통합 플레이 검증** | DeepSeek 전술 게이트웨이, 부위별 타격, UI 레이아웃 무결성(잘림 0건) 검증 |

---

## 5. 구현 완료된 FPS 전투 프로토타입 (`SampleScene.unity`)

1. **1인칭 무기 & 손 뷰모델 (`FPS_Arms_Valkyrie.fbx`, `FPSWeaponView.cs`)**:
   - **소총 수직 정렬 파지 자세**: 이전의 비스듬한 갱스터 파지 각도를 완전히 바로잡아, **소총을 수직으로 똑바로 세워 조리쇠가 정위치(+Y)를 향하도록 교정**했습니다.
   - **Mixamo Vanguard 공용 1인칭 팔·손 & 무기 소켓 연동 (`FPSVanguardHands.cs`, `FPS_Vanguard.controller`)**:
     - 임시 도형 팔·손을 완전히 제거하고, Mixamo `Vanguard`(Humanoid 리깅, 손가락 본 포함)를 `WeaponHolder` 하위에 배치했습니다(1인칭 시 머리/목 본·바이저 숨김).
     - `mixamorig:RightHand` 하위에 공용 **`WeaponHandSocket`**을 구성해, 현재 `ARC-42`뿐만 아니라 향후 추가되는 모든 총기를 소켓에 장착하기만 하면 왼손 전방 핸드가드 파지(`Rifle Aiming Idle`), 사격(`Firing Rifle`), 재장전(`Reloading`) 애니메이션이 자동 연동됩니다.
   - **전용 뷰모델 카메라(`WeaponCamera`) & 정조준(ADS) 영점 정렬**: `WeaponViewmodel` 레이어(8번)와 Depth-Only 오버레이 카메라(`WeaponCamera`, `nearClipPlane = 0.01m`, `Depth = 1`)를 분리 구성했습니다. Vanguard `Rifle Aiming Idle` 손 각도로 인해 총열이 카메라 정면 대비 좌측 `11.88°`/상단 `5.14°` 틀어지던 오차를 `adsRotation = (5.75, 11.88, 1.08)`, `adsPosition = (0.1117, -0.206, 0.56)`으로 영점 보정하여 가늠쇠·총열 방향과 실제 레이캐스트 탄착점(화면 정중앙)을 일치시키고, 정조준 시 `TutorialStageHUD` 중앙 3px 적색 홀로 도트를 표시합니다.
   - **이동 자세 시스템 (`FPSController.cs`)**: 걷기(`WASD`), 달리기(`Shift`, 이동 속도 8.2 + FOV 67 부스트 + 달리기 무기 틸트), 앉기(`C` 토글 / `Left Ctrl` 홀드, 콜라이더/카메라 높이 부드러운 전환 + 천장 여유 검사), 점프(`Space`, 앉은 상태에서 누르면 기립) 구현 및 HUD 현재 자세(`STAND / CROUCH / SPRINT / AIR`) 표시.
   - **좌클릭 사격**: 연사 지원, 격발 사운드(`fire.mp3`), 탄피 배출 사운드(`bulletshells01.mp3`), 머즐 라이트.
   - **총구 발사점(MuzzlePoint) 정위치 교정**: 이전 더미 본 축 불일치로 인해 총알이 화면 왼쪽에서 나가던 문제를 해결하여, 소총 총열 앞쪽 끝(`Real_MuzzlePoint`, Viewport: 0.57, 0.34, 0.85m 전방)에서 정밀하게 예광탄(Cyan Tracer)과 레이캐스트가 크로스헤어를 향해 일직선으로 발사되도록 교정했습니다.
   - **R키 Mixamo 전술 재장전 (`reloadDuration = 4.2s` 자동 배속 연동)**: `FPSWeaponView.reloadDuration`(`4.2s`)에 맞춰 Mixamo `Reloading` 클립(원본 `3.30s`) 재생 속도를 자동 보정하고, 장전 구간 중 탄창이 실제 왼손을 따라 분리·삽입되며 노리쇠 타격음(`kick.wav`)과 동기화됩니다.
2. **절차적 스프링 반동 (Procedural Recoil) & 흔들림**:
   - 총기 물리적 킥백(Kickback) 및 상탄 들림, 스프링 감쇠 복원.
   - 플레이어 카메라 에임 쉐이크(Camera Pitch Recoil) 연동.
   - 마우스 시점 회전 및 이동에 따른 걷기 흔들림(Weapon Sway & Bobbing).
3. **피탄 타격감 & 물리적 피격 반응 (`HitImpactSystem.cs`, `EnemyCombatAI.cs`)**:
   - **시야를 가리지 않는 정밀 피탄 VFX**: `ParticleSystemScalingMode.Hierarchy` 스케일링과 Stretched Billboard 속도 클램핑으로 과도했던 3m 혈흔 블롭·붉은 가시 스파크를 제거하고, 생체 몬스터 피격 시 콤팩트한 다크 크림슨 미스트(`0.13x`) + 사이버네틱 장갑 스파크(`0.24x`, 크리티컬 시 골드 스파크 `0.32x`)가 탄착점에 간결하게 터지도록 교정.
   - **전신 PBR 발광 플래시 + 방향성 본 플린치 + 경직·넉백**: 피격 시 몬스터의 모든 PBR 머티리얼 슬롯(`Stalker` 19종 / `GuardianBeast` 49종 / `Dragon` 10종)이 `MaterialPropertyBlock` `_EmissionColor`로 즉각 점멸하며, `LateUpdate` 감쇄 스프링으로 `Chest`/`Neck`/`Head`/어깨 본이 탄환 진행 방향을 따라 뒤로 젖혀지고(`Hit-Flinch`), 순간 히트스톱(`0.065~0.095s`)·경직·넉백 슬라이드 및 총알 방향 기반 후방 사망 붕괴를 수행.
   - **GuardianBeast 원본 PBR 49슬롯 복원 & 드래곤 브레스 정밀 보정**: `CH_Monster_GuardianBeast.blend`의 147개 원본 PBR 텍스처(Albedo/Normal/Metallic)를 전부 추출·바인딩하고, 드래곤 화염 브레스도 `Hierarchy` 스케일로 화면 과노출을 방지.
   - **월드스페이스 적 체력 바 & 플로팅 데미지 (`TutorialStageHUD.cs`)**: 피격된 몬스터 머리 위 실시간 체력 바(흰색 잔상 게이지 포함) 및 플로팅 데미지(`-35`, `CRIT -70`) 출력.
4. **4구역 튜토리얼 진행 맵 & Clean Architecture 스테이지 루프 (`1_Domain` ~ `4_Infrastructure`, `BuildTutorialStageMap.cs`)**:
   - **기본 도형 0개**: 실제 FBX 에셋(`SM_Crater_Floor_8x8`, `SM_Blast_Wall_4m`, `SM_Cover_Low_Barricade`, `CH_Monster_Stalker`, `CH_Monster_GuardianBeast`)만으로 4개 구역 진행 맵 조립 (`Tartarus/Build 4-Zone Tutorial Stage Map`).
   - **4종 무기 실시간 교체 (`WeaponSwitcher.cs`, `1~4` 키 / 마우스 휠)**: `design/Weapons/`에서 익스포트한 실제 Blender 무기 4종을 Vanguard `WeaponHandSocket`에 공용 장착해 즉시 전환 가능합니다 (`[1] ARC-42 소총`, `[2] Aegis-300 SMG`, `[3] Bergelmir-09 샷건(6발 산탄)`, `[4] Kronos-V 레일 DMR(고배율 정조준)`).
   - **진행 흐름**: `ZONE 1(기동 체크)` → `ZONE 2(Stalker 3기 섬멸 → 방폭문 개방)` → `ZONE 3(Stalker 2기 + 정예 Guardian 1기 섬멸 → 보스 게이트 개방)` → `ZONE 4(최종 드래곤 보스 ARCH-DREADRAZE 2페이즈 토벌 → 미션 클리어)`.
   - **Composition Root (`Stage1SceneContext.cs`)**: 순수 C# 도메인(`Health` OSP, `BossEntity` 2페이즈, `StageProgressionState`)·유스케이스·`StageHUDPresenter`·`EnemyCombatAI`·`ZoneBlastGate`·`TutorialStageHUD` 단일 조립.
5. **사이버네틱 HUD (`TutorialStageHUD.cs`)**:
   - 좌측 상단 구역 목표 및 잔여 적 카운터, 상단 중앙 보스 체력/페이즈 바, 중앙 크로스헤어·크리티컬 히트마커·구역 클리어 배너, 좌측 하단 플레이어 체력·자세(`STAND/CROUCH/SPRINT/AIR`)·조작 가이드, 우측 하단 탄약/리로드 표시, 클리어/패배 시 `[F5]` 재시작.

