using System;
using System.Collections.Generic;

namespace Tartarus.Domain.Entities
{
    public sealed class StageZone
    {
        public int ZoneIndex { get; }
        public string ZoneName { get; }
        public string ObjectiveText { get; }
        public bool IsBossZone { get; }
        public int TotalEnemies { get; private set; }
        public int RemainingEnemies { get; private set; }
        public bool IsCleared => RemainingEnemies <= 0;

        public StageZone(int zoneIndex, string zoneName, string objectiveText, bool isBossZone = false)
        {
            ZoneIndex = zoneIndex;
            ZoneName = zoneName;
            ObjectiveText = objectiveText;
            IsBossZone = isBossZone;
        }

        public void RegisterEnemy()
        {
            TotalEnemies++;
            RemainingEnemies++;
        }

        public void NotifyEnemyDefeated()
        {
            if (RemainingEnemies > 0) RemainingEnemies--;
        }
    }

    public sealed class StageProgressionState
    {
        private readonly List<StageZone> zones = new List<StageZone>();
        public int CurrentZoneIndex { get; private set; }
        public bool IsMissionCleared { get; private set; }

        public StageZone CurrentZone => (CurrentZoneIndex >= 0 && CurrentZoneIndex < zones.Count) ? zones[CurrentZoneIndex] : null;
        public IReadOnlyList<StageZone> Zones => zones;

        public event Action<StageZone> OnZoneCleared;
        public event Action<StageZone> OnZoneAdvanced;
        public event Action OnMissionCleared;

        public void AddZone(StageZone zone)
        {
            zones.Add(zone);
        }

        public void AdvanceFromMovementZone()
        {
            if (CurrentZone != null && CurrentZone.TotalEnemies == 0 && !IsMissionCleared)
            {
                CompleteCurrentZone();
            }
        }

        public void NotifyEnemyDefeatedInZone(int zoneIndex)
        {
            if (zoneIndex < 0 || zoneIndex >= zones.Count) return;
            StageZone zone = zones[zoneIndex];
            bool wasCleared = zone.IsCleared;
            zone.NotifyEnemyDefeated();

            if (!wasCleared && zone.IsCleared)
            {
                OnZoneCleared?.Invoke(zone);
                if (zoneIndex == CurrentZoneIndex)
                {
                    AdvanceToNextZone();
                }
            }
        }

        private void CompleteCurrentZone()
        {
            StageZone cleared = CurrentZone;
            if (cleared == null) return;
            OnZoneCleared?.Invoke(cleared);
            AdvanceToNextZone();
        }

        private void AdvanceToNextZone()
        {
            if (CurrentZoneIndex + 1 < zones.Count)
            {
                CurrentZoneIndex++;
                OnZoneAdvanced?.Invoke(CurrentZone);
            }
            else if (!IsMissionCleared)
            {
                IsMissionCleared = true;
                OnMissionCleared?.Invoke();
            }
        }
    }
}
