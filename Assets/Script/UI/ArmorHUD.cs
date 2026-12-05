using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gamitech.Player;

namespace Gamitech.UI
{
    /// <summary>
    /// Menampilkan sisa Armor di UI pojok kanan atas (ikon perisai, angka, dan status bobot).
    /// Jika slot UI belum diisi di Inspector, otomatis membuat HUD bawaan saat Play.
    /// </summary>
    public class ArmorHUD : MonoBehaviour
    {
        [Header("Referensi Player")]
        [SerializeField] private PlayerArmor playerArmor;

        [Header("Tampilan Ikon Perisai (Isi 4 Image UI, Opsional)")]
        [SerializeField] private Image[] shieldIcons;
        [SerializeField] private Color activeIconColor = new Color(0.2f, 0.85f, 1f, 1f);
        [SerializeField] private Color brokenIconColor = new Color(0.25f, 0.25f, 0.25f, 0.35f);

        [Header("Tampilan Teks (Opsional)")]
        [SerializeField] private TMP_Text armorText;
        [SerializeField] private TMP_Text weightStatusText;
        [SerializeField] private TMP_FontAsset customFont;

        [Header("Fallback HUD Otomatis")]
        [SerializeField] private bool autoCreateFallbackHUD = true;

        private void Awake()
        {
            if (playerArmor == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    playerArmor = playerObj.GetComponent<PlayerArmor>();
                }
            }

            if (autoCreateFallbackHUD && !HasManualUIReferences())
            {
                CreateDefaultTopRightHUD();
            }
        }

        private void OnEnable()
        {
            if (playerArmor != null)
            {
                playerArmor.ArmorUpdated += UpdateHUD;
            }
        }

        private void Start()
        {
            if (playerArmor != null)
            {
                UpdateHUD(playerArmor.CurrentArmor, playerArmor.MaxArmor);
            }
        }

        private void OnDisable()
        {
            if (playerArmor != null)
            {
                playerArmor.ArmorUpdated -= UpdateHUD;
            }
        }

        public void UpdateHUD(int currentArmor, int maxArmor)
        {
            if (shieldIcons != null)
            {
                for (int i = 0; i < shieldIcons.Length; i++)
                {
                    if (shieldIcons[i] != null)
                    {
                        shieldIcons[i].color = i < currentArmor ? activeIconColor : brokenIconColor;
                    }
                }
            }

            if (armorText != null)
            {
                armorText.text = $"ARMOR: {currentArmor} / {maxArmor}";
            }

            if (weightStatusText != null)
            {
                weightStatusText.text = GetWeightLabel(currentArmor);
                weightStatusText.color = currentArmor <= 0
                    ? new Color(1f, 0.32f, 0.32f, 1f)
                    : Color.white;
            }
        }

        private bool HasManualUIReferences()
        {
            return (shieldIcons != null && shieldIcons.Length > 0)
                || armorText != null
                || weightStatusText != null;
        }

        private void CreateDefaultTopRightHUD()
        {
            GameObject canvasObj = new GameObject("ArmorHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Panel pojok kanan atas
            GameObject panelObj = new GameObject("ArmorPanel");
            panelObj.transform.SetParent(canvasObj.transform, false);
            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.08f, 0.1f, 0.14f, 0.78f);

            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 1f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-28f, -24f);
            panelRect.sizeDelta = new Vector2(310f, 128f);

            // 4 kotak perisai
            int iconCount = playerArmor != null ? Mathf.Max(1, playerArmor.MaxArmor) : 4;
            shieldIcons = new Image[iconCount];

            for (int i = 0; i < iconCount; i++)
            {
                GameObject iconObj = new GameObject($"ShieldIcon_{i + 1}");
                iconObj.transform.SetParent(panelObj.transform, false);
                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.color = activeIconColor;

                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 1f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 1f);
                iconRect.anchoredPosition = new Vector2(20f + (i * 68f), -18f);
                iconRect.sizeDelta = new Vector2(54f, 32f);

                shieldIcons[i] = iconImg;
            }

            // Teks angka armor
            armorText = CreateHUDText(panelObj.transform, "ArmorText", new Vector2(20f, -60f), new Vector2(270f, 30f), 24, FontStyles.Bold);
            // Teks status bobot
            weightStatusText = CreateHUDText(panelObj.transform, "WeightStatusText", new Vector2(20f, -90f), new Vector2(270f, 26f), 19, FontStyles.Normal);
        }

        private TMP_Text CreateHUDText(Transform parent, string objectName, Vector2 anchoredPos, Vector2 size, float fontSize, FontStyles style)
        {
            GameObject textObj = new GameObject(objectName);
            textObj.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            if (customFont != null)
            {
                tmp.font = customFont;
            }
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = Color.white;

            RectTransform rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            return tmp;
        }

        private static string GetWeightLabel(int currentArmor)
        {
            return currentArmor switch
            {
                >= 4 => "BOBOT: SANGAT BERAT",
                3 => "BOBOT: BERAT",
                2 => "BOBOT: SEDANG",
                1 => "BOBOT: RINGAN",
                _ => "LINCAH (1 HIT MATI!)"
            };
        }
    }
}
