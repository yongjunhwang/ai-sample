using Tartarus.Application.Ports;
using Tartarus.Domain.Entities;

namespace Tartarus.Adapters.Presenters
{
    public sealed class StageHUDPresenter
    {
        private readonly IHUDViewPort hudView;
        private readonly IAudioPort audioPort;
        private readonly StageProgressionState progression;
        private readonly Health playerHealth;
        private BossEntity activeBoss;

        public StageHUDPresenter(
            IHUDViewPort hudView,
            IAudioPort audioPort,
            StageProgressionState progression,
            Health playerHealth)
        {
            this.hudView = hudView;
            this.audioPort = audioPort;
            this.progression = progression;
            this.playerHealth = playerHealth;

            this.playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
            this.playerHealth.OnDied += HandlePlayerDied;
            this.progression.OnZoneCleared += HandleZoneCleared;
            this.progression.OnZoneAdvanced += HandleZoneAdvanced;
            this.progression.OnMissionCleared += HandleMissionCleared;

            RefreshAll();
        }

        public void BindBoss(BossEntity boss)
        {
            if (activeBoss != null)
            {
                activeBoss.OnHealthChanged -= HandleBossHealthChanged;
                activeBoss.OnPhaseChanged -= HandleBossPhaseChanged;
            }

            activeBoss = boss;
            if (activeBoss != null)
            {
                activeBoss.OnHealthChanged += HandleBossHealthChanged;
                activeBoss.OnPhaseChanged += HandleBossPhaseChanged;
            }
        }

        public void NotifyEnemyHit(bool isCritical)
        {
            hudView?.ShowHitmarker(isCritical);
            audioPort?.PlayHitConfirm(isCritical);
            RefreshObjective();
        }

        public void RefreshAll()
        {
            HandlePlayerHealthChanged(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            RefreshObjective();
            if (activeBoss != null && progression.CurrentZone != null && progression.CurrentZone.IsBossZone)
            {
                hudView?.SetBossHealth(true, activeBoss.BossName, activeBoss.CurrentHealth, activeBoss.MaxHealth, activeBoss.Phase);
            }
            else
            {
                hudView?.SetBossHealth(false, string.Empty, 0f, 1f, 1);
            }
        }

        public void Dispose()
        {
            playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
            playerHealth.OnDied -= HandlePlayerDied;
            progression.OnZoneCleared -= HandleZoneCleared;
            progression.OnZoneAdvanced -= HandleZoneAdvanced;
            progression.OnMissionCleared -= HandleMissionCleared;
            BindBoss(null);
        }

        private void RefreshObjective()
        {
            StageZone zone = progression.CurrentZone;
            if (zone == null) return;
            hudView?.SetObjective(zone.ZoneName, zone.ObjectiveText, zone.RemainingEnemies, zone.TotalEnemies);
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            hudView?.SetPlayerHealth(current, max);
        }

        private void HandlePlayerDied()
        {
            hudView?.ShowMissionResult(false);
        }

        private void HandleZoneCleared(StageZone zone)
        {
            audioPort?.PlayGateOpen();
            hudView?.ShowBanner($"{zone.ZoneName} CLEAR", "방폭문이 개방되었습니다. 다음 구역으로 전진하세요.", 3.0f);
        }

        private void HandleZoneAdvanced(StageZone nextZone)
        {
            RefreshObjective();
            if (nextZone.IsBossZone && activeBoss != null)
            {
                hudView?.SetBossHealth(true, activeBoss.BossName, activeBoss.CurrentHealth, activeBoss.MaxHealth, activeBoss.Phase);
                hudView?.ShowBanner("WARNING: BOSS DETECTED", $"{activeBoss.BossName} 토벌 개시!", 3.5f);
            }
        }

        private void HandleBossHealthChanged(float current, float max)
        {
            if (activeBoss == null) return;
            bool visible = !activeBoss.IsDead && progression.CurrentZone != null && progression.CurrentZone.IsBossZone;
            hudView?.SetBossHealth(visible, activeBoss.BossName, current, max, activeBoss.Phase);
        }

        private void HandleBossPhaseChanged(int newPhase)
        {
            audioPort?.PlayBossPhaseChange();
            hudView?.ShowBanner($"BOSS PHASE {newPhase}", $"{activeBoss.BossName} 폭주 상태 진입!", 3.0f);
        }

        private void HandleMissionCleared()
        {
            audioPort?.PlayMissionClear();
            hudView?.SetBossHealth(false, string.Empty, 0f, 1f, 1);
            hudView?.ShowMissionResult(true);
        }
    }
}
