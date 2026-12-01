using System;

namespace Tartarus.Domain.Entities
{
    public enum HitboxType
    {
        Head,
        Heart,
        Body,
        Limbs
    }

    public readonly struct DamageInfo
    {
        public float RawAmount { get; }
        public HitboxType Hitbox { get; }
        public bool IsArmorPiercing { get; }

        public DamageInfo(float rawAmount, HitboxType hitbox = HitboxType.Body, bool isArmorPiercing = false)
        {
            RawAmount = rawAmount;
            Hitbox = hitbox;
            IsArmorPiercing = isArmorPiercing;
        }

        public float ComputeEffectiveDamage()
        {
            float mult = 1.0f;
            switch (Hitbox)
            {
                case HitboxType.Head:
                    mult = 2.0f;
                    break;
                case HitboxType.Heart:
                    mult = 1.6f;
                    break;
                case HitboxType.Limbs:
                    mult = 0.75f;
                    break;
            }
            return Math.Max(0f, RawAmount * mult);
        }
    }

    public class Health
    {
        public float MaxHealth { get; }
        public float CurrentHealth { get; protected set; }
        public bool IsDead => CurrentHealth <= 0f;
        public float Ratio => MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;

        private readonly bool enableOneShotProtection;
        private float invulnerableUntil;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        public Health(float maxHealth, bool enableOneShotProtection = false)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            CurrentHealth = MaxHealth;
            this.enableOneShotProtection = enableOneShotProtection;
        }

        public virtual float ApplyDamage(DamageInfo info, float currentTime)
        {
            if (IsDead || currentTime < invulnerableUntil) return 0f;

            float dmg = info.ComputeEffectiveDamage();
            if (dmg <= 0f) return 0f;

            // Player One-Shot Protection (OSP): lethal hit from >35% HP leaves 1 HP + brief invulnerability
            if (enableOneShotProtection && CurrentHealth >= MaxHealth * 0.35f && dmg >= CurrentHealth)
            {
                dmg = CurrentHealth - 1f;
                invulnerableUntil = currentTime + 0.5f;
            }

            CurrentHealth = Math.Max(0f, CurrentHealth - dmg);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (IsDead)
            {
                OnDied?.Invoke();
            }
            return dmg;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public void ResetFull()
        {
            CurrentHealth = MaxHealth;
            invulnerableUntil = 0f;
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }
    }

    public sealed class BossEntity : Health
    {
        public string BossName { get; }
        public int Phase { get; private set; } = 1;
        public float Phase2ThresholdRatio { get; }

        public event Action<int> OnPhaseChanged;

        public BossEntity(string bossName, float maxHealth, float phase2ThresholdRatio = 0.5f)
            : base(maxHealth, enableOneShotProtection: false)
        {
            BossName = bossName;
            Phase2ThresholdRatio = phase2ThresholdRatio;
        }

        public override float ApplyDamage(DamageInfo info, float currentTime)
        {
            // Bosses are immune to single-hit instant kill (capped to 25% max HP per hit)
            float cappedRaw = Math.Min(info.RawAmount, MaxHealth * 0.25f);
            float dealt = base.ApplyDamage(new DamageInfo(cappedRaw, info.Hitbox, info.IsArmorPiercing), currentTime);

            if (!IsDead && Phase == 1 && Ratio <= Phase2ThresholdRatio)
            {
                Phase = 2;
                OnPhaseChanged?.Invoke(Phase);
            }
            return dealt;
        }
    }
}
