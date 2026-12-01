using System;
using Tartarus.Domain.Entities;

namespace Tartarus.Domain.Services
{
    public static class SpreadCalculator
    {
        public static float ComputeSpreadDegrees(
            float baseSpread,
            PlayerStance stance,
            bool isAiming,
            float normalizedMoveSpeed,
            bool laserSightOn)
        {
            float stanceMult = StanceModifier.For(stance).SpreadMultiplier;
            float adsMult = isAiming ? 0.2f : 1.0f;
            float moveMult = 1.0f + Math.Max(0f, normalizedMoveSpeed) * (isAiming ? 0.25f : 0.75f);
            float laserMult = (!isAiming && laserSightOn) ? 0.7f : 1.0f;
            return baseSpread * stanceMult * adsMult * moveMult * laserMult;
        }
    }

    public sealed class RecoilPattern
    {
        public float VerticalKick { get; }
        public float HorizontalDrift { get; }
        public float MaxPitchAccumulation { get; }

        private float accumulatedPitch;

        public RecoilPattern(float verticalKick, float horizontalDrift, float maxPitchAccumulation = 6f)
        {
            VerticalKick = verticalKick;
            HorizontalDrift = horizontalDrift;
            MaxPitchAccumulation = maxPitchAccumulation;
        }

        public (float pitch, float yaw) ComputeNextShot(FireMode mode, bool isAiming, float randomSignedUnit)
        {
            float aimScale = isAiming ? 0.55f : 1.0f;
            float pitch = VerticalKick * aimScale;
            float yaw = HorizontalDrift * randomSignedUnit * aimScale;

            if (mode == FireMode.FullAuto)
            {
                accumulatedPitch = Math.Min(MaxPitchAccumulation, accumulatedPitch + pitch * 0.35f);
                yaw *= 1.0f + (accumulatedPitch / Math.Max(0.1f, MaxPitchAccumulation)) * 0.5f;
            }
            return (pitch, yaw);
        }

        public void Recover(float deltaTime, float recoveryRate)
        {
            accumulatedPitch = Math.Max(0f, accumulatedPitch - recoveryRate * deltaTime);
        }
    }

    public sealed class HealthRegenService
    {
        private readonly float delayAfterDamage;
        private readonly float regenPerSecond;
        private float lastDamageTime = -999f;

        public HealthRegenService(float delayAfterDamage = 5.0f, float regenPerSecond = 12.0f)
        {
            this.delayAfterDamage = delayAfterDamage;
            this.regenPerSecond = regenPerSecond;
        }

        public void NotifyDamaged(float currentTime)
        {
            lastDamageTime = currentTime;
        }

        public void Tick(Health health, float currentTime, float deltaTime)
        {
            if (health == null || health.IsDead) return;
            if (currentTime - lastDamageTime >= delayAfterDamage && health.CurrentHealth < health.MaxHealth)
            {
                health.Heal(regenPerSecond * deltaTime);
            }
        }
    }
}
