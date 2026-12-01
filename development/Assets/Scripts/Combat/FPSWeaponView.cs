using System.Collections;
using UnityEngine;

namespace Tartarus.Combat
{
    public class FPSWeaponView : MonoBehaviour
    {
        [Header("Transform Anchors")]
        [SerializeField] private Transform weaponRoot;
        [SerializeField] private Transform leftHandAnchor;
        [SerializeField] private Transform rightHandAnchor;
        [SerializeField] private Transform magazineTransform;
        [SerializeField] private Transform sightTarget;
        [SerializeField] private Transform muzzlePoint;

        [Header("Hipfire vs ADS Positions")]
        [SerializeField] private Vector3 hipPosition = new Vector3(0.16f, -0.17f, 0.47f);
        [SerializeField] private Vector3 hipRotation = new Vector3(0f, 0f, 0f);
        [SerializeField] private Vector3 adsPosition = new Vector3(0.1117f, -0.206f, 0.56f);
        [SerializeField] private Vector3 adsRotation = new Vector3(5.75f, 11.88f, 1.08f);
        [SerializeField] private Vector3 sprintOffset = new Vector3(-0.015f, -0.025f, -0.01f);
        [SerializeField] private Vector3 sprintRotation = new Vector3(4f, -8f, 5f);
        [SerializeField] private float adsSpeed = 14f;
        [SerializeField] private float hipFov = 60f;
        [SerializeField] private float adsFov = 45f;
        [SerializeField] private float sprintFov = 67f;

        [Header("Procedural Recoil")]
        [SerializeField] private Vector3 recoilKickback = new Vector3(0f, 0.008f, -0.018f);
        [SerializeField] private Vector3 recoilRotation = new Vector3(-1.2f, 0.25f, -0.35f);
        [SerializeField] private float recoilSnappiness = 22f;
        [SerializeField] private float recoilReturnSpeed = 14f;
        [SerializeField] private float cameraPitchRecoil = 0.9f;

        [Header("Sway & Bobbing")]
        [SerializeField] private float swayAmount = 1.5f;
        [SerializeField] private float maxSwayAmount = 4.0f;
        [SerializeField] private float swaySmooth = 8.0f;
        [SerializeField] private float bobFrequency = 8.0f;
        [SerializeField] private float bobAmount = 0.015f;

        [Header("Ammo & Reloading")]
        [SerializeField] private string weaponDisplayName = "ARC-42 VALKYRIE";
        [SerializeField] private int maxAmmo = 30;
        [SerializeField] private int currentAmmo = 30;
        [SerializeField] private int reserveAmmo = 300;
        [SerializeField] private float reloadDuration = 4.2f;
        [SerializeField] private float fireRate = 0.11f; // ~550 RPM
        [SerializeField] private bool isFullAuto = true;
        [SerializeField] private int pelletsPerShot = 1;
        [SerializeField] private float spreadDegrees = 0f;
        [SerializeField] private float weaponDamage = 35f;
        [SerializeField] private bool useExternalAnimatorReload = true;

        [Header("Reload Pose")]
        [SerializeField] private Vector3 reloadTiltOffset = new Vector3(-0.04f, -0.02f, -0.04f);
        [SerializeField] private Vector3 reloadTiltRotation = new Vector3(4f, -14f, 14f);
        [SerializeField] private Vector3 leftHandMagGripOffset = new Vector3(0.002f, -0.048f, -0.175f);
        [SerializeField] private Vector3 leftHandMagGripRotation = new Vector3(10f, 16f, 14f);

        [Header("References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Camera weaponCamera;
        [SerializeField] private FPSController fpsController;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip fireSound;
        [SerializeField] private AudioClip reloadSound;
        [SerializeField] private AudioClip boltSlapSound;
        [SerializeField] private AudioClip shellSound;
        [SerializeField] private ParticleSystem muzzleFlash;

        // Runtime states
        private Vector3 currentRecoilPos;
        private Vector3 currentRecoilRot;
        private Vector3 targetRecoilPos;
        private Vector3 targetRecoilRot;
        private Vector3 initialMagPos;
        private Quaternion initialMagRot;
        private Vector3 initialLeftHandPos;
        private Quaternion initialLeftHandRot;
        private float nextFireTime;
        private bool isAiming;
        private bool isReloading;
        private float bobTimer;
        private Vector3 reloadTargetPos;
        private Quaternion reloadTargetRot = Quaternion.identity;

        public bool IsAiming => isAiming;
        public bool ExternalAimOverride { get; set; }
        public bool IsReloading => isReloading;
        public float ReloadDuration => reloadDuration;
        public string WeaponDisplayName => weaponDisplayName;
        public float WeaponDamage => weaponDamage;
        public int CurrentAmmo => currentAmmo;
        public int ReserveAmmo => reserveAmmo;
        public Transform MuzzlePoint => muzzlePoint != null ? muzzlePoint : transform;
        public Transform MagazineTransform => magazineTransform;

        public System.Action<Vector3, Vector3> OnFire; // MuzzlePos, Direction
        public System.Action<int, int> OnAmmoChanged;

        private void Awake()
        {
            if (weaponRoot == null) weaponRoot = transform;
            if (playerCamera == null) playerCamera = GetComponentInParent<Camera>();
            if (fpsController == null) fpsController = GetComponentInParent<FPSController>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();

            // Keep Main Camera near clip clean for world geometry, and WeaponCamera ultra-close (1cm) to prevent hollow FBX slicing
            if (playerCamera != null)
            {
                playerCamera.nearClipPlane = weaponCamera != null ? 0.1f : 0.02f;
            }
            if (weaponCamera != null)
            {
                weaponCamera.nearClipPlane = 0.01f;
            }

            if (magazineTransform != null)
            {
                initialMagPos = magazineTransform.localPosition;
                initialMagRot = magazineTransform.localRotation;
            }

            if (leftHandAnchor != null)
            {
                initialLeftHandPos = leftHandAnchor.localPosition;
                initialLeftHandRot = leftHandAnchor.localRotation;
            }
        }

        private void Start()
        {
            currentAmmo = maxAmmo;
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);
        }

        private void Update()
        {
            HandleAimInput();
            HandleFireInput();
            HandleReloadInput();
            UpdateRecoil();
            UpdateWeaponPositionAndSway();
        }

        private void HandleAimInput()
        {
            if (isReloading)
            {
                isAiming = false;
            }
            else
            {
                isAiming = Input.GetMouseButton(1) || ExternalAimOverride;
            }

            if (playerCamera != null)
            {
                bool sprinting = fpsController != null && fpsController.IsRunning && !isAiming && !isReloading;
                float targetFov = isAiming ? adsFov : (sprinting ? sprintFov : hipFov);
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * adsSpeed);
                if (weaponCamera != null)
                {
                    weaponCamera.fieldOfView = playerCamera.fieldOfView;
                }
            }
        }

        private void HandleFireInput()
        {
            bool fireInput = isFullAuto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
            if (fireInput && Time.time >= nextFireTime && !isReloading)
            {
                if (currentAmmo > 0)
                {
                    Fire();
                }
                else
                {
                    StartCoroutine(ReadyOrNotReloadRoutine());
                }
            }
        }

        private void HandleReloadInput()
        {
            if (Input.GetKeyDown(KeyCode.R) && !isReloading && currentAmmo < maxAmmo && reserveAmmo > 0)
            {
                StartCoroutine(ReadyOrNotReloadRoutine());
            }
        }

        public void Fire()
        {
            nextFireTime = Time.time + fireRate;
            currentAmmo--;
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);

            // Audio & Muzzle Flash
            if (audioSource != null && fireSound != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.PlayOneShot(fireSound, 0.85f);
            }

            if (shellSound != null && audioSource != null)
            {
                StartCoroutine(PlayShellSoundDelayed(0.35f));
            }

            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }

            // Apply procedural weapon kickback (clamped so full-auto never shoves arms/shoulders into the camera)
            float mult = isAiming ? 0.5f : 1.0f;
            targetRecoilPos += new Vector3(
                Random.Range(-recoilKickback.x, recoilKickback.x),
                Random.Range(recoilKickback.y * 0.7f, recoilKickback.y),
                recoilKickback.z
            ) * mult;
            targetRecoilPos = new Vector3(
                Mathf.Clamp(targetRecoilPos.x, -0.015f, 0.015f),
                Mathf.Clamp(targetRecoilPos.y, -0.015f, 0.022f),
                Mathf.Clamp(targetRecoilPos.z, -0.032f, 0.015f)
            );

            targetRecoilRot += new Vector3(
                recoilRotation.x,
                Random.Range(-recoilRotation.y, recoilRotation.y),
                Random.Range(-recoilRotation.z, recoilRotation.z)
            ) * mult;
            targetRecoilRot = new Vector3(
                Mathf.Clamp(targetRecoilRot.x, -3.5f, 3.5f),
                Mathf.Clamp(targetRecoilRot.y, -2.5f, 2.5f),
                Mathf.Clamp(targetRecoilRot.z, -2.5f, 2.5f)
            );

            // Camera pitch kick
            if (fpsController != null)
            {
                fpsController.AddRecoilPitch(cameraPitchRecoil * mult);
            }

            // Trigger raycast shot(s) (supports shotgun multi-pellet spread!)
            Vector3 shootOrigin = playerCamera != null ? playerCamera.transform.position : transform.position;
            Transform camTr = playerCamera != null ? playerCamera.transform : transform;
            int shots = Mathf.Max(1, pelletsPerShot);
            for (int i = 0; i < shots; i++)
            {
                Vector3 shootDir = camTr.forward;
                if (spreadDegrees > 0.01f)
                {
                    float spreadScale = isAiming ? 0.55f : 1.0f;
                    float rx = Random.Range(-spreadDegrees, spreadDegrees) * spreadScale;
                    float ry = Random.Range(-spreadDegrees, spreadDegrees) * spreadScale;
                    shootDir = (Quaternion.AngleAxis(ry, camTr.up) * Quaternion.AngleAxis(rx, camTr.right) * shootDir).normalized;
                }
                OnFire?.Invoke(shootOrigin, shootDir);
            }
        }

        public void ApplyWeaponProfile(
            string displayName,
            int clipSize,
            int curAmmo,
            int resAmmo,
            float rate,
            float reloadSec,
            float adsZoomFov,
            float damagePerHit,
            bool fullAuto,
            int pellets,
            float spreadDeg,
            float pitchKick)
        {
            StopAllCoroutines();
            isReloading = false;
            weaponDisplayName = displayName;
            maxAmmo = Mathf.Max(1, clipSize);
            currentAmmo = Mathf.Clamp(curAmmo, 0, maxAmmo);
            reserveAmmo = Mathf.Max(0, resAmmo);
            fireRate = Mathf.Max(0.04f, rate);
            reloadDuration = Mathf.Max(1.0f, reloadSec);
            adsFov = adsZoomFov;
            weaponDamage = damagePerHit;
            isFullAuto = fullAuto;
            pelletsPerShot = Mathf.Max(1, pellets);
            spreadDegrees = Mathf.Max(0f, spreadDeg);
            cameraPitchRecoil = pitchKick;
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);
        }

        private IEnumerator PlayShellSoundDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (audioSource != null && shellSound != null)
            {
                audioSource.pitch = Random.Range(0.9f, 1.1f);
                audioSource.PlayOneShot(shellSound, 0.5f);
            }
        }

        private void UpdateRecoil()
        {
            targetRecoilPos = Vector3.Lerp(targetRecoilPos, Vector3.zero, recoilReturnSpeed * Time.deltaTime);
            targetRecoilRot = Vector3.Lerp(targetRecoilRot, Vector3.zero, recoilReturnSpeed * Time.deltaTime);

            currentRecoilPos = Vector3.Slerp(currentRecoilPos, targetRecoilPos, recoilSnappiness * Time.deltaTime);
            currentRecoilRot = Vector3.Slerp(currentRecoilRot, targetRecoilRot, recoilSnappiness * Time.deltaTime);
        }

        private void UpdateWeaponPositionAndSway()
        {
            bool isSprinting = fpsController != null && fpsController.IsRunning && !isAiming && !isReloading;
            bool isCrouching = fpsController != null && fpsController.IsCrouching;

            // Base Position: Reload Pose vs ADS vs Sprint vs Hip
            Vector3 targetBasePos = isReloading
                ? reloadTargetPos
                : (isAiming ? adsPosition : (isSprinting ? hipPosition + sprintOffset : hipPosition));
            Quaternion targetBaseRot = isReloading
                ? reloadTargetRot
                : Quaternion.Euler(isAiming ? adsRotation : (isSprinting ? hipRotation + sprintRotation : hipRotation));

            // Sway from mouse look
            float swayScale = isReloading ? 0.35f : (isAiming ? 0.4f : 1f);
            float mouseX = -Input.GetAxis("Mouse X") * swayAmount * swayScale;
            float mouseY = -Input.GetAxis("Mouse Y") * swayAmount * swayScale;
            mouseX = Mathf.Clamp(mouseX, -maxSwayAmount, maxSwayAmount);
            mouseY = Mathf.Clamp(mouseY, -maxSwayAmount, maxSwayAmount);
            Vector3 swayRot = new Vector3(mouseY, mouseX, mouseX * 0.5f);

            // Bobbing from movement
            Vector3 bobPos = Vector3.zero;
            if (fpsController != null && fpsController.MoveInput.magnitude > 0.1f && fpsController.IsGrounded)
            {
                float speedMult = isSprinting ? 1.55f : (isCrouching ? 0.65f : 1.0f);
                bobTimer += Time.deltaTime * bobFrequency * speedMult;
                float bobMult = isAiming ? 0.2f : (isReloading ? 0.35f : (isCrouching ? 0.55f : (isSprinting ? 1.35f : 1f)));
                float bobX = Mathf.Sin(bobTimer * 0.5f) * bobAmount * bobMult;
                float bobY = Mathf.Cos(bobTimer) * bobAmount * bobMult;
                bobPos = new Vector3(bobX, bobY, 0f);
            }
            else
            {
                bobTimer = 0f;
            }

            Vector3 finalPos = targetBasePos + currentRecoilPos + bobPos;
            Quaternion finalRot = targetBaseRot * Quaternion.Euler(currentRecoilRot + swayRot);

            float posLerpSpeed = isReloading ? 18f : adsSpeed;
            float rotLerpSpeed = isReloading ? 16f : (isAiming ? adsSpeed : swaySmooth);
            weaponRoot.localPosition = Vector3.Lerp(weaponRoot.localPosition, finalPos, Time.deltaTime * posLerpSpeed);
            weaponRoot.localRotation = Quaternion.Slerp(weaponRoot.localRotation, finalRot, Time.deltaTime * rotLerpSpeed);
        }

        public void TriggerReload()
        {
            if (!isReloading && currentAmmo < maxAmmo && reserveAmmo > 0)
            {
                StartCoroutine(ReadyOrNotReloadRoutine());
            }
        }

        /// <summary>
        /// High-visibility tactical reload sequence:
        /// 1. Lift & Showcase Tilt: Rifle lifts up into center-screen view and rolls to expose the magwell.
        /// 2. Mag Pull & Eject: Left hand grips the magazine, slides it straight down out of the magwell, then drops it out of frame.
        /// 3. Fresh Mag Retrieve: Left hand rises from below holding a fresh magazine and aligns it clearly below the magwell.
        /// 4. Firm Mag Insertion & Slam: Fresh magazine slides up into the magwell with an overshoot lock-in bump.
        /// 5. Bolt Catch Slap: Left hand winds back and slaps the left side of the receiver.
        /// 6. Lower & Regrip: Rifle lowers smoothly back to hip stance as the left hand returns to the front handguard.
        /// </summary>
        private IEnumerator ReadyOrNotReloadRoutine()
        {
            if (isReloading || reserveAmmo <= 0 || currentAmmo == maxAmmo) yield break;

            isReloading = true;
            isAiming = false;

            if (audioSource != null && reloadSound != null)
            {
                audioSource.pitch = 0.92f;
                audioSource.PlayOneShot(reloadSound, 1.0f);
            }

            float totalDuration = Mathf.Max(1.2f, reloadDuration);

            // When an Animator-driven humanoid character (e.g. Mixamo Vanguard) handles the reload animation,
            // keep weaponRoot steady in hip stance and let the Animator drive the real hands & rifle motion.
            if (useExternalAnimatorReload)
            {
                reloadTargetPos = hipPosition;
                reloadTargetRot = Quaternion.Euler(hipRotation);

                float slapTime = totalDuration * 0.78f;
                bool slapPlayed = false;
                float elapsedExt = 0f;
                while (elapsedExt < totalDuration)
                {
                    elapsedExt += Time.deltaTime;
                    if (!slapPlayed && elapsedExt >= slapTime)
                    {
                        slapPlayed = true;
                        if (audioSource != null && boltSlapSound != null)
                        {
                            audioSource.pitch = Random.Range(1.05f, 1.15f);
                            audioSource.PlayOneShot(boltSlapSound, 0.9f);
                        }
                        targetRecoilPos += new Vector3(0.01f, -0.008f, -0.015f);
                        targetRecoilRot += new Vector3(1.5f, 4f, -4f);
                    }
                    yield return null;
                }

                int neededExt = maxAmmo - currentAmmo;
                int loadedExt = Mathf.Min(neededExt, reserveAmmo);
                currentAmmo += loadedExt;
                reserveAmmo -= loadedExt;
                OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);

                isReloading = false;
                yield break;
            }
            float phase1Dur = totalDuration * 0.18f; // Lift rifle & reach for mag
            float phase2Dur = totalDuration * 0.22f; // Pull mag out & drop
            float phase3Dur = totalDuration * 0.22f; // Bring fresh mag up & align
            float phase4Dur = totalDuration * 0.14f; // Slam mag in & lock pause
            float phase5Dur = totalDuration * 0.12f; // Bolt catch windup & slap
            float phase6Dur = totalDuration * 0.12f; // Lower rifle & regrip

            Vector3 reloadStartPos = weaponRoot.localPosition;
            Quaternion reloadStartRot = weaponRoot.localRotation;
            reloadTargetPos = reloadStartPos;
            reloadTargetRot = reloadStartRot;

            // Subtle low tactical tilt (without lifting the muzzle up)
            Vector3 liftedPos = hipPosition + reloadTiltOffset;
            Quaternion liftedRot = Quaternion.Euler(hipRotation + reloadTiltRotation);
            Vector3 insertTiltPos = liftedPos + new Vector3(-0.01f, 0.008f, 0.005f);
            Quaternion insertTiltRot = Quaternion.Euler(hipRotation + reloadTiltRotation + new Vector3(2f, -3f, 4f));

            // Left hand keyframe offsets (relative to LeftHandRig initial local transform)
            Vector3 magGripPos = initialLeftHandPos + leftHandMagGripOffset;
            Quaternion magGripRot = initialLeftHandRot * Quaternion.Euler(leftHandMagGripRotation);

            // Magazine motion vectors in FPS_Arms_Valkyrie local space
            Vector3 magPullOutDelta = new Vector3(0.0f, -0.14f, -0.03f);
            Vector3 magDiscardDelta = new Vector3(-0.10f, -0.44f, -0.12f);
            Quaternion magPullOutRot = initialMagRot * Quaternion.Euler(8f, -5f, 6f);
            Quaternion magDiscardRot = initialMagRot * Quaternion.Euler(35f, -25f, 38f);

            Vector3 pouchStartDelta = new Vector3(-0.08f, -0.42f, -0.10f);
            Quaternion pouchStartRot = initialMagRot * Quaternion.Euler(22f, 12f, -15f);
            Vector3 magAlignDelta = new Vector3(0.0f, -0.13f, -0.025f);
            Quaternion magAlignRot = initialMagRot * Quaternion.Euler(4f, 2f, 0f);
            Vector3 magSlamDeepDelta = new Vector3(0.0f, 0.014f, 0.004f);

            // Bolt catch slap targets (aligned to LeftHandRig front-handguard pivot)
            Vector3 boltWindupPos = initialLeftHandPos + new Vector3(-0.115f, 0.095f, -0.185f);
            Vector3 boltHitPos = initialLeftHandPos + new Vector3(-0.033f, 0.063f, -0.175f);
            Quaternion boltWindupRot = initialLeftHandRot * Quaternion.Euler(-8f, 30f, 38f);
            Quaternion boltHitRot = initialLeftHandRot * Quaternion.Euler(-16f, 16f, 24f);

            // -------------------------------------------------------------
            // Phase 1: Lift Rifle into Clear View & Left Hand Grips Mag
            // -------------------------------------------------------------
            float tPhase = 0f;
            while (tPhase < phase1Dur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / phase1Dur);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                reloadTargetPos = Vector3.Lerp(reloadStartPos, liftedPos, ease);
                reloadTargetRot = Quaternion.Slerp(reloadStartRot, liftedRot, ease);

                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = Vector3.Lerp(initialLeftHandPos, magGripPos, ease);
                    leftHandAnchor.localRotation = Quaternion.Slerp(initialLeftHandRot, magGripRot, ease);
                }
                yield return null;
            }

            // -------------------------------------------------------------
            // Phase 2: Pull Empty Mag Straight Out of Magwell, Then Discard
            // -------------------------------------------------------------
            tPhase = 0f;
            bool magReleaseKickApplied = false;
            while (tPhase < phase2Dur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / phase2Dur);

                Vector3 currentMagDelta;
                Quaternion currentMagRot;

                if (t < 0.45f)
                {
                    // Steady visible slide straight out of the magwell
                    float subT = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                    currentMagDelta = Vector3.Lerp(Vector3.zero, magPullOutDelta, subT);
                    currentMagRot = Quaternion.Slerp(initialMagRot, magPullOutRot, subT);

                    if (!magReleaseKickApplied && subT > 0.25f)
                    {
                        magReleaseKickApplied = true;
                        targetRecoilPos += new Vector3(0.004f, 0.012f, -0.006f);
                        targetRecoilRot += new Vector3(-1.2f, 0.5f, 1.5f);
                    }
                }
                else
                {
                    // Lower & discard empty magazine out of frame
                    float subT = (t - 0.45f) / 0.55f;
                    float accel = subT * subT;
                    currentMagDelta = Vector3.Lerp(magPullOutDelta, magDiscardDelta, accel);
                    currentMagRot = Quaternion.Slerp(magPullOutRot, magDiscardRot, accel);
                }

                reloadTargetPos = liftedPos;
                reloadTargetRot = liftedRot;

                if (magazineTransform != null)
                {
                    magazineTransform.localPosition = initialMagPos + currentMagDelta;
                    magazineTransform.localRotation = currentMagRot;
                }
                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = magGripPos + currentMagDelta;
                    leftHandAnchor.localRotation = Quaternion.Slerp(magGripRot, magGripRot * Quaternion.Euler(20f, -15f, 18f), t);
                }
                yield return null;
            }

            // -------------------------------------------------------------
            // Phase 3: Retrieve Fresh Mag & Align Clearly Below Magwell
            // -------------------------------------------------------------
            tPhase = 0f;
            while (tPhase < phase3Dur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / phase3Dur);
                // Ease-out curve so the fresh magazine slows visibly right at the magwell entrance
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                Vector3 currentMagDelta = Vector3.Lerp(pouchStartDelta, magAlignDelta, easeOut);
                Quaternion currentMagRot = Quaternion.Slerp(pouchStartRot, magAlignRot, easeOut);

                reloadTargetPos = Vector3.Lerp(liftedPos, insertTiltPos, easeOut);
                reloadTargetRot = Quaternion.Slerp(liftedRot, insertTiltRot, easeOut);

                if (magazineTransform != null)
                {
                    magazineTransform.localPosition = initialMagPos + currentMagDelta;
                    magazineTransform.localRotation = currentMagRot;
                }
                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = magGripPos + currentMagDelta;
                    leftHandAnchor.localRotation = Quaternion.Slerp(
                        magGripRot * Quaternion.Euler(15f, 10f, -10f),
                        magGripRot,
                        easeOut
                    );
                }
                yield return null;
            }

            // -------------------------------------------------------------
            // Phase 4: Firm Magazine Insertion, Lock-In Slam & Hold
            // -------------------------------------------------------------
            float slamDur = phase4Dur * 0.55f;
            float lockHoldDur = phase4Dur * 0.45f;

            tPhase = 0f;
            while (tPhase < slamDur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / slamDur);
                float pushCurve = t * t;

                Vector3 currentMagDelta = Vector3.Lerp(magAlignDelta, magSlamDeepDelta, pushCurve);
                Quaternion currentMagRot = Quaternion.Slerp(magAlignRot, initialMagRot, t);

                reloadTargetPos = insertTiltPos;
                reloadTargetRot = insertTiltRot;

                if (magazineTransform != null)
                {
                    magazineTransform.localPosition = initialMagPos + currentMagDelta;
                    magazineTransform.localRotation = currentMagRot;
                }
                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = magGripPos + currentMagDelta;
                    leftHandAnchor.localRotation = magGripRot;
                }
                yield return null;
            }

            // Mag Slam Impact Feedback
            targetRecoilPos += new Vector3(-0.01f, 0.032f, -0.022f);
            targetRecoilRot += new Vector3(-3.2f, 1.5f, 3.5f);
            if (fpsController != null) fpsController.AddRecoilPitch(-0.9f);

            // Settle magazine cleanly into locked position
            if (magazineTransform != null)
            {
                magazineTransform.localPosition = initialMagPos;
                magazineTransform.localRotation = initialMagRot;
            }
            if (leftHandAnchor != null)
            {
                leftHandAnchor.localPosition = magGripPos;
                leftHandAnchor.localRotation = magGripRot;
            }

            // Brief tactile lock-in hold
            tPhase = 0f;
            while (tPhase < lockHoldDur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / lockHoldDur);
                reloadTargetPos = Vector3.Lerp(insertTiltPos, liftedPos, t);
                reloadTargetRot = Quaternion.Slerp(insertTiltRot, liftedRot, t);
                yield return null;
            }

            // -------------------------------------------------------------
            // Phase 5: Bolt Catch Slap
            // -------------------------------------------------------------
            float windupDur = phase5Dur * 0.48f;
            float strikeDur = phase5Dur * 0.24f;
            float slapHoldDur = phase5Dur * 0.28f;

            tPhase = 0f;
            while (tPhase < windupDur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / windupDur);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                reloadTargetPos = liftedPos;
                reloadTargetRot = liftedRot;

                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = Vector3.Lerp(magGripPos, boltWindupPos, ease);
                    leftHandAnchor.localRotation = Quaternion.Slerp(magGripRot, boltWindupRot, ease);
                }
                yield return null;
            }

            tPhase = 0f;
            while (tPhase < strikeDur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / strikeDur);

                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = Vector3.Lerp(boltWindupPos, boltHitPos, t * t);
                    leftHandAnchor.localRotation = Quaternion.Slerp(boltWindupRot, boltHitRot, t);
                }
                yield return null;
            }

            // Bolt Slap Impact
            if (audioSource != null && boltSlapSound != null)
            {
                audioSource.pitch = Random.Range(1.1f, 1.2f);
                audioSource.PlayOneShot(boltSlapSound, 0.95f);
            }
            targetRecoilPos += new Vector3(0.018f, -0.014f, -0.025f);
            targetRecoilRot += new Vector3(2.5f, 10f, -9f);
            if (fpsController != null) fpsController.AddRecoilPitch(0.6f);

            tPhase = 0f;
            while (tPhase < slapHoldDur)
            {
                tPhase += Time.deltaTime;
                yield return null;
            }

            // -------------------------------------------------------------
            // Phase 6: Lower Rifle & Regrip Front Handguard
            // -------------------------------------------------------------
            tPhase = 0f;
            Quaternion hipRotQuat = Quaternion.Euler(hipRotation);
            while (tPhase < phase6Dur)
            {
                tPhase += Time.deltaTime;
                float t = Mathf.Clamp01(tPhase / phase6Dur);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                reloadTargetPos = Vector3.Lerp(liftedPos, hipPosition, ease);
                reloadTargetRot = Quaternion.Slerp(liftedRot, hipRotQuat, ease);

                if (leftHandAnchor != null)
                {
                    leftHandAnchor.localPosition = Vector3.Lerp(boltHitPos, initialLeftHandPos, ease);
                    leftHandAnchor.localRotation = Quaternion.Slerp(boltHitRot, initialLeftHandRot, ease);
                }
                yield return null;
            }

            // Final exact restore
            if (magazineTransform != null)
            {
                magazineTransform.localPosition = initialMagPos;
                magazineTransform.localRotation = initialMagRot;
            }
            if (leftHandAnchor != null)
            {
                leftHandAnchor.localPosition = initialLeftHandPos;
                leftHandAnchor.localRotation = initialLeftHandRot;
            }

            // Ammo refill
            int needed = maxAmmo - currentAmmo;
            int loaded = Mathf.Min(needed, reserveAmmo);
            currentAmmo += loaded;
            reserveAmmo -= loaded;
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);

            isReloading = false;
        }

        public void SetSightTarget(Transform sight)
        {
            sightTarget = sight;
        }

        public void SetMagazine(Transform mag)
        {
            magazineTransform = mag;
            if (magazineTransform != null)
            {
                initialMagPos = magazineTransform.localPosition;
                initialMagRot = magazineTransform.localRotation;
            }
        }

        public void SetLeftHand(Transform hand)
        {
            leftHandAnchor = hand;
            if (leftHandAnchor != null)
            {
                initialLeftHandPos = leftHandAnchor.localPosition;
                initialLeftHandRot = leftHandAnchor.localRotation;
            }
        }
    }
}
