using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Tartarus.Application.UseCases;
using Tartarus.Domain.Entities;

namespace Tartarus.Infrastructure.UnityViews
{
    public struct HitResultInfo
    {
        public float DealtDamage;
        public bool IsCritical;
        public bool Killed;
    }

    /// <summary>
    /// Clean Architecture enemy & boss Unity View driven by real Blender keyframed Animator clips
    /// (Stalker_Idle / Stalker_Run / Stalker_Attack, Guardian_Idle / Guardian_Run / Guardian_Attack).
    /// Features visceral physical bullet-hit feedback: directional upper-body bone flinch in LateUpdate,
    /// multi-material PBR emissive impact flash, knockback slide, micro hit-stagger, and kinetic death collapse.
    /// </summary>
    public class EnemyCombatAI : MonoBehaviour
    {
        [Header("Identity & Zone")]
        [SerializeField] private string enemyName = "STALKER";
        [SerializeField] private int zoneIndex = 1;
        [SerializeField] private bool isBoss = false;
        [SerializeField] private float maxHealth = 120f;

        [Header("Combat Movement")]
        [SerializeField] private float moveSpeed = 4.4f;
        [SerializeField] private float attackRange = 2.8f;
        [SerializeField] private float attackDamage = 14f;
        [SerializeField] private float attackCooldown = 1.5f;
        [SerializeField] private float activationDistance = 28f;

        [Header("Dynamic Locomotion")]
        [SerializeField] private float flankStrafeStrength = 0.22f;
        [SerializeField] private float specialActionCooldown = 4.6f;

        [Header("Hit Feedback")]
        [SerializeField] private Color hitFlashColor = new Color(1.55f, 0.72f, 0.32f, 1f);
        [SerializeField] private Color critFlashColor = new Color(2.2f, 1.75f, 0.55f, 1f);
        [SerializeField] private Color telegraphColor = new Color(1.1f, 0.45f, 0.08f, 1f);
        [SerializeField] private Color phase2TintColor = new Color(1f, 0.45f, 0.1f, 1f);

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Health domainHealth;
        private BossEntity bossEntity;
        private TakeDamageUseCase damageUseCase;
        private Transform playerTransform;
        private Action<float> onDealDamageToPlayer;
        private Action<int, EnemyCombatAI> onDefeatedCallback;
        private Action<bool> onHitFeedbackCallback;

        private Animator animator;
        private Renderer[] renderers;
        private readonly List<Material[]> rendererMaterials = new List<Material[]>();
        private readonly List<Color[]> originalEmissions = new List<Color[]>();
        private MaterialPropertyBlock flashMpb;
        private Collider mainCollider;

        // Cached upper-body bones for directional impact flinch in LateUpdate (runs after Animator)
        private Transform chestBone;
        private Transform neckBone;
        private Transform headBone;
        private Transform upperArmL;
        private Transform upperArmR;

        // Damped spring state for directional bullet-impact flinch
        private Vector3 flinchWorldAxis = Vector3.right;
        private float flinchBendDeg;
        private float flinchBendVel;
        private float flinchTwistDeg;
        private float flinchTwistVel;
        private float flinchCritBoost = 1f;

        // Stagger, knockback, hitstop & emissive flash timers (no overlapping coroutine conflicts)
        private Vector3 knockbackVelocity;
        private Vector3 lastHitDir = Vector3.forward;
        private float staggerTimer;
        private float hitStopTimer;
        private float hitFlashTimer;
        private float hitFlashDuration = 0.11f;
        private Color activeFlashColor;
        private bool isTelegraphing;
        private int consecutiveHits;
        private float lastDamagedTime = -99f;
        private float trailHealthRatio = 1f;

        private float nextAttackTime;
        private float nextSpecialTime;
        private bool isAggroActive;
        private bool isDeadVisual;
        private bool isPerformingAction;
        private bool isQuadruped;
        private bool isAerialBoss;
        private Vector3 baseScale;
        private float baseY;
        private float strafeSign;
        private float modelYawOffset;

        public int ZoneIndex => zoneIndex;
        public bool IsBoss => isBoss;
        public string EnemyName => enemyName;
        public Health DomainHealth => domainHealth;
        public BossEntity BossEntity => bossEntity;
        public bool IsDead => domainHealth != null && domainHealth.IsDead;
        public float HealthRatio => domainHealth != null ? Mathf.Clamp01(domainHealth.Ratio) : 0f;
        public float TrailHealthRatio => trailHealthRatio;
        public float LastDamagedTime => lastDamagedTime;

        public Vector3 GetHealthBarWorldPos()
        {
            if (mainCollider != null)
            {
                return new Vector3(mainCollider.bounds.center.x, mainCollider.bounds.max.y + 0.32f, mainCollider.bounds.center.z);
            }
            if (headBone != null)
            {
                return headBone.position + Vector3.up * 0.45f;
            }
            return transform.position + Vector3.up * 1.8f;
        }

        public void Initialize(
            TakeDamageUseCase takeDamageUseCase,
            Transform player,
            Action<float> dealDamageToPlayer,
            Action<int, EnemyCombatAI> onDefeated,
            Action<bool> onHitFeedback)
        {
            damageUseCase = takeDamageUseCase;
            playerTransform = player;
            onDealDamageToPlayer = dealDamageToPlayer;
            onDefeatedCallback = onDefeated;
            onHitFeedbackCallback = onHitFeedback;

            if (isBoss)
            {
                bossEntity = new BossEntity(enemyName, maxHealth, 0.5f);
                domainHealth = bossEntity;
                bossEntity.OnPhaseChanged += HandleBossPhaseChanged;
            }
            else
            {
                domainHealth = new Health(maxHealth, enableOneShotProtection: false);
            }

            trailHealthRatio = 1f;
            domainHealth.OnDied += HandleDied;
        }

        private void Awake()
        {
            baseScale = transform.localScale;
            baseY = transform.position.y;
            strafeSign = (UnityEngine.Random.value > 0.5f) ? 1f : -1f;
            nextSpecialTime = Time.time + UnityEngine.Random.Range(2.0f, 4.0f);
            isAerialBoss = GetComponent<DragonFlightBreathController>() != null;

            mainCollider = GetComponent<Collider>();
            animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.enabled = true;
                animator.applyRootMotion = false;
            }

            flashMpb = new MaterialPropertyBlock();
            renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null)
                {
                    rendererMaterials.Add(Array.Empty<Material>());
                    originalEmissions.Add(Array.Empty<Color>());
                    continue;
                }

                // Instanced material array so _EMISSION keyword can be cleanly enabled across all submeshes
                Material[] mats = r.materials;
                Color[] origEm = new Color[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    bool hadEmission = mats[m].IsKeywordEnabled("_EMISSION");
                    origEm[m] = (hadEmission && mats[m].HasProperty(EmissionColorId))
                        ? mats[m].GetColor(EmissionColorId)
                        : Color.black;

                    if (!hadEmission && mats[m].HasProperty(EmissionColorId))
                    {
                        mats[m].EnableKeyword("_EMISSION");
                        mats[m].SetColor(EmissionColorId, Color.black);
                    }
                }
                rendererMaterials.Add(mats);
                originalEmissions.Add(origEm);
            }

            CacheRigBonesAndOrientation();
        }

        private void CacheRigBonesAndOrientation()
        {
            Transform pelvis = null;
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Head": headBone = t; break;
                    case "Neck": neckBone = t; break;
                    case "Chest": chestBone = t; break;
                    case "Pelvis": pelvis = t; break;
                    case "UpperArm.L": upperArmL = t; break;
                    case "UpperArm.R": upperArmR = t; break;
                    case "FrontLegUpper.L": isQuadruped = true; break;
                }
            }

            if (headBone != null && pelvis != null)
            {
                Vector3 headDirLocal = transform.InverseTransformPoint(headBone.position) - transform.InverseTransformPoint(pelvis.position);
                headDirLocal.y = 0f;
                if (headDirLocal.sqrMagnitude > 0.001f)
                {
                    float meshFacingYaw = Mathf.Atan2(headDirLocal.x, headDirLocal.z) * Mathf.Rad2Deg;
                    float snapped = Mathf.Round(meshFacingYaw / 90f) * 90f;
                    modelYawOffset = -snapped;
                }
            }
        }

        private Quaternion FaceDirection(Vector3 worldDir)
        {
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 0.0001f) return transform.rotation;
            return Quaternion.LookRotation(worldDir.normalized) * Quaternion.Euler(0f, modelYawOffset, 0f);
        }

        private void OnDestroy()
        {
            if (domainHealth != null) domainHealth.OnDied -= HandleDied;
            if (bossEntity != null) bossEntity.OnPhaseChanged -= HandleBossPhaseChanged;
        }

        public void ActivateZoneAggro()
        {
            isAggroActive = true;
        }

        private void Update()
        {
            // Smooth HP trail for world-space health bar
            float curRatio = HealthRatio;
            if (trailHealthRatio > curRatio)
            {
                trailHealthRatio = Mathf.MoveTowards(trailHealthRatio, curRatio, Time.deltaTime * 0.55f);
            }
            else
            {
                trailHealthRatio = curRatio;
            }

            // Update hit-flash emission & animator hitstop for ALL enemies (including aerial dragon boss)
            UpdateHitFlashVisuals();
            UpdateHitStopAndFlinchSpring();

            // Aerial DragonFlightBreathController owns its own flight & Animator movement
            if (isAerialBoss) return;

            if (isDeadVisual || playerTransform == null || domainHealth == null || domainHealth.IsDead)
            {
                SetAnimatorMove(false, 1f);
                return;
            }

            // Apply damped bullet-impact knockback slide with wall collision guard
            if (knockbackVelocity.sqrMagnitude > 0.0025f)
            {
                Vector3 step = knockbackVelocity * Time.deltaTime;
                Vector3 probeOrigin = transform.position + Vector3.up * 0.65f;
                if (!Physics.SphereCast(probeOrigin, 0.35f, step.normalized, out RaycastHit wallHit, step.magnitude + 0.35f, ~0, QueryTriggerInteraction.Ignore)
                    || wallHit.collider.GetComponentInParent<EnemyCombatAI>() != null)
                {
                    Vector3 pushed = transform.position + step;
                    pushed.y = baseY;
                    transform.position = pushed;
                }
                knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, Time.deltaTime * 11.5f);
            }
            else
            {
                knockbackVelocity = Vector3.zero;
            }

            // Briefly pause forward advance while visibly staggered by bullet impact
            if (staggerTimer > 0f)
            {
                staggerTimer = Mathf.Max(0f, staggerTimer - Time.deltaTime);
                if (!isPerformingAction)
                {
                    SetAnimatorMove(false, 0.5f);
                }
                return;
            }

            if (isPerformingAction) return;

            Vector3 toPlayer = playerTransform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!isAggroActive)
            {
                if (dist <= activationDistance) isAggroActive = true;
                else
                {
                    SetAnimatorMove(false, 1f);
                    return;
                }
            }

            Vector3 forwardDir = dist > 0.05f ? toPlayer.normalized : transform.forward;
            bool isPhase2 = isBoss && bossEntity != null && bossEntity.Phase >= 2;
            float effectiveSpeed = isPhase2 ? moveSpeed * 1.35f : moveSpeed;
            float effectiveCooldown = isPhase2 ? attackCooldown * 0.75f : attackCooldown;

            // Special dynamic pounce / charge
            if (Time.time >= nextSpecialTime && dist > attackRange + 1.8f && dist < (isBoss ? 16f : 9.5f))
            {
                nextSpecialTime = Time.time + (isPhase2 ? specialActionCooldown * 0.7f : specialActionCooldown);
                if (isQuadruped)
                {
                    StartCoroutine(StalkerPounceRoutine(forwardDir, Mathf.Min(dist - 1.2f, 5.8f)));
                }
                else
                {
                    StartCoroutine(GuardianChargeRoutine(forwardDir, Mathf.Min(dist - 1.5f, 8.0f), isPhase2));
                }
                return;
            }

            if (dist > attackRange)
            {
                // Gentle tactical flanking weave + obstacle steering
                Vector3 rightDir = Vector3.Cross(Vector3.up, forwardDir);
                float weave = Mathf.Sin(Time.time * 1.4f) * flankStrafeStrength * strafeSign;
                float weaveScale = Mathf.Clamp01((dist - attackRange) / 6f);
                Vector3 moveDir = (forwardDir + rightDir * (weave * weaveScale)).normalized;

                Vector3 rayOrigin = transform.position + Vector3.up * 0.6f;
                if (Physics.SphereCast(rayOrigin, 0.45f, moveDir, out RaycastHit hit, 1.8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<Tartarus.Combat.FPSController>() == null &&
                        hit.collider.GetComponentInParent<EnemyCombatAI>() == null)
                    {
                        strafeSign = -strafeSign;
                        moveDir = (forwardDir + rightDir * (strafeSign * 0.9f)).normalized;
                    }
                }

                Quaternion targetRot = FaceDirection(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 7f);

                Vector3 nextPos = transform.position + moveDir * (effectiveSpeed * Time.deltaTime);
                nextPos.y = baseY;
                transform.position = nextPos;

                SetAnimatorMove(true, isPhase2 ? 1.3f : 1.0f);
            }
            else
            {
                SetAnimatorMove(false, 1f);
                Quaternion targetRot = FaceDirection(forwardDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 9f);

                if (Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + effectiveCooldown;
                    StartCoroutine(PerformMeleeStrikeRoutine(forwardDir));
                }
            }
        }

        private void LateUpdate()
        {
            // Additive directional bone flinch AFTER Blender Animator evaluates the current pose.
            // Zero drift/wobble when unhit; snaps chest/neck/head backward along bullet travel direction on impact.
            if (isDeadVisual) return;
            if (Mathf.Abs(flinchBendDeg) < 0.05f && Mathf.Abs(flinchTwistDeg) < 0.05f) return;

            Quaternion bendRot = Quaternion.AngleAxis(flinchBendDeg, flinchWorldAxis);
            Quaternion twistRot = Quaternion.AngleAxis(flinchTwistDeg, Vector3.up);
            Quaternion fullKick = twistRot * bendRot;

            if (chestBone != null)
            {
                chestBone.rotation = Quaternion.Slerp(Quaternion.identity, fullKick, 0.58f) * chestBone.rotation;
            }
            if (neckBone != null)
            {
                neckBone.rotation = Quaternion.Slerp(Quaternion.identity, fullKick, 0.72f) * neckBone.rotation;
            }
            if (headBone != null)
            {
                float headWeight = Mathf.Clamp(0.95f * flinchCritBoost, 0.8f, 1.45f);
                Quaternion headRot = Quaternion.AngleAxis(flinchBendDeg * headWeight, flinchWorldAxis)
                    * Quaternion.AngleAxis(flinchTwistDeg * headWeight, Vector3.up);
                headBone.rotation = headRot * headBone.rotation;
            }
            if (upperArmL != null)
            {
                upperArmL.rotation = Quaternion.Slerp(Quaternion.identity, fullKick, 0.42f) * upperArmL.rotation;
            }
            if (upperArmR != null)
            {
                upperArmR.rotation = Quaternion.Slerp(Quaternion.identity, fullKick, 0.42f) * upperArmR.rotation;
            }
        }

        private void UpdateHitStopAndFlinchSpring()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Brief animator hitstop freeze on impact so shots feel punchy
            if (hitStopTimer > 0f)
            {
                hitStopTimer = Mathf.Max(0f, hitStopTimer - dt);
                if (animator != null && animator.enabled)
                {
                    animator.speed = hitStopTimer > 0f ? (isBoss ? 0.45f : 0.22f) : 1f;
                }
            }

            // 2nd-order damped harmonic spring for bone impact flinch (snappy recoil + clean settle)
            const float stiffness = 240f;
            const float damping = 17f;

            float bendAccel = -stiffness * flinchBendDeg - damping * flinchBendVel;
            flinchBendVel += bendAccel * dt;
            flinchBendDeg = Mathf.Clamp(flinchBendDeg + flinchBendVel * dt, -38f, 38f);

            float twistAccel = -stiffness * flinchTwistDeg - damping * flinchTwistVel;
            flinchTwistVel += twistAccel * dt;
            flinchTwistDeg = Mathf.Clamp(flinchTwistDeg + flinchTwistVel * dt, -34f, 34f);

            if (Mathf.Abs(flinchBendDeg) < 0.05f && Mathf.Abs(flinchBendVel) < 0.5f)
            {
                flinchBendDeg = 0f;
                flinchBendVel = 0f;
            }
            if (Mathf.Abs(flinchTwistDeg) < 0.05f && Mathf.Abs(flinchTwistVel) < 0.5f)
            {
                flinchTwistDeg = 0f;
                flinchTwistVel = 0f;
            }
        }

        private void UpdateHitFlashVisuals()
        {
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.deltaTime);
                float u = Mathf.Clamp01(hitFlashTimer / Mathf.Max(0.01f, hitFlashDuration));
                float intensity = u * u; // Fast crisp peak, smooth falloff
                ApplyEmissionOverlay(activeFlashColor * intensity);
            }
            else if (isTelegraphing)
            {
                float pulse = 0.45f + 0.35f * Mathf.Sin(Time.time * 24f);
                ApplyEmissionOverlay(telegraphColor * pulse);
            }
            else
            {
                ApplyEmissionOverlay(Color.black);
            }
        }

        private void ApplyEmissionOverlay(Color additiveEmission)
        {
            bool zero = additiveEmission.r <= 0.001f && additiveEmission.g <= 0.001f && additiveEmission.b <= 0.001f;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] mats = rendererMaterials[i];
                Color[] orig = originalEmissions[i];

                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    r.GetPropertyBlock(flashMpb, m);
                    Color targetEm = zero ? orig[m] : (orig[m] + additiveEmission);
                    flashMpb.SetColor(EmissionColorId, targetEm);
                    r.SetPropertyBlock(flashMpb, m);
                }
            }
        }

        private void SetAnimatorMove(bool moving, float speed)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetBool(IsMovingHash, moving);
            animator.SetFloat(AnimSpeedHash, speed);
        }

        private void TriggerAnimatorAttack()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetTrigger(AttackHash);
        }

        public HitResultInfo ReceiveBulletHit(float rawDamage, Vector3 hitPoint, Vector3 hitNormal)
        {
            HitResultInfo result = default;
            if (domainHealth == null || domainHealth.IsDead || damageUseCase == null) return result;

            isAggroActive = true;
            lastDamagedTime = Time.time;

            // Determine critical headshot zone (upper 28% of collider OR near Head bone)
            HitboxType hitbox = HitboxType.Body;
            if (headBone != null && Vector3.Distance(hitPoint, headBone.position) <= (isBoss ? 1.15f : 0.48f))
            {
                hitbox = HitboxType.Head;
            }
            else if (mainCollider != null)
            {
                float heightRatio = (hitPoint.y - mainCollider.bounds.min.y) / Mathf.Max(0.01f, mainCollider.bounds.size.y);
                if (heightRatio >= 0.72f) hitbox = HitboxType.Head;
            }

            float dealt = damageUseCase.Execute(domainHealth, rawDamage, hitbox, Time.time);
            result.DealtDamage = dealt;
            result.IsCritical = (hitbox == HitboxType.Head);
            result.Killed = domainHealth.IsDead;

            if (dealt > 0f)
            {
                onHitFeedbackCallback?.Invoke(result.IsCritical);

                // Compute exact horizontal bullet travel direction away from shooter
                Vector3 impactDir = -hitNormal;
                if (playerTransform != null)
                {
                    Vector3 fromPlayer = (hitPoint - playerTransform.position);
                    fromPlayer.y = 0f;
                    if (fromPlayer.sqrMagnitude > 0.01f) impactDir = fromPlayer.normalized;
                }
                else
                {
                    impactDir.y = 0f;
                    if (impactDir.sqrMagnitude > 0.001f) impactDir.Normalize();
                    else impactDir = -transform.forward;
                }
                lastHitDir = impactDir;

                if (!domainHealth.IsDead)
                {
                    TriggerPhysicalHitReaction(impactDir, hitPoint, result.IsCritical);
                }
            }

            return result;
        }

        private void TriggerPhysicalHitReaction(Vector3 impactDir, Vector3 hitPoint, bool isCritical)
        {
            consecutiveHits++;
            bool heavyStagger = isCritical || (consecutiveHits % 3 == 0);

            // 1. Multi-material PBR emissive impact flash across ALL material slots
            hitFlashDuration = isCritical ? 0.14f : 0.10f;
            hitFlashTimer = hitFlashDuration;
            activeFlashColor = isCritical ? critFlashColor : hitFlashColor;

            // 2. Directional bone flinch impulse (bends chest/neck/head backward along exact bullet path)
            Vector3 horizDir = new Vector3(impactDir.x, 0f, impactDir.z);
            if (horizDir.sqrMagnitude > 0.001f)
            {
                flinchWorldAxis = Vector3.Cross(Vector3.up, horizDir.normalized).normalized;
            }

            float bendKick = isBoss ? (isCritical ? 210f : 135f) : (isCritical ? 460f : (heavyStagger ? 360f : 275f));
            flinchBendVel = Mathf.Clamp(flinchBendVel + bendKick, -620f, 620f);
            flinchCritBoost = isCritical ? 1.45f : 1.0f;

            // Twist struck shoulder backward based on which side of the enemy was hit
            Vector3 toHit = hitPoint - transform.position;
            Vector3 bulletRight = Vector3.Cross(Vector3.up, impactDir).normalized;
            float sideDot = Vector3.Dot(toHit, bulletRight);
            float sideSign = Mathf.Abs(sideDot) > 0.08f ? Mathf.Sign(sideDot) : ((consecutiveHits % 2 == 0) ? 1f : -1f);
            float twistKick = sideSign * (isBoss ? 110f : (isCritical ? 320f : 220f));
            flinchTwistVel = Mathf.Clamp(flinchTwistVel + twistKick, -520f, 520f);

            // 3. Tactile micro hitstop + stride stagger + smooth knockback slide
            hitStopTimer = isCritical ? 0.095f : 0.065f;
            if (!isAerialBoss && !isPerformingAction)
            {
                float knockStrength = isQuadruped ? (heavyStagger ? 4.4f : 3.2f) : (heavyStagger ? 2.6f : 1.7f);
                knockbackVelocity = impactDir * knockStrength;
                staggerTimer = Mathf.Max(staggerTimer, isCritical ? 0.24f : (heavyStagger ? 0.19f : 0.12f));
            }
        }

        private IEnumerator StalkerPounceRoutine(Vector3 dir, float leapDistance)
        {
            isPerformingAction = true;
            SetAnimatorMove(false, 1f);
            isTelegraphing = true;
            transform.rotation = FaceDirection(dir);
            TriggerAnimatorAttack();

            yield return new WaitForSeconds(0.18f);
            isTelegraphing = false;

            if (isDeadVisual) { isPerformingAction = false; yield break; }

            Vector3 startPos = transform.position;
            Vector3 targetPos = startPos + dir * leapDistance;
            float duration = 0.48f;
            float elapsed = 0f;
            while (elapsed < duration && !isDeadVisual)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
                pos.y = baseY + Mathf.Sin(t * Mathf.PI) * 1.25f;
                transform.position = pos;
                yield return null;
            }

            if (!isDeadVisual)
            {
                Vector3 landed = transform.position;
                landed.y = baseY;
                transform.position = landed;
                if (playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) <= attackRange + 1.3f)
                {
                    onDealDamageToPlayer?.Invoke(attackDamage * 1.25f);
                }
            }

            yield return new WaitForSeconds(0.15f);
            isPerformingAction = false;
        }

        private IEnumerator GuardianChargeRoutine(Vector3 dir, float chargeDistance, bool isPhase2)
        {
            isPerformingAction = true;
            SetAnimatorMove(true, 1.45f);
            isTelegraphing = true;
            transform.rotation = FaceDirection(dir);

            yield return new WaitForSeconds(isPhase2 ? 0.30f : 0.42f);
            isTelegraphing = false;
            if (isDeadVisual) { isPerformingAction = false; yield break; }

            Vector3 startPos = transform.position;
            Vector3 targetPos = startPos + dir * chargeDistance;
            float duration = isPhase2 ? 0.65f : 0.85f;
            float elapsed = 0f;
            while (elapsed < duration && !isDeadVisual)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 pos = Vector3.Lerp(startPos, targetPos, t * t);
                pos.y = baseY;
                transform.position = pos;
                yield return null;
            }

            if (!isDeadVisual)
            {
                TriggerAnimatorAttack();
                yield return new WaitForSeconds(0.28f);
                if (playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) <= attackRange + 1.8f)
                {
                    onDealDamageToPlayer?.Invoke(attackDamage * (isPhase2 ? 1.45f : 1.2f));
                }
            }

            isPerformingAction = false;
        }

        private IEnumerator PerformMeleeStrikeRoutine(Vector3 dir)
        {
            isPerformingAction = true;
            SetAnimatorMove(false, 1f);
            isTelegraphing = true;
            TriggerAnimatorAttack();

            yield return new WaitForSeconds(0.32f);
            isTelegraphing = false;

            if (!isDeadVisual && playerTransform != null && Vector3.Distance(transform.position, playerTransform.position) <= attackRange + 1.2f)
            {
                float dmg = (isBoss && bossEntity != null && bossEntity.Phase >= 2) ? attackDamage * 1.35f : attackDamage;
                onDealDamageToPlayer?.Invoke(dmg);
            }

            yield return new WaitForSeconds(0.35f);
            isPerformingAction = false;
        }

        private void HandleBossPhaseChanged(int newPhase)
        {
            if (newPhase >= 2)
            {
                transform.localScale = baseScale * 1.06f;
                for (int i = 0; i < originalEmissions.Count; i++)
                {
                    Color[] orig = originalEmissions[i];
                    for (int m = 0; m < orig.Length; m++)
                    {
                        orig[m] += phase2TintColor * 0.22f;
                    }
                }
            }
        }

        private void HandleDied()
        {
            if (isDeadVisual) return;
            isDeadVisual = true;
            isPerformingAction = false;
            isTelegraphing = false;
            hitFlashDuration = 0.22f;
            hitFlashTimer = 0.22f;
            activeFlashColor = critFlashColor;

            if (animator != null)
            {
                animator.speed = 1f;
                animator.enabled = false;
            }
            if (mainCollider != null) mainCollider.enabled = false;
            onDefeatedCallback?.Invoke(zoneIndex, this);

            if (!isAerialBoss)
            {
                StartCoroutine(DeathCollapseRoutine());
            }
        }

        private IEnumerator DeathCollapseRoutine()
        {
            // Kinetic backward collapse along the killing bullet's exact momentum vector
            Vector3 fallDir = new Vector3(lastHitDir.x, 0f, lastHitDir.z);
            if (fallDir.sqrMagnitude < 0.001f) fallDir = -transform.forward;
            fallDir.Normalize();

            Vector3 fallAxis = Vector3.Cross(Vector3.up, fallDir).normalized;
            Quaternion startRot = transform.rotation;
            Quaternion endRot = Quaternion.AngleAxis(88f, fallAxis) * startRot;
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + fallDir * (isQuadruped ? 1.15f : 0.85f) + Vector3.down * (isQuadruped ? 0.35f : 0.65f);

            float duration = 0.42f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeIn = t * t;
                float easeOut = 1f - (1f - t) * (1f - t);
                transform.rotation = Quaternion.Slerp(startRot, endRot, easeIn);
                Vector3 pos = Vector3.Lerp(startPos, endPos, easeOut);
                pos.y = Mathf.Lerp(startPos.y, endPos.y, easeIn);
                transform.position = pos;
                yield return null;
            }

            yield return new WaitForSeconds(2.5f);
            gameObject.SetActive(false);
        }
    }
}
