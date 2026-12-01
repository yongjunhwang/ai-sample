using System.Collections;
using UnityEngine;
using Tartarus.Infrastructure.UnityViews;

namespace Tartarus.Combat
{
    public class HitImpactSystem : MonoBehaviour
    {
        [Header("Weapon View Reference")]
        [SerializeField] private FPSWeaponView weaponView;

        [Header("Impact VFX Prefabs")]
        [SerializeField] private GameObject hitImpactMetalPrefab;
        [SerializeField] private GameObject hitImpactFleshPrefab;
        [SerializeField] private GameObject hitImpactExplosionPrefab;

        [Header("Impact VFX Scaling (Keep Sightlines Clear)")]
        [SerializeField] private float monsterBloodScale = 0.13f;
        [SerializeField] private float monsterSparkScale = 0.24f;
        [SerializeField] private float critSparkScale = 0.32f;
        [SerializeField] private float metalImpactScale = 0.36f;

        [Header("Tracer & Muzzle")]
        [SerializeField] private LineRenderer tracerPrefab;
        [SerializeField] private float tracerDuration = 0.045f;

        [Header("Damage Settings")]
        [SerializeField] private float damage = 35f;
        [SerializeField] private float maxRange = 120f;
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Impact Audio")]
        [SerializeField] private AudioClip impactFleshSound;
        [SerializeField] private AudioClip impactMetalSound;
        [SerializeField] private AudioSource audioSource;

        private TutorialStageHUD cachedStageHud;

        private void Awake()
        {
            if (weaponView == null) weaponView = GetComponentInChildren<FPSWeaponView>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            cachedStageHud = FindObjectOfType<TutorialStageHUD>();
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

        private void HandleWeaponFired(Vector3 origin, Vector3 direction)
        {
            Ray ray = new Ray(origin, direction);
            Vector3 endPoint = origin + direction * maxRange;

            int viewmodelLayer = LayerMask.NameToLayer("WeaponViewmodel");
            int effectiveMask = viewmodelLayer >= 0 ? (hitLayers & ~(1 << viewmodelLayer)) : hitLayers;

            if (Physics.Raycast(ray, out RaycastHit hit, maxRange, effectiveMask, QueryTriggerInteraction.Ignore))
            {
                endPoint = hit.point;
                SpawnImpactEffect(hit);
            }

            // Spawn bullet tracer
            Vector3 muzzlePos = weaponView != null ? weaponView.MuzzlePoint.position : origin;
            StartCoroutine(DrawTracerRoutine(muzzlePos, endPoint));
        }

        private void SpawnImpactEffect(RaycastHit hit)
        {
            EnemyCombatAI enemyAi = hit.collider.GetComponentInParent<EnemyCombatAI>();
            TargetMonster legacyMonster = enemyAi == null ? hit.collider.GetComponentInParent<TargetMonster>() : null;
            bool isMonster = enemyAi != null || legacyMonster != null;

            // 1. Apply damage first so we know if it's a Critical Headshot or Kill!
            float activeDamage = weaponView != null ? weaponView.WeaponDamage : damage;
            bool isCritical = false;
            float dealtDamage = activeDamage;

            if (enemyAi != null)
            {
                HitResultInfo hitResult = enemyAi.ReceiveBulletHit(activeDamage, hit.point, hit.normal);
                isCritical = hitResult.IsCritical;
                dealtDamage = hitResult.DealtDamage;

                if (dealtDamage > 0f)
                {
                    if (cachedStageHud == null) cachedStageHud = FindObjectOfType<TutorialStageHUD>();
                    if (cachedStageHud != null)
                    {
                        cachedStageHud.SpawnDamagePopup(hit.point + Vector3.up * 0.15f, dealtDamage, isCritical);
                    }
                }
            }
            else if (legacyMonster != null)
            {
                legacyMonster.TakeDamage(activeDamage, hit.point, hit.normal);
                FPSHUD hud = FindObjectOfType<FPSHUD>();
                if (hud != null) hud.TriggerHitmarker();
            }
            else if (hit.rigidbody != null)
            {
                hit.rigidbody.AddForceAtPosition(-hit.normal * 300f, hit.point);
            }

            Quaternion normalRot = hit.normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(hit.normal) : Quaternion.identity;

            // 2. Spawn tight, non-obscuring VFX scaled properly via ParticleSystemScalingMode.Hierarchy
            if (isMonster)
            {
                // Compact dark-crimson bio-spray (eliminates the oversized 3m red paint blob)
                if (hitImpactFleshPrefab != null)
                {
                    GameObject bioVfx = Instantiate(hitImpactFleshPrefab, hit.point + hit.normal * 0.03f, normalRot);
                    ConfigureMonsterBloodVfx(bioVfx, isCritical ? monsterBloodScale * 1.25f : monsterBloodScale, isCritical);
                    Destroy(bioVfx, 0.9f);
                }

                // Crisp biomechanical armor spark right at the bullet contact point
                if (hitImpactMetalPrefab != null)
                {
                    GameObject sparkVfx = Instantiate(hitImpactMetalPrefab, hit.point + hit.normal * 0.02f, normalRot);
                    ConfigureArmorSparkVfx(sparkVfx, isCritical ? critSparkScale : monsterSparkScale, isCritical);
                    Destroy(sparkVfx, 0.7f);
                }
            }
            else
            {
                // Metal / environment impact sparks (clean, scaled so it never blinds ADS)
                GameObject envPrefab = hitImpactMetalPrefab != null ? hitImpactMetalPrefab : hitImpactExplosionPrefab;
                if (envPrefab != null)
                {
                    GameObject vfx = Instantiate(envPrefab, hit.point + hit.normal * 0.02f, normalRot);
                    ConfigureMetalWallVfx(vfx, metalImpactScale);
                    Destroy(vfx, 1.1f);
                }
            }

            // 3. Impact audio (crisp pitch bump on critical hit)
            AudioClip clip = isMonster ? impactFleshSound : impactMetalSound;
            if (clip != null)
            {
                if (audioSource != null)
                {
                    audioSource.pitch = isCritical ? 1.32f : Random.Range(0.95f, 1.08f);
                    audioSource.PlayOneShot(clip, isCritical ? 0.85f : 0.65f);
                }
                else
                {
                    AudioSource.PlayClipAtPoint(clip, hit.point, 0.7f);
                }
            }
        }

        private static void ConfigureMonsterBloodVfx(GameObject vfxRoot, float scale, bool isCritical)
        {
            if (vfxRoot == null) return;
            vfxRoot.transform.localScale = Vector3.one * scale;

            Color darkCrimson = isCritical
                ? new Color(0.85f, 0.14f, 0.08f, 0.85f)
                : new Color(0.48f, 0.04f, 0.04f, 0.78f);

            foreach (ParticleSystem ps in vfxRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                string n = ps.gameObject.name;
                // Eliminate giant 3m red paint blob & long stretched red laser spikes even at point-blank range
                if (n.EndsWith("Blood-Blood") || n.EndsWith("Blood-Smoke"))
                {
                    ps.gameObject.SetActive(false);
                    continue;
                }

                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startLifetimeMultiplier *= 0.35f;
                main.startSpeedMultiplier *= 0.32f;
                main.startSizeMultiplier *= 0.45f;
                main.startColor = darkCrimson;
                main.maxParticles = Mathf.Min(main.maxParticles, 10);

                // Clamp Stretched Billboard velocity stretching so sparks never turn into huge screen spikes
                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null && psr.renderMode == ParticleSystemRenderMode.Stretch)
                {
                    psr.velocityScale = Mathf.Min(psr.velocityScale, 0.03f);
                    psr.lengthScale = Mathf.Min(psr.lengthScale, 1.4f);
                }
            }
        }

        private static void ConfigureArmorSparkVfx(GameObject vfxRoot, float scale, bool isCritical)
        {
            if (vfxRoot == null) return;
            vfxRoot.transform.localScale = Vector3.one * scale;

            Color sparkTint = isCritical
                ? new Color(1.0f, 0.85f, 0.25f, 1.0f)
                : new Color(1.0f, 0.62f, 0.22f, 0.92f);

            foreach (ParticleSystem ps in vfxRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                string n = ps.gameObject.name;
                if (n.Contains("Shockwave") || n.Contains("Smoke") || n.Contains("Haze"))
                {
                    ps.gameObject.SetActive(false);
                    continue;
                }

                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startLifetimeMultiplier *= 0.55f;
                main.startColor = sparkTint;
            }
        }

        private static void ConfigureMetalWallVfx(GameObject vfxRoot, float scale)
        {
            if (vfxRoot == null) return;
            vfxRoot.transform.localScale = Vector3.one * scale;

            foreach (ParticleSystem ps in vfxRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                string n = ps.gameObject.name;
                if (n.Contains("Shockwave") || n.Contains("Haze"))
                {
                    ps.gameObject.SetActive(false);
                    continue;
                }
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startLifetimeMultiplier *= 0.65f;
            }
        }

        private IEnumerator DrawTracerRoutine(Vector3 start, Vector3 end)
        {
            GameObject lineObj = new GameObject("BulletTracer");
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.012f;
            lr.endWidth = 0.004f;
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);

            // Glowing cyan material for sci-fi theme
            Material mat = new Material(Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Particles/Standard Unlit"));
            mat.color = new Color(0.25f, 0.88f, 1.0f, 0.85f);
            lr.material = mat;

            yield return new WaitForSeconds(tracerDuration);
            Destroy(mat);
            Destroy(lineObj);
        }
    }
}
