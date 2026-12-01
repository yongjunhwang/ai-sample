using UnityEngine;

namespace Tartarus.Combat
{
    /// <summary>
    /// Universal first-person character hands controller (Mixamo Humanoid Vanguard).
    /// Works with any weapon mounted under WeaponHandSocket on the RightHand bone:
    /// - Drives RifleAimingIdle / FiringRifle / Reloading Animator states synced to FPSWeaponView.
    /// - Scales Reloading playback speed automatically to match FPSWeaponView.ReloadDuration.
    /// - Hides Head/Neck bones in first-person view so the helmet never blocks the camera.
    /// - Syncs the active weapon's magazine to follow the left hand during the reload mag-swap window.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FPSVanguardHands : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FPSWeaponView weaponView;
        [SerializeField] private Transform weaponHandSocket;

        [Header("Animation Sync")]
        [SerializeField] private float reloadClipBaseLength = 3.30f;
        [SerializeField] private bool hideHeadAndNeck = true;
        [SerializeField] private bool playAnimatorFireClip = false;
        [SerializeField] private Vector3 reloadBodyOffset = new Vector3(-0.06f, -0.05f, -0.14f);
        [SerializeField] private float bodyOffsetLerpSpeed = 6f;

        [Header("Magazine Reload Follow Window (Normalized 0..1)")]
        [SerializeField] private bool syncMagazineToLeftHand = true;
        [SerializeField] private float magDetachNormalizedTime = 0.16f;
        [SerializeField] private float magReattachNormalizedTime = 0.68f;

        private static readonly int IsReloadingHash = Animator.StringToHash("IsReloading");
        private static readonly int ReloadSpeedHash = Animator.StringToHash("ReloadSpeed");
        private static readonly int FireHash = Animator.StringToHash("Fire");

        private Animator animator;
        private Transform headBone;
        private Transform neckBone;
        private Transform leftHandBone;
        private Transform rightHandBone;

        private Vector3 cachedMagLocalPos;
        private Quaternion cachedMagLocalRot;
        private bool magTransformCached;
        private bool wasReloading;
        private float reloadElapsed;
        private Vector3 baseLocalPos;

        public Transform WeaponHandSocket => weaponHandSocket;

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            animator = GetComponent<Animator>();
            if (weaponView == null) weaponView = GetComponentInParent<FPSWeaponView>();

            if (animator != null)
            {
                headBone = animator.GetBoneTransform(HumanBodyBones.Head);
                neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);
                leftHandBone = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                rightHandBone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (weaponHandSocket == null && rightHandBone != null)
            {
                weaponHandSocket = rightHandBone.Find("WeaponHandSocket");
            }

            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                if (hideHeadAndNeck && smr.name.ToLower().Contains("visor"))
                {
                    smr.enabled = false;
                }
            }
        }

        private void OnEnable()
        {
            if (weaponView != null)
            {
                weaponView.OnFire += HandleWeaponFired;
            }
        }

        private void OnDisable()
        {
            if (weaponView != null)
            {
                weaponView.OnFire -= HandleWeaponFired;
            }
        }

        private void HandleWeaponFired(Vector3 origin, Vector3 dir)
        {
            if (playAnimatorFireClip && animator != null)
            {
                animator.SetTrigger(FireHash);
            }
        }

        private void Update()
        {
            if (animator == null || weaponView == null) return;

            bool reloading = weaponView.IsReloading;
            if (reloading && !wasReloading)
            {
                reloadElapsed = 0f;
                CacheMagazineHomeTransform();
            }
            else if (!reloading && wasReloading)
            {
                RestoreMagazineHomeTransform();
            }

            if (reloading)
            {
                reloadElapsed += Time.deltaTime;
                float speed = reloadClipBaseLength / Mathf.Max(0.5f, weaponView.ReloadDuration);
                animator.SetFloat(ReloadSpeedHash, speed);
            }

            animator.SetBool(IsReloadingHash, reloading);
            wasReloading = reloading;

            // Pull torso slightly back/left during reload so forward-leaning chest never clips the camera
            Vector3 targetBodyPos = reloading ? (baseLocalPos + reloadBodyOffset) : baseLocalPos;
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetBodyPos, Time.deltaTime * bodyOffsetLerpSpeed);
        }

        private void LateUpdate()
        {
            // Keep Head & Neck hidden in first-person view after Animator evaluates the pose
            if (hideHeadAndNeck)
            {
                if (neckBone != null) neckBone.localScale = Vector3.zero;
                if (headBone != null) headBone.localScale = Vector3.zero;
            }

            // Follow left hand with magazine during the detach..reattach window of the Mixamo Reloading clip
            if (syncMagazineToLeftHand && weaponView != null && weaponView.IsReloading && leftHandBone != null)
            {
                Transform mag = weaponView.MagazineTransform;
                if (mag != null && magTransformCached)
                {
                    float normT = Mathf.Clamp01(reloadElapsed / Mathf.Max(0.5f, weaponView.ReloadDuration));
                    if (normT >= magDetachNormalizedTime && normT <= magReattachNormalizedTime)
                    {
                        mag.position = leftHandBone.position + leftHandBone.forward * 0.04f;
                        mag.rotation = leftHandBone.rotation;
                    }
                    else
                    {
                        RestoreMagazineHomeTransform();
                    }
                }
            }
        }

        /// <summary>
        /// Mounts any weapon root under the universal WeaponHandSocket with a weapon-specific grip offset.
        /// </summary>
        public void MountWeapon(Transform weaponModelRoot, Vector3 localOffset, Vector3 localEulerAngles)
        {
            if (weaponModelRoot == null || weaponHandSocket == null) return;
            weaponModelRoot.SetParent(weaponHandSocket, false);
            weaponModelRoot.localPosition = localOffset;
            weaponModelRoot.localRotation = Quaternion.Euler(localEulerAngles);
            magTransformCached = false;
        }

        private void CacheMagazineHomeTransform()
        {
            if (weaponView == null || weaponView.MagazineTransform == null) return;
            cachedMagLocalPos = weaponView.MagazineTransform.localPosition;
            cachedMagLocalRot = weaponView.MagazineTransform.localRotation;
            magTransformCached = true;
        }

        private void RestoreMagazineHomeTransform()
        {
            if (!magTransformCached || weaponView == null || weaponView.MagazineTransform == null) return;
            weaponView.MagazineTransform.localPosition = cachedMagLocalPos;
            weaponView.MagazineTransform.localRotation = cachedMagLocalRot;
        }
    }
}
