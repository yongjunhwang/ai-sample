using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Tartarus.Combat
{
    public class TargetMonster : MonoBehaviour
    {
        [Header("Monster Attributes")]
        [SerializeField] private float maxHealth = 300f;
        [SerializeField] private float currentHealth;
        [SerializeField] private string monsterName = "BIO-TITAN GUARDIAN";

        [Header("Visual Feedback")]
        [SerializeField] private Renderer[] modelRenderers;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.2f, 0.2f, 1f);
        [SerializeField] private float hitFlashDuration = 0.1f;
        [SerializeField] private float flinchDistance = 0.15f;
        [SerializeField] private float flinchSpeed = 15f;

        [Header("Death Effects")]
        [SerializeField] private GameObject deathVfxPrefab;
        [SerializeField] private float respawnTime = 4.0f;

        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Vector3 flinchOffset;
        private Dictionary<Renderer, Color[]> originalColors = new Dictionary<Renderer, Color[]>();
        private bool isDead;
        private Transform playerTarget;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public string MonsterName => monsterName;
        public bool IsDead => isDead;

        public System.Action<float, float> OnHealthChanged;

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            currentHealth = maxHealth;

            if (modelRenderers == null || modelRenderers.Length == 0)
            {
                modelRenderers = GetComponentsInChildren<Renderer>();
            }

            // Cache original material colors
            foreach (var r in modelRenderers)
            {
                if (r == null) continue;
                Material[] mats = r.materials;
                Color[] cols = new Color[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i].HasProperty("_Color"))
                        cols[i] = mats[i].color;
                    else
                        cols[i] = Color.white;
                }
                originalColors[r] = cols;
            }
        }

        private void Start()
        {
            FPSController player = FindObjectOfType<FPSController>();
            if (player != null) playerTarget = player.transform;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void Update()
        {
            if (isDead) return;

            // Flinch recovery
            flinchOffset = Vector3.Lerp(flinchOffset, Vector3.zero, Time.deltaTime * flinchSpeed);
            transform.position = initialPosition + flinchOffset;

            // Subtle breathing/idle hover
            float idleBob = Mathf.Sin(Time.time * 2.5f) * 0.05f;
            transform.position += new Vector3(0f, idleBob, 0f);

            // Turn towards player slowly
            if (playerTarget != null)
            {
                Vector3 lookDir = playerTarget.position - transform.position;
                lookDir.y = 0;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 3.0f);
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (isDead) return;

            currentHealth -= amount;
            currentHealth = Mathf.Max(0f, currentHealth);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // Apply Flinch Knockback away from hit normal
            flinchOffset += -hitNormal * flinchDistance;

            // Flash red
            StartCoroutine(HitFlashRoutine());

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            foreach (var kvp in originalColors)
            {
                if (kvp.Key == null) continue;
                foreach (var mat in kvp.Key.materials)
                {
                    if (mat.HasProperty("_Color")) mat.color = hitFlashColor;
                }
            }

            yield return new WaitForSeconds(hitFlashDuration);

            foreach (var kvp in originalColors)
            {
                if (kvp.Key == null) continue;
                Material[] mats = kvp.Key.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (i < kvp.Value.Length && mats[i].HasProperty("_Color"))
                    {
                        mats[i].color = kvp.Value[i];
                    }
                }
            }
        }

        private void Die()
        {
            isDead = true;

            if (deathVfxPrefab != null)
            {
                GameObject vfx = Instantiate(deathVfxPrefab, transform.position + Vector3.up * 1f, Quaternion.identity);
                Destroy(vfx, 4.0f);
            }

            // Temporarily hide renderers & colliders
            SetMonsterVisible(false);
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnTime);
            currentHealth = maxHealth;
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            flinchOffset = Vector3.zero;
            isDead = false;
            SetMonsterVisible(true);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void SetMonsterVisible(bool visible)
        {
            foreach (var r in modelRenderers)
            {
                if (r != null) r.enabled = visible;
            }
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = visible;
        }
    }
}
