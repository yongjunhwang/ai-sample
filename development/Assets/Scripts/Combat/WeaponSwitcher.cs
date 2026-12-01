using System;
using UnityEngine;

namespace Tartarus.Combat
{
    [Serializable]
    public class WeaponSlotEntry
    {
        public string displayName = "ARC-42 VALKYRIE";
        public GameObject weaponVisualRoot;
        public int maxAmmo = 30;
        public int reserveAmmo = 240;
        public float fireRate = 0.11f;
        public float reloadDuration = 4.2f;
        public float adsFov = 45f;
        public float damage = 35f;
        public bool isFullAuto = true;
        public int pelletsPerShot = 1;
        public float spreadDegrees = 0f;
        public float cameraPitchRecoil = 0.9f;

        [HideInInspector] public int savedCurrentAmmo = -1;
        [HideInInspector] public int savedReserveAmmo = -1;
    }

    /// <summary>
    /// Allows switching between multiple real weapon FBX models mounted inside Vanguard's WeaponHandSocket
    /// via number keys (1-4) or Mouse Scroll Wheel, preserving per-weapon ammo counts and stats.
    /// </summary>
    public class WeaponSwitcher : MonoBehaviour
    {
        [SerializeField] private FPSWeaponView weaponView;
        [SerializeField] private WeaponSlotEntry[] slots = new WeaponSlotEntry[0];

        private int activeIndex = 0;

        public int ActiveIndex => activeIndex;

        private void Awake()
        {
            if (weaponView == null) weaponView = GetComponent<FPSWeaponView>();
        }

        private void Start()
        {
            if (slots == null || slots.Length == 0) return;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].savedCurrentAmmo = slots[i].maxAmmo;
                slots[i].savedReserveAmmo = slots[i].reserveAmmo;
            }
            EquipSlot(0);
        }

        private void Update()
        {
            if (slots == null || slots.Length <= 1) return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) EquipSlot(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) && slots.Length > 1) EquipSlot(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3) && slots.Length > 2) EquipSlot(2);
            else if (Input.GetKeyDown(KeyCode.Alpha4) && slots.Length > 3) EquipSlot(3);

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0.05f) EquipSlot((activeIndex + 1) % slots.Length);
            else if (scroll < -0.05f) EquipSlot((activeIndex - 1 + slots.Length) % slots.Length);
        }

        public void EquipSlot(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length) return;

            // Save current weapon's remaining ammo before swapping
            if (weaponView != null && activeIndex >= 0 && activeIndex < slots.Length && slots[activeIndex].savedCurrentAmmo >= 0)
            {
                slots[activeIndex].savedCurrentAmmo = weaponView.CurrentAmmo;
                slots[activeIndex].savedReserveAmmo = weaponView.ReserveAmmo;
            }

            activeIndex = index;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].weaponVisualRoot != null)
                {
                    slots[i].weaponVisualRoot.SetActive(i == activeIndex);
                }
            }

            WeaponSlotEntry s = slots[activeIndex];
            if (weaponView != null)
            {
                int cur = s.savedCurrentAmmo >= 0 ? s.savedCurrentAmmo : s.maxAmmo;
                int res = s.savedReserveAmmo >= 0 ? s.savedReserveAmmo : s.reserveAmmo;
                weaponView.ApplyWeaponProfile(
                    s.displayName,
                    s.maxAmmo,
                    cur,
                    res,
                    s.fireRate,
                    s.reloadDuration,
                    s.adsFov,
                    s.damage,
                    s.isFullAuto,
                    s.pelletsPerShot,
                    s.spreadDegrees,
                    s.cameraPitchRecoil
                );
            }
        }
    }
}
