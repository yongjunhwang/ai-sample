using Tartarus.Domain.Entities;

namespace Tartarus.Application.UseCases
{
    public sealed class TakeDamageUseCase
    {
        public float Execute(Health target, float rawAmount, HitboxType hitbox, float currentTime, bool armorPiercing = false)
        {
            if (target == null || target.IsDead) return 0f;
            DamageInfo info = new DamageInfo(rawAmount, hitbox, armorPiercing);
            return target.ApplyDamage(info, currentTime);
        }
    }

    public sealed class StageProgressionUseCase
    {
        public StageProgressionState State { get; }

        public StageProgressionUseCase(StageProgressionState state)
        {
            State = state;
        }

        public void EnterZone(int zoneIndex)
        {
            if (State.CurrentZoneIndex == 0 && zoneIndex >= 1)
            {
                State.AdvanceFromMovementZone();
            }
        }

        public void ReportEnemyDefeated(int zoneIndex)
        {
            State.NotifyEnemyDefeatedInZone(zoneIndex);
        }
    }
}
