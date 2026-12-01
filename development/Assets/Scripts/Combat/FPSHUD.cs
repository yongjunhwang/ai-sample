using UnityEngine;

namespace Tartarus.Combat
{
    public class FPSHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FPSWeaponView weaponView;
        [SerializeField] private TargetMonster targetMonster;
        [SerializeField] private FPSController fpsController;

        [Header("Colors")]
        [SerializeField] private Color cyanNeon = new Color(0.15f, 0.85f, 1f, 1f);
        [SerializeField] private Color redWarning = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private Color darkBg = new Color(0.02f, 0.05f, 0.1f, 0.75f);

        private Texture2D whiteTex;
        private GUIStyle headerStyle;
        private GUIStyle ammoStyle;
        private GUIStyle promptStyle;
        private float hitmarkerAlpha = 0f;

        private void Awake()
        {
            if (weaponView == null) weaponView = FindObjectOfType<FPSWeaponView>();
            if (targetMonster == null) targetMonster = FindObjectOfType<TargetMonster>();
            if (fpsController == null) fpsController = FindObjectOfType<FPSController>();

            whiteTex = new Texture2D(1, 1);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }

        private void Update()
        {
            if (hitmarkerAlpha > 0f)
            {
                hitmarkerAlpha -= Time.deltaTime * 3.0f;
            }
        }

        public void TriggerHitmarker()
        {
            hitmarkerAlpha = 1.0f;
        }

        private void OnGUI()
        {
            InitStyles();

            DrawCrosshair();
            DrawHitmarker();
            DrawAmmoWidget();
            DrawMonsterHealthWidget();
            DrawControlsGuide();
        }

        private void InitStyles()
        {
            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }
            if (ammoStyle == null)
            {
                ammoStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 28,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.LowerRight
                };
            }
            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.LowerLeft
                };
            }
        }

        private void DrawCrosshair()
        {
            if (weaponView != null && weaponView.IsAiming) return; // Hide hip crosshair when aiming down sights

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float size = 10f;
            float thickness = 2f;
            float gap = 5f;

            GUI.color = cyanNeon;
            // Left
            GUI.DrawTexture(new Rect(centerX - gap - size, centerY - thickness * 0.5f, size, thickness), whiteTex);
            // Right
            GUI.DrawTexture(new Rect(centerX + gap, centerY - thickness * 0.5f, size, thickness), whiteTex);
            // Top
            GUI.DrawTexture(new Rect(centerX - thickness * 0.5f, centerY - gap - size, thickness, size), whiteTex);
            // Bottom
            GUI.DrawTexture(new Rect(centerX - thickness * 0.5f, centerY + gap, thickness, size), whiteTex);
            // Center dot
            GUI.DrawTexture(new Rect(centerX - 1f, centerY - 1f, 2f, 2f), whiteTex);
        }

        private void DrawHitmarker()
        {
            if (hitmarkerAlpha <= 0f) return;

            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float length = 8f;
            float thickness = 2f;
            float gap = 4f;

            Color hitColor = redWarning;
            hitColor.a = hitmarkerAlpha;
            GUI.color = hitColor;

            // X-shape hitmarker
            DrawLine(new Vector2(centerX - gap - length, centerY - gap - length), new Vector2(centerX - gap, centerY - gap), thickness);
            DrawLine(new Vector2(centerX + gap, centerY - gap), new Vector2(centerX + gap + length, centerY - gap - length), thickness);
            DrawLine(new Vector2(centerX - gap - length, centerY + gap + length), new Vector2(centerX - gap, centerY + gap), thickness);
            DrawLine(new Vector2(centerX + gap, centerY + gap), new Vector2(centerX + gap + length, centerY + gap + length), thickness);
        }

        private void DrawLine(Vector2 pointA, Vector2 pointB, float width)
        {
            Matrix4x4 matrix = GUI.matrix;
            float angle = Vector2.Angle(pointB - pointA, Vector2.right);
            if (pointA.y > pointB.y) angle = -angle;

            GUIUtility.RotateAroundPivot(angle, pointA);
            GUI.DrawTexture(new Rect(pointA.x, pointA.y, (pointB - pointA).magnitude, width), whiteTex);
            GUI.matrix = matrix;
        }

        private void DrawAmmoWidget()
        {
            if (weaponView == null) return;

            float w = 220f;
            float h = 75f;
            float x = Screen.width - w - 30f;
            float y = Screen.height - h - 30f;

            // Background box
            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);

            // Border line
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);
            GUI.DrawTexture(new Rect(x, y + h - 2f, w, 2f), whiteTex);

            // Weapon name
            headerStyle.normal.textColor = cyanNeon;
            headerStyle.alignment = TextAnchor.UpperLeft;
            GUI.Label(new Rect(x + 12f, y + 8f, 180f, 20f), "WEP: ARC-42 VALKYRIE", headerStyle);

            // Ammo counter
            ammoStyle.normal.textColor = weaponView.CurrentAmmo <= 5 ? redWarning : cyanNeon;
            string ammoText = weaponView.IsReloading ? "RELOADING..." : $"{weaponView.CurrentAmmo:D2} / {weaponView.ReserveAmmo}";
            GUI.Label(new Rect(x + 12f, y + 25f, w - 24f, 40f), ammoText, ammoStyle);
        }

        private void DrawMonsterHealthWidget()
        {
            if (targetMonster == null) return;

            float barWidth = 360f;
            float barHeight = 22f;
            float x = (Screen.width - barWidth) * 0.5f;
            float y = 30f;

            // Background
            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x - 5f, y - 5f, barWidth + 10f, barHeight + 30f), whiteTex);

            // Border
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x - 5f, y - 5f, barWidth + 10f, 2f), whiteTex);

            // Monster Label
            headerStyle.normal.textColor = cyanNeon;
            headerStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(x, y - 2f, barWidth, 18f), $"TARGET: {targetMonster.MonsterName}", headerStyle);

            // Health Bar Background
            GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            GUI.DrawTexture(new Rect(x, y + 18f, barWidth, barHeight), whiteTex);

            // Health Bar Fill
            float hpRatio = Mathf.Clamp01(targetMonster.CurrentHealth / targetMonster.MaxHealth);
            GUI.color = hpRatio > 0.3f ? redWarning : new Color(1f, 0.1f, 0.1f, 1f);
            GUI.DrawTexture(new Rect(x, y + 18f, barWidth * hpRatio, barHeight), whiteTex);

            // Health text
            headerStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y + 18f, barWidth, barHeight), $"{(int)targetMonster.CurrentHealth} / {(int)targetMonster.MaxHealth}", headerStyle);
        }

        private void DrawControlsGuide()
        {
            float w = 310f;
            float h = 95f;
            float x = 30f;
            float y = Screen.height - h - 30f;

            GUI.color = darkBg;
            GUI.DrawTexture(new Rect(x, y, w, h), whiteTex);
            GUI.color = cyanNeon;
            GUI.DrawTexture(new Rect(x, y, w, 2f), whiteTex);

            string stance = "STAND";
            if (fpsController != null)
            {
                if (!fpsController.IsGrounded) stance = "AIR";
                else if (fpsController.IsCrouching) stance = "CROUCH";
                else if (fpsController.IsRunning) stance = "SPRINT";
            }

            promptStyle.normal.textColor = cyanNeon;
            GUI.Label(new Rect(x + 10f, y + 6f, w - 20f, 18f), $"STANCE: {stance}", promptStyle);
            GUI.Label(new Rect(x + 10f, y + 26f, w - 20f, 18f), "[L-CLICK] Fire | [R-CLICK] ADS | [R] Reload", promptStyle);
            GUI.Label(new Rect(x + 10f, y + 46f, w - 20f, 18f), "[WASD] Move | [Shift] Sprint", promptStyle);
            GUI.Label(new Rect(x + 10f, y + 66f, w - 20f, 18f), "[C / Ctrl] Crouch | [Space] Jump", promptStyle);
        }
    }
}
