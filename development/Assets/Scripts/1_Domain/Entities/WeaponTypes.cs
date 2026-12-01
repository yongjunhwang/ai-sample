using System;

namespace Tartarus.Domain.Entities
{
    public enum WeaponType
    {
        Pistol,
        AssaultRifle,
        MachineGun,
        SniperRifle,
        PlasmaCaster,
        CombatKnife
    }

    public enum FireMode
    {
        SemiAuto,
        FullAuto
    }

    public sealed class WeaponStats
    {
        public string WeaponName { get; }
        public WeaponType Type { get; }
        public FireMode Mode { get; }
        public float BaseDamage { get; }
        public float MaxRange { get; }
        public float FireInterval { get; }
        public int MagazineCapacity { get; }
        public float ReloadDuration { get; }
        public float AdsFov { get; }

        public WeaponStats(
            string weaponName,
            WeaponType type,
            FireMode mode,
            float baseDamage,
            float maxRange,
            float fireInterval,
            int magazineCapacity,
            float reloadDuration,
            float adsFov)
        {
            WeaponName = weaponName;
            Type = type;
            Mode = mode;
            BaseDamage = baseDamage;
            MaxRange = maxRange;
            FireInterval = fireInterval;
            MagazineCapacity = magazineCapacity;
            ReloadDuration = reloadDuration;
            AdsFov = adsFov;
        }

        public static WeaponStats CreateArc42Valkyrie()
        {
            return new WeaponStats(
                "ARC-42 VALKYRIE",
                WeaponType.AssaultRifle,
                FireMode.FullAuto,
                25f,
                120f,
                0.11f,
                30,
                4.2f,
                45f
            );
        }
    }

    public sealed class AmmoState
    {
        public int MaxMagazine { get; }
        public int Current { get; private set; }
        public int Reserve { get; private set; }

        public bool CanFire => Current > 0;
        public bool CanReload => Current < MaxMagazine && Reserve > 0;

        public AmmoState(int maxMagazine, int initialReserve)
        {
            MaxMagazine = Math.Max(1, maxMagazine);
            Current = MaxMagazine;
            Reserve = Math.Max(0, initialReserve);
        }

        public bool TryConsumeRound()
        {
            if (Current <= 0) return false;
            Current--;
            return true;
        }

        public int CompleteReload()
        {
            int needed = MaxMagazine - Current;
            int loaded = Math.Min(needed, Reserve);
            Current += loaded;
            Reserve -= loaded;
            return loaded;
        }

        public void AddReserve(int amount)
        {
            if (amount > 0) Reserve += amount;
        }
    }
}
