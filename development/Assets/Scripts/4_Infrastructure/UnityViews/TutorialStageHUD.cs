using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tartarus.Application.Ports;
using Tartarus.Combat;

namespace Tartarus.Infrastructure.UnityViews
{
    /// <summary>
    /// Cybernetic HUD implementing IHUDViewPort & IAudioPort for the 4-zone tutorial progression stage.
    /// </summary>
    public class TutorialStageHUD : MonoBehaviour, IHUDViewPort, IAudioPort
    {
        [Header("Scene References")]
        [SerializeField] private FPSWeaponView weaponView;
        [SerializeField] private FPSController fpsController;
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip hitConfirmClip;
        [SerializeField] private AudioClip gateOpenClip;

        [Header("Colors")]
        [SerializeField] private Color cyanNeon = new Color(0.15f, 0.88f, 1f, 1f);
        [SerializeField] private Color emeraldHp = new Color(0.18f, 0.92f, 0.55f, 1f);
        [SerializeField] private Color redWarning = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color goldCrit = new Color(1f, 0.82f, 0.2f, 1f);
        [SerializeField] private Color darkBg = new Color(0.02f, 0.05f, 0.1f, 0.78f);

        private Texture2D whiteTex;
        private GUIStyle headerStyle;
        private GUIStyle ammoStyle;
        private GUIStyle promptStyle;
        private GUIStyle bannerTitleStyle;
        private GUIStyle bannerSubStyle;
        private GUIStyle enemyTagStyle;
        private GUIStyle damageNumStyle;

        private struct DamagePopup
        {
            public Vector3 WorldPos;
            public float Amount;
            public bool IsCritical;
            public float Age;
            public float Lifetime;
            public float DriftX;
        }

        private readonly List<EnemyCombatAI> trackedEnemies = new List<EnemyCombatAI>();
        private readonly List<DamagePopup> damagePopups = new List<DamagePopup>();
        private Camera cachedMainCam;

        // Bound HUD state
        private string zoneTitle = "ZONE 1";
        private string objectiveText = "전방으로 이동하세요";
        private int remainingEnemies;
        private int totalEnemies;
        private float playerHp = 100f;
        private float playerMaxHp = 100f;
        private bool showBossBar;
        private string bossName = string.Empty;
        private float bossHp;
        private float bossMaxHp = 1f;
        private int bossPhase = 1;

        private float hitmarkerAlpha;
        private bool hitmarkerCritical;
        private string bannerTitle = string.Empty;
        private string bannerSub = string.Empty;
        private float bannerTimer;
        private bool missionEnded;
        private bool missionVictory;

        private void Awake()
        {
            if (weaponView == null) weaponView = FindObjectOfType<FPSWeaponView>();
            if (fpsController == null) fpsController = FindObjectOfType<FPSController>();
            if (uiAudioSource == null) uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null)
            {
                uiAudioSource = gameObject.AddComponent<AudioSource>();
                uiAudioSource.playOnAwake = false;
                uiAudioSource.spatialBlend = 0f;
            }

            whiteTex = new Texture2D(1, 1);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }

        private void Update()
        {
            if (hitmarkerAlpha > 0f) hitmarkerAlpha = Mathf.Max(0f, hitmarkerAlpha - Time.deltaTime * 3.5f);
            if (bannerTimer > 0f) bannerTimer = Mathf.Max(0f, bannerTimer - Time.deltaTime);

            for (int i = damagePopups.Count - 1; i >= 0; i--)
            {
                DamagePopup p = damagePopups[i];
                p.Age += Time.deltaTime;
                p.WorldPos += Vector3.up * (Time.deltaTime * 0.85f);
                if (p.Age >= p.Lifetime)
                {
                    damagePopups.RemoveAt(i);
                }
                else
                {
                    damagePopups[i] = p;
                }
            }

            if (missionEnded && Input.GetKeyDown(KeyCode.F5))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void RegisterEnemies(List<EnemyCombatAI> enemies)
        {
            trackedEnemies.Clear();
            if (enemies != null) trackedEnemies.AddRange(enemies);
        }

        public void SpawnDamagePopup(Vector3 worldPos, float damage, bool isCritical)
        {
            damagePopups.Add(new DamagePopup
            {
                WorldPos = worldPos,
                Amount = damage,
                IsCritical = isCritical,
                Age = 0f,
                Lifetime = isCritical ? 0.72f : 0.55f,
                DriftX = Random.Range(-18f, 18f)
            });
        }

        public void SetObjective(string title, string objective, int remaining, int total)
        {
            zoneTitle = title;
            objectiveText = objective;
            remainingEnemies = remaining;
            totalEnemies = total;
        }

        public void SetPlayerHealth(float current, float max)
        {
            playerHp = current;
            playerMaxHp = Mathf.Max(1f, max);
        }

        public void SetBossHealth(bool visible, string name, float current, float max, int phase)
        {
            showBossBar = visible;
            bossName = name;
            bossHp = current;
            bossMaxHp = Mathf.Max(1f, max);
            bossPhase = phase;
        }

        public void ShowHitmarker(bool isCritical)
        {
            hitmarkerAlpha = 1f;
            hitmarkerCritical = isCritical;
        }

        public void ShowBanner(string title, string subtitle, float durationSeconds)
        {
            bannerTitle = title;
            bannerSub = subtitle;
            bannerTimer = durationSeconds;
        }

        public void ShowMissionResult(bool victory)
        {
            missionEnded = true;
            missionVictory = victory;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void PlayHitConfirm(bool isCritical)
        {
            if (uiAudioSource != null && hitConfirmClip != null)
            {
                uiAudioSource.pitch = isCritical ? 1.45f : 1.05f;
                uiAudioSource.PlayOneShot(hitConfirmClip, 0.55f);
            }
        }

        public void PlayGateOpen()
        {
            if (uiAudioSource != null && gateOpenClip != null)
            {
                uiAudioSource.pitch = 0.72f;
                uiAudioSource.PlayOneShot(gateOpenClip, 0.85f);
            }
        }

        public void PlayBossPhaseChange()
        {
            if (uiAudioSource != null && gateOpenClip != null)
            {
                uiAudioSource.pitch = 0.55f;
                uiAudioSource.PlayOneShot(gateOpenClip, 1.0f);
            }
        }

        public void PlayMissionClear()
        {
            if (uiAudioSource != null && hitConfirmClip != null)
            {
                uiAudioSource.pitch = 1.25f;
                uiAudioSource.PlayOneShot(hitConfirmClip, 0.85f);
            }
        }

        private void OnGUI()
        {
            InitStyles();
            DrawEnemyWorldHealthBars();
            DrawDamagePopups();
            DrawCrosshair();
            DrawHitmarker();
            DrawObjectiveWidget();
            DrawBossHealthWidget();
            DrawBannerOverlay();
            DrawPlayerAndControlsWidget();
            DrawAmmoWidget();
            if (missionEnded) DrawMissionResultOverlay();
        }

        private void InitStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            }
            if (ammoStyle == null)
            {
                ammoStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
            }
            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft };
            }
            if (bannerTitleStyle == null)
            {
                bannerTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            if (bannerSubStyle == null)
            {
                bannerSubStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter };
            }
            if (enemyTagStyle == null)
            {
                enemyTagStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            if (damageNumStyle == null)
            {
                damageNumStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
        }

        private Camera GetMainCam()
        {
            if (cachedMainCam == null) cachedMainCam = Camera.main;
            return cachedMainCam;
        }

        private void DrawEnemyWorldHealthBars()
        {
            if (missionEnded || trackedEnemies.Count == 0) return;
            Camera cam = GetMainCam();
            if (cam == null) return;

            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                EnemyCombatAI enemy = trackedEnemies[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.IsBoss || enemy.IsDead) continue;

                // Show sleek overhead HP bar once enemy has taken damage (keeps unengaged map clean)
                if (enemy.HealthRatio >= 0.999f && (Time.time - enemy.LastDamagedTime) > 5f) continue;

                Vector3 worldAnchor = enemy.GetHealthBarWorldPos();
                Vector3 sp = cam.WorldToScreenPoint(worldAnchor);
                if (sp.z <= 0.5f || sp.z > 42f) continue;

                float sx = sp.x;
                float sy = Screen.height - sp.y;
                float barW = Mathf.Clamp(86f - sp.z * 1.1f, 48f, 84f);
                float barH = 6f;
                float bx = sx - barW * 0.5f;
                float by = sy - barH * 0.5f;

                // Subtle backdrop & border
                GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.80f);
                GUI.DrawTexture(new Rect(bx - 2f, by - 2f, barW + 4f, barH + 4f), whiteTex);

                // Smooth white damage-drain trail
                GUI.color = new Color(1f, 0.92f, 0.85f, 0.9f);
                GUI.DrawTexture(new Rect(bx, by, barW * enemy.TrailHealthRatio, barH), whiteTex);

                // Current HP bar
                GUI.color = new Color(0.95f, 0.24f, 0.20f, 0.98f);
                GUI.DrawTexture(new Rect(bx, by, barW * enemy.HealthRatio, barH), whiteTex);

                // Tiny enemy label
                enemyTagStyle.normal.textColor = new Color(0.95f, 0.95f, 0.98f, 0.88f);
                GUI.Label(new Rect(bx - 24f, by - 16f, barW + 48f, 15f), enemy.EnemyName, enemyTagStyle);
            }
            GUI.color = Color.white;
        }

        private void DrawDamagePopups()
        {
            if (missionEnded || damagePopups.Count == 0) return;
            Camera cam = GetMainCam();
            if (cam == null) return;

            for (int i = 0; i < damagePopups.Count; i++)
            {
                DamagePopup p = damagePopups[i];
                Vector3 sp = cam.WorldToScreenPoint(p.WorldPos);
                if (sp.z <= 0.2f) continue;

                float u = Mathf.Clamp01(p.Age / Mathf.Max(0.01f, p.Lifetime));
                float alpha = 1f - u * u;
                float sx = sp.x + p.DriftX * u;
                float sy = (Screen.height - sp.y) - 18f * u;

                string text = p.IsCritical ? $"CRIT -{Mathf.RoundToInt(p.Amount)}" : $"-{Mathf.RoundToInt(p.Amount)}";
                damageNumStyle.fontSize = p.IsCritical ? 18 : 14;

                // Crisp 1px shadow
                damageNumStyle.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.85f);
                GUI.Label(new Rect(sx - 44f + 1f, sy - 11f + 1f, 90f, 24f), text, damageNumStyle);

                Color fg = p.IsCritical ? goldCrit : Color.white;
                fg.a = alpha;
                damageNumStyle.normal.textColor = fg;
                GUI.Label(new Rect(sx - 44f, sy - 11f, 90f, 24f), text, damageNumStyle);
            }
            GUI.color = Color.white;
        }

        private void DrawCrosshair()
        {
            if (missionEnded) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            // During ADS, show a crisp 3px holo center dot inside the iron sight for zero-parallax aiming
            if (weaponView != null && weaponView.IsAiming)
            {
                GUI.color = new Color(1f, 0.25f, 0.2f, 0.92f);
                GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), whiteTex);
                return;
            }

            float size = 10f;
            float thick = 2f;
            float gap = 5f;

            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(cx - gap - size, cy - thick * 0.5f, size, thick), whiteTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - thick * 0.5f, size, thick), whiteTex);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gap - size, thick, size), whiteTex);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gap, thick, size), whiteTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - 1f, 2f, 2f), whiteTex);
        }

        private void DrawHitmarker()
        {
            if (hitmarkerAlpha <= 0f) return;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float len = hitmarkerCritical ? 11f : 8f;
            float gap = 4f;

            Color c = hitmarkerCritical ? goldCrit : redWarning;
            c.a = hitmarkerAlpha;
            GUI.color = c;
            DrawLine(new Vector2(cx - gap - len, cy - gap - len), new Vector2(cx - gap, cy - gap), 2f);
            DrawLine(new Vector2(cx + gap, cy - gap), new Vector2(cx + gap + len, cy - gap - len), 2f);
            DrawLine(new Vector2(cx - gap - len, cy + gap + len), new Vector2(cx - gap, cy + gap), 2f);
            DrawLine(new Vector2(cx + gap, cy + gap), new Vector2(cx + gap + len, cy + gap + len), 2f);
        }

        private void DrawLine(Vector2 a, Vector2 b, float width)
        {
            Matrix4x4 m = GUI.matrix;
            float angle = Vector2.Angle(b - a, Vector2.right);
            if (a.y > b.y) angle = -angle;
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.DrawTexture(new Rect(a.x, a.y, (b - a).magnitude, width), whiteTex);
            GUI.matrix = m;
        }

        private void DrawObjectiveWidget()
        {
            float w = 340f;
            float h = 68f;
            float x = 24f;
            float y = 24f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);

            headerStyle.normal.textColor = cyanNeon;
            headerStyle.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(x + 12f, y + 8f, w - 24f, 20f), zoneTitle, headerStyle);

            promptStyle.normal.textColor = Color.white;
            string progress = totalEnemies > 0 ? $" ({totalEnemies - remainingEnemies}/{totalEnemies} 처치)" : "";
            GUI.Label(new Rect(x + 12f, y + 32f, w - 24f, 24f), objectiveText + progress, promptStyle);
        }

        private void DrawBossHealthWidget()
        {
            if (!showBossBar) return;

            float barW = 420f;
            float barH = 22f;
            float x = (Screen.width - barW) * 0.5f;
            float y = 26f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x - 8f, y - 6f, barW + 16f, barH + 34f), whiteTex);
            GUI.color = bossPhase >= 2 ? goldCrit : redWarning;
            GUI.DrawTexture(new Rect(x - 8f, y - 6f, barW + 16f, 2f), whiteTex);

            headerStyle.normal.textColor = bossPhase >= 2 ? goldCrit : redWarning;
            headerStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x, y - 2f, barW, 20f), $"BOSS: {bossName}  [PHASE {bossPhase}]", headerStyle);

            GUI.color = new Color(0.18f, 0.18f, 0.2f, 0.9f);
            GUI.DrawTexture(new Rect(x, y + 20f, barW, barH), whiteTex);

            float ratio = Mathf.Clamp01(bossHp / bossMaxHp);
            GUI.color = bossPhase >= 2 ? new Color(1f, 0.45f, 0.1f, 1f) : redWarning;
            GUI.DrawTexture(new Rect(x, y + 20f, barW * ratio, barH), whiteTex);

            headerStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y + 20f, barW, barH), $"{Mathf.CeilToInt(bossHp)} / {Mathf.CeilToInt(bossMaxHp)}", headerStyle);
        }

        private void DrawBannerOverlay()
        {
            if (bannerTimer <= 0f || missionEnded) return;

            float w = 480f;
            float h = 76f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.22f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);
            GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), whiteTex);

            bannerTitleStyle.normal.textColor = cyanNeon;
            GUI.Label(new Rect(x, y + 8f, w, 34f), bannerTitle, bannerTitleStyle);
            bannerSubStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y + 42f, w, 24f), bannerSub, bannerSubStyle);
        }

        private void DrawPlayerAndControlsWidget()
        {
            float w = 315f;
            float h = 122f;
            float x = 24f;
            float y = Screen.height - h - 24f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);

            // Player HP bar
            float hpRatio = Mathf.Clamp01(playerHp / playerMaxHp);
            GUI.color = new Color(0.15f, 0.2f, 0.22f, 0.9f);
            GUI.DrawTexture(new Rect(x + 12f, y + 12f, w - 24f, 16f), whiteTex);
            GUI.color = hpRatio > 0.3f ? emeraldHp : redWarning;
            GUI.DrawTexture(new Rect(x + 12f, y + 12f, (w - 24f) * hpRatio, 16f), whiteTex);

            promptStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x + 16f, y + 10f, w - 32f, 20f), $"VITALITY: {Mathf.CeilToInt(playerHp)} / {Mathf.CeilToInt(playerMaxHp)}", promptStyle);

            string stance = "STAND";
            if (fpsController != null)
            {
                if (!fpsController.IsGrounded) stance = "AIR";
                else if (fpsController.IsCrouching) stance = "CROUCH";
                else if (fpsController.IsRunning) stance = "SPRINT";
            }

            promptStyle.normal.textColor = cyanNeon;
            GUI.Label(new Rect(x + 12f, y + 36f, w - 24f, 18f), $"STANCE: {stance}", promptStyle);
            GUI.Label(new Rect(x + 12f, y + 56f, w - 24f, 18f), "[L-CLICK] Fire | [R-CLICK] ADS | [R] Reload", promptStyle);
            GUI.Label(new Rect(x + 12f, y + 76f, w - 24f, 18f), "[1-4 / Wheel] Switch Gun | [Shift] Sprint", promptStyle);
            GUI.Label(new Rect(x + 12f, y + 96f, w - 24f, 18f), "[C / Ctrl] Crouch | [Space] Jump", promptStyle);
        }

        private void DrawAmmoWidget()
        {
            if (weaponView == null) return;

            float w = 230f;
            float h = 76f;
            float x = Screen.width - w - 24f;
            float y = Screen.height - h - 24f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);
            GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), whiteTex);

            headerStyle.normal.textColor = cyanNeon;
            headerStyle.alignment = TextAnchor.UpperLeft;
            GUI.Label(new Rect(x + 12f, y + 8f, 210f, 20f), $"WEP: {weaponView.WeaponDisplayName}", headerStyle);

            ammoStyle.normal.textColor = weaponView.CurrentAmmo <= 5 ? redWarning : cyanNeon;
            string ammoText = weaponView.IsReloading ? "RELOADING..." : $"{weaponView.CurrentAmmo:D2} / {weaponView.ReserveAmmo}";
            GUI.Label(new Rect(x + 12f, y + 26f, w - 24f, 40f), ammoText, ammoStyle);
        }

        private void DrawMissionResultOverlay()
        {
            float w = 460f;
            float h = 130f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.92f);
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            Color accent = missionVictory ? emeraldHp : redWarning;
            GUI.color = accent;
            GUI.DrawTexture(new Rect(x, y, w, 3f), whiteTex);
            GUI.DrawTexture(new Rect(x, y + h - 3f, w, 3f), whiteTex);

            bannerTitleStyle.normal.textColor = accent;
            GUI.Label(new Rect(x, y + 20f, w, 40f), missionVictory ? "MISSION ACCOMPLISHED" : "AGENT DOWN", bannerTitleStyle);
            bannerSubStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y + 66f, w, 30f), missionVictory ? "SEC-04 튜토리얼 및 보스 토벌 완료! ([F5] 재시작)" : "전투 불능 상태입니다. ([F5] 재시작)", bannerSubStyle);
        }
    }
}
