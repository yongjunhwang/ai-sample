using System.Collections;
using UnityEngine;

namespace Tartarus.Infrastructure.UnityViews
{
    /// <summary>
    /// Controls aerial flight, swooping dives, and volumetric particle fire breath from MouthSocket
    /// for CH_Boss_ArchDreadRaze, driven by the real Blender keyframed Animator clips (Dragon_Fly / Dragon_Breath).
    /// </summary>
    public class DragonFlightBreathController : MonoBehaviour
    {
        [Header("Arena Flight Volume")]
        [SerializeField] private Vector3 arenaCenter = new Vector3(0f, 0f, 90f);
        [SerializeField] private float orbitRadius = 12.5f;
        [SerializeField] private float cruiseAltitude = 9.5f;
        [SerializeField] private float swoopAltitude = 5.8f;
        [SerializeField] private float orbitAngularSpeed = 24f;

        [Header("Volumetric Breath Attack")]
        [SerializeField] private float breathCooldown = 5.4f;
        [SerializeField] private float breathDuration = 2.4f;
        [SerializeField] private float breathDamagePerSecond = 16f;
        [SerializeField] private GameObject flameStreamPrefab;
        [SerializeField] private GameObject fireGroundPrefab;
        [SerializeField] private AudioClip breathAudioClip;
        [SerializeField] private Light mouthCoreLight;

        private static readonly int IsBreathingHash = Animator.StringToHash("IsBreathing");
        private static readonly int FlightSpeedHash = Animator.StringToHash("FlightSpeed");

        private EnemyCombatAI enemyAi;
        private Animator animator;
        private Transform playerTransform;
        private Transform mouthSocket;
        private System.Action<float> onDealDamageToPlayer;

        private float orbitAngleDeg;
        private float nextBreathTime;
        private bool isBreathing;
        private bool isCrashing;
        private float currentAltitude;
        private float modelYawOffset;
        private GameObject activeStreamInstance;

        public void Bind(Transform player, System.Action<float> dealDamageToPlayer)
        {
            playerTransform = player;
            onDealDamageToPlayer = dealDamageToPlayer;
        }

        private void Awake()
        {
            enemyAi = GetComponent<EnemyCombatAI>();
            animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.enabled = true;
                animator.applyRootMotion = false;
            }

            currentAltitude = cruiseAltitude;
            nextBreathTime = Time.time + 2.0f;

            // Find MouthSocket & compute exact forward yaw offset so the Dragon always flies nose-first!
            Transform pelvis = null, head = null;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "MouthSocket") mouthSocket = t;
                else if (t.name == "Head") head = t;
                else if (t.name == "Pelvis") pelvis = t;
            }

            Transform noseRef = mouthSocket != null ? mouthSocket : head;
            if (noseRef != null && pelvis != null)
            {
                Vector3 noseDir = transform.InverseTransformPoint(noseRef.position) - transform.InverseTransformPoint(pelvis.position);
                noseDir.y = 0f;
                if (noseDir.sqrMagnitude > 0.001f)
                {
                    modelYawOffset = -Mathf.Atan2(noseDir.x, noseDir.z) * Mathf.Rad2Deg;
                }
            }
        }

        private Quaternion FaceFlightDir(Vector3 worldDir, float bankRollDeg)
        {
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 0.0001f) return transform.rotation;
            return Quaternion.LookRotation(worldDir.normalized)
                * Quaternion.Euler(0f, 0f, bankRollDeg)
                * Quaternion.Euler(0f, modelYawOffset, 0f);
        }

        private void Update()
        {
            if (enemyAi != null && enemyAi.IsDead)
            {
                if (!isCrashing)
                {
                    isCrashing = true;
                    StopBreathVisuals();
                    StartCoroutine(CrashToGroundRoutine());
                }
                return;
            }

            if (playerTransform == null)
            {
                var ctrl = FindObjectOfType<Tartarus.Combat.FPSController>();
                if (ctrl != null) playerTransform = ctrl.transform;
            }

            bool isPhase2 = enemyAi != null && enemyAi.BossEntity != null && enemyAi.BossEntity.Phase >= 2;
            float speedMult = isPhase2 ? 1.35f : 1.0f;
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(IsBreathingHash, isBreathing);
                animator.SetFloat(FlightSpeedHash, speedMult);
            }

            if (!isBreathing)
            {
                orbitAngleDeg += orbitAngularSpeed * speedMult * Time.deltaTime;
                float rad = orbitAngleDeg * Mathf.Deg2Rad;
                currentAltitude = Mathf.Lerp(currentAltitude, cruiseAltitude + Mathf.Sin(Time.time * 1.8f) * 0.6f, Time.deltaTime * 2.5f);

                Vector3 desiredPos = new Vector3(
                    arenaCenter.x + Mathf.Cos(rad) * orbitRadius,
                    currentAltitude,
                    arenaCenter.z + Mathf.Sin(rad) * orbitRadius
                );

                Vector3 moveDir = desiredPos - transform.position;
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 3.0f);

                Vector3 lookDir = moveDir.sqrMagnitude > 0.01f ? moveDir : transform.forward;
                Quaternion targetRot = FaceFlightDir(lookDir, 12f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3.5f);

                if (playerTransform != null && Time.time >= nextBreathTime && playerTransform.position.z > 62f)
                {
                    nextBreathTime = Time.time + (isPhase2 ? breathCooldown * 0.7f : breathCooldown);
                    StartCoroutine(SwoopAndBreathRoutine(isPhase2));
                }
            }
        }

        private IEnumerator SwoopAndBreathRoutine(bool isPhase2)
        {
            isBreathing = true;

            // 1. Swoop down & face player while charging breath
            float chargeTime = isPhase2 ? 0.65f : 0.85f;
            float elapsed = 0f;
            while (elapsed < chargeTime && (enemyAi == null || !enemyAi.IsDead))
            {
                elapsed += Time.deltaTime;
                currentAltitude = Mathf.Lerp(currentAltitude, swoopAltitude, Time.deltaTime * 3.0f);
                Vector3 p = transform.position;
                p.y = currentAltitude;
                transform.position = p;

                if (playerTransform != null)
                {
                    Quaternion targetRot = FaceFlightDir(playerTransform.position - transform.position, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 5f);
                }

                if (mouthCoreLight != null) mouthCoreLight.intensity = Mathf.Lerp(1.2f, 2.4f, elapsed / chargeTime);
                yield return null;
            }

            if (enemyAi != null && enemyAi.IsDead) { isBreathing = false; yield break; }

            // 2. Unleash volumetric particle stream from MouthSocket!
            if (breathAudioClip != null) AudioSource.PlayClipAtPoint(breathAudioClip, transform.position, 0.9f);

            Vector3 initialTarget = playerTransform != null ? playerTransform.position : (arenaCenter + Vector3.back * 6f);
            Vector3 sweepRight = Vector3.Cross(Vector3.up, (initialTarget - transform.position).normalized);

            Vector3 mouthPos = GetMouthPosition();
            if (flameStreamPrefab != null)
            {
                activeStreamInstance = Instantiate(flameStreamPrefab, mouthPos, Quaternion.LookRotation((initialTarget - mouthPos).normalized));
                ConfigureBreathVfx(activeStreamInstance, 0.90f, 0.75f);
                StripExcessLights(activeStreamInstance);
            }

            float nextGroundPatch = 0f;
            float bElapsed = 0f;
            while (bElapsed < breathDuration && (enemyAi == null || !enemyAi.IsDead))
            {
                bElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(bElapsed / breathDuration);
                float sweepOffset = Mathf.Lerp(-4.5f, 4.5f, u);
                Vector3 breathEnd = initialTarget + sweepRight * sweepOffset;
                breathEnd.y = 0.15f;

                mouthPos = GetMouthPosition();
                Vector3 breathDir = (breathEnd - mouthPos).normalized;

                if (activeStreamInstance != null)
                {
                    activeStreamInstance.transform.position = mouthPos;
                    activeStreamInstance.transform.rotation = Quaternion.LookRotation(breathDir);
                }

                if (fireGroundPrefab != null && bElapsed >= nextGroundPatch)
                {
                    nextGroundPatch = bElapsed + 0.16f;
                    Vector3 midPos = Vector3.Lerp(mouthPos, breathEnd, 0.50f);
                    GameObject midPuff = Instantiate(fireGroundPrefab, midPos, Quaternion.LookRotation(breathDir));
                    ConfigureBreathVfx(midPuff, 0.42f, 0.55f);
                    StripExcessLights(midPuff);
                    Destroy(midPuff, 0.55f);

                    GameObject groundFire = Instantiate(fireGroundPrefab, breathEnd, Quaternion.identity);
                    ConfigureBreathVfx(groundFire, 0.65f, 0.70f);
                    StripExcessLights(groundFire);
                    Destroy(groundFire, 1.15f);
                }

                if (playerTransform != null)
                {
                    float distToFlame = Vector3.Distance(
                        new Vector3(playerTransform.position.x, 0f, playerTransform.position.z),
                        new Vector3(breathEnd.x, 0f, breathEnd.z)
                    );
                    if (distToFlame < 3.0f)
                    {
                        onDealDamageToPlayer?.Invoke(breathDamagePerSecond * (isPhase2 ? 1.35f : 1.0f) * Time.deltaTime);
                    }
                }

                yield return null;
            }

            StopBreathVisuals();
            isBreathing = false;
        }

        private Vector3 GetMouthPosition()
        {
            if (mouthSocket != null) return mouthSocket.position;
            return transform.position + Vector3.up * 0.6f;
        }

        private static void ConfigureBreathVfx(GameObject vfxRoot, float hierarchyScale, float lifetimeMult)
        {
            if (vfxRoot == null) return;
            vfxRoot.transform.localScale = Vector3.one * hierarchyScale;
            foreach (ParticleSystem ps in vfxRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.gameObject.name.Contains("FlameEmission-Smoke"))
                {
                    ps.gameObject.SetActive(false);
                    continue;
                }
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startLifetimeMultiplier *= lifetimeMult;
                main.maxParticles = Mathf.Min(main.maxParticles, 40);
            }
        }

        private static void StripExcessLights(GameObject vfxRoot)
        {
            if (vfxRoot == null) return;
            foreach (Light l in vfxRoot.GetComponentsInChildren<Light>(true))
            {
                l.enabled = false;
            }
        }

        private void StopBreathVisuals()
        {
            if (activeStreamInstance != null)
            {
                Destroy(activeStreamInstance, 0.4f);
                activeStreamInstance = null;
            }
            if (mouthCoreLight != null) mouthCoreLight.intensity = 1.2f;
        }

        private IEnumerator CrashToGroundRoutine()
        {
            Vector3 startPos = transform.position;
            Vector3 groundPos = new Vector3(startPos.x, 1.2f, startPos.z);
            Quaternion startRot = transform.rotation;
            Quaternion crashRot = startRot * Quaternion.Euler(45f, 0f, 35f);

            float elapsed = 0f;
            while (elapsed < 1.2f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / 1.2f);
                transform.position = Vector3.Lerp(startPos, groundPos, t * t);
                transform.rotation = Quaternion.Slerp(startRot, crashRot, t);
                yield return null;
            }
        }
    }
}
