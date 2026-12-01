using System.Collections.Generic;
using UnityEngine;
using Tartarus.Adapters.Presenters;
using Tartarus.Application.UseCases;
using Tartarus.Combat;
using Tartarus.Domain.Entities;
using Tartarus.Domain.Services;
using Tartarus.Infrastructure.UnityViews;

namespace Tartarus.Infrastructure.Composition
{
    /// <summary>
    /// Composition Root for Stage 1 Tutorial Progression Map (ZONE 1 -> ZONE 2 -> ZONE 3 -> ZONE 4 Boss).
    /// Instantiates Domain entities, Use Cases, Presenters, and binds all Unity scene Views in one place.
    /// </summary>
    public class Stage1SceneContext : MonoBehaviour
    {
        [Header("Scene Views")]
        [SerializeField] private FPSController playerController;
        [SerializeField] private TutorialStageHUD stageHud;

        private Health playerHealth;
        private HealthRegenService playerRegen;
        private TakeDamageUseCase takeDamageUseCase;
        private StageProgressionState progressionState;
        private StageProgressionUseCase progressionUseCase;
        private StageHUDPresenter hudPresenter;

        private readonly List<EnemyCombatAI> allEnemies = new List<EnemyCombatAI>();
        private readonly List<ZoneBlastGate> allGates = new List<ZoneBlastGate>();

        private void Awake()
        {
            if (playerController == null) playerController = FindObjectOfType<FPSController>();
            if (stageHud == null) stageHud = FindObjectOfType<TutorialStageHUD>();

            // 1. Domain layer instances (Pure C#)
            playerHealth = new Health(100f, enableOneShotProtection: true);
            playerRegen = new HealthRegenService(delayAfterDamage: 5.0f, regenPerSecond: 14.0f);

            progressionState = new StageProgressionState();
            progressionState.AddZone(new StageZone(0, "ZONE 1: 진입 및 기동", "WASD/Shift/Space/C로 이동해 전방 교전 구역으로 진입"));
            progressionState.AddZone(new StageZone(1, "ZONE 2: 1차 교전로", "엄폐물을 활용해 Stalker를 모두 처치하세요"));
            progressionState.AddZone(new StageZone(2, "ZONE 3: 전술 돌파 광장", "정예 몬스터 부대를 섬멸하고 보스 게이트를 여세요"));
            progressionState.AddZone(new StageZone(3, "ZONE 4: SEC-04 보스 아레나", "최종 보스 ARCH-DREADRAZE를 토벌하세요", isBossZone: true));

            // 2. Application layer use cases
            takeDamageUseCase = new TakeDamageUseCase();
            progressionUseCase = new StageProgressionUseCase(progressionState);

            // 3. Adapter layer presenter
            hudPresenter = new StageHUDPresenter(stageHud, stageHud, progressionState, playerHealth);

            // 4. Bind scene gates, triggers, and enemies
            allGates.AddRange(FindObjectsOfType<ZoneBlastGate>());
            progressionState.OnZoneCleared += HandleZoneClearedGates;
            progressionState.OnZoneAdvanced += HandleZoneAdvancedAggro;

            foreach (ZoneTriggerVolume trigger in FindObjectsOfType<ZoneTriggerVolume>())
            {
                trigger.Bind(HandleZoneEntered);
            }

            EnemyCombatAI[] foundEnemies = FindObjectsOfType<EnemyCombatAI>();
            foreach (EnemyCombatAI enemy in foundEnemies)
            {
                allEnemies.Add(enemy);
                if (enemy.ZoneIndex >= 0 && enemy.ZoneIndex < progressionState.Zones.Count)
                {
                    progressionState.Zones[enemy.ZoneIndex].RegisterEnemy();
                }

                enemy.Initialize(
                    takeDamageUseCase,
                    playerController != null ? playerController.transform : null,
                    HandlePlayerDamaged,
                    HandleEnemyDefeated,
                    HandleEnemyHitFeedback
                );

                if (enemy.IsBoss && enemy.BossEntity != null)
                {
                    hudPresenter.BindBoss(enemy.BossEntity);
                    DragonFlightBreathController dragonFlight = enemy.GetComponent<DragonFlightBreathController>();
                    if (dragonFlight != null)
                    {
                        dragonFlight.Bind(playerController != null ? playerController.transform : null, HandlePlayerDamaged);
                    }
                }
            }

            if (stageHud != null)
            {
                stageHud.RegisterEnemies(allEnemies);
            }

            hudPresenter.RefreshAll();
        }

        private void Update()
        {
            if (playerRegen != null && playerHealth != null)
            {
                playerRegen.Tick(playerHealth, Time.time, Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            if (progressionState != null)
            {
                progressionState.OnZoneCleared -= HandleZoneClearedGates;
                progressionState.OnZoneAdvanced -= HandleZoneAdvancedAggro;
            }
            hudPresenter?.Dispose();
        }

        private void HandleZoneEntered(int zoneIndex)
        {
            progressionUseCase.EnterZone(zoneIndex);
            ActivateEnemiesInZone(zoneIndex);
        }

        private void HandleZoneClearedGates(StageZone clearedZone)
        {
            for (int i = 0; i < allGates.Count; i++)
            {
                if (allGates[i] != null && allGates[i].UnlockWhenZoneCleared == clearedZone.ZoneIndex)
                {
                    allGates[i].OpenGate();
                }
            }
        }

        private void HandleZoneAdvancedAggro(StageZone nextZone)
        {
            if (nextZone != null)
            {
                ActivateEnemiesInZone(nextZone.ZoneIndex);
            }
        }

        private void ActivateEnemiesInZone(int zoneIndex)
        {
            for (int i = 0; i < allEnemies.Count; i++)
            {
                if (allEnemies[i] != null && allEnemies[i].ZoneIndex == zoneIndex && !allEnemies[i].IsDead)
                {
                    allEnemies[i].ActivateZoneAggro();
                }
            }
        }

        private void HandlePlayerDamaged(float rawDamage)
        {
            float dealt = takeDamageUseCase.Execute(playerHealth, rawDamage, HitboxType.Body, Time.time);
            if (dealt > 0f)
            {
                playerRegen.NotifyDamaged(Time.time);
            }
        }

        private void HandleEnemyHitFeedback(bool isCritical)
        {
            hudPresenter.NotifyEnemyHit(isCritical);
        }

        private void HandleEnemyDefeated(int zoneIndex, EnemyCombatAI enemy)
        {
            progressionUseCase.ReportEnemyDefeated(zoneIndex);
            hudPresenter.RefreshAll();
        }
    }
}
