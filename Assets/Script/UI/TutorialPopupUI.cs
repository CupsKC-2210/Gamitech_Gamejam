using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Gamitech.Player;

namespace Gamitech.UI
{
    [Serializable]
    public struct TutorialSlide
    {
        public Sprite image;
        public string title;
        [TextArea(2, 4)]
        public string description;
    }
    public class TutorialPopupUI : MonoBehaviour
    {
        [Header("Referensi Player & Panel")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private GameObject tutorialPanel;

        [Header("Tampilan Slide")]
        [SerializeField] private Image slideImage;
        [SerializeField] private TMP_Text slideTitleText;
        [SerializeField] private TMP_Text slideDescriptionText;
        [SerializeField] private TMP_Text pageCounterText;
        [SerializeField] private bool hideTextWhenImageAssigned = false;

        [Header("Navigasi & Indikator Titik")]
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextButtonLabel;
        [SerializeField] private Image[] dotIndicators;
        [SerializeField] private Color activeDotColor = new Color(0.2f, 0.85f, 1f, 1f);
        [SerializeField] private Color inactiveDotColor = new Color(0.45f, 0.48f, 0.55f, 0.6f);

        [Header("Pengaturan Awal")]
        [SerializeField] private bool showOnStart = true;
        [SerializeField] private bool showOnlyOncePerSession = false;

        [Header("Isi 5 Slide Tutorial (Masukkan Sprite Tutorial jika sudah ada)")]
        [SerializeField]
        private TutorialSlide[] slides = new TutorialSlide[]
        {
            new TutorialSlide
            {
                title = "KONTROL DASAR",
                description = "Gerak kiri/kanan pakai A / D atau Panah.\nLompat pakai Spasi, W, atau Panah Atas (tahan untuk lompat lebih tinggi)."
            },
            new TutorialSlide
            {
                title = "ARMOR PENUH (4 / 4)",
                description = "Kamu mulai dengan 4 perisai pelindung.\nSemakin banyak perisai, tubuh makin berat sehingga lari pelan dan lompatan pendek."
            },
            new TutorialSlide
            {
                title = "LOSE TO WIN",
                description = "Sentuh duri atau jebakan dengan sengaja untuk melepas perisai.\nMakin sedikit perisai = makin ringan, cepat, dan lompat lebih tinggi!"
            },
            new TutorialSlide
            {
                title = "MUSUH PATROLI",
                description = "Lompat tepat di atas kepala musuh untuk menginjak & menghancurkannya.\nJangan sentuh sisi badan musuh kalau tidak ingin kehilangan perisai!"
            },
            new TutorialSlide
            {
                title = "BAHAYA 0 PERISAI",
                description = "Saat perisai habis (0/4), kelincahanmu maksimal —\ntetapi 1 hit lagi atau jatuh ke jurang langsung GAME OVER!"
            }
        };

        private static bool hasShownThisSession;
        private int currentIndex;
        private bool isTutorialOpen;

        private void Awake()
        {
            if (playerMovement == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    playerMovement = playerObj.GetComponent<PlayerMovement>();
                }
            }
        }

        private void Start()
        {
            bool shouldShow = showOnStart && (!showOnlyOncePerSession || !hasShownThisSession);
            if (shouldShow && slides != null && slides.Length > 0)
            {
                OpenTutorial();
            }
            else if (tutorialPanel != null)
            {
                tutorialPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            // Pastikan Time.timeScale tidak tertinggal 0 jika scene berganti mendadak
            if (isTutorialOpen)
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// Membuka popup tutorial dan mem-pause game.
        /// </summary>
        public void OpenTutorial()
        {
            hasShownThisSession = true;
            isTutorialOpen = true;
            currentIndex = 0;

            Time.timeScale = 0f;
            if (playerMovement != null)
            {
                playerMovement.ResetMovement();
                playerMovement.enabled = false;
            }

            if (tutorialPanel != null)
            {
                tutorialPanel.SetActive(true);
            }

            RefreshSlideUI();
        }

        /// <summary>
        /// Dipanggil Button panah kanan lewat Inspector OnClick().
        /// Jika sudah di slide terakhir, menutup tutorial dan menyalakan game.
        /// </summary>
        public void NextSlide()
        {
            if (slides == null || slides.Length == 0)
            {
                CloseTutorial();
                return;
            }

            if (currentIndex >= slides.Length - 1)
            {
                CloseTutorial();
                return;
            }

            currentIndex++;
            RefreshSlideUI();
        }

        /// <summary>
        /// Dipanggil Button panah kiri lewat Inspector OnClick().
        /// </summary>
        public void PreviousSlide()
        {
            if (currentIndex <= 0) return;

            currentIndex--;
            RefreshSlideUI();
        }

        /// <summary>
        /// Dipanggil tombol Skip/Start atau saat slide terakhir selesai lewat Inspector OnClick().
        /// </summary>
        public void CloseTutorial()
        {
            isTutorialOpen = false;
            Time.timeScale = 1f;

            if (playerMovement != null)
            {
                playerMovement.enabled = true;
            }

            if (tutorialPanel != null)
            {
                tutorialPanel.SetActive(false);
            }
        }

        private void RefreshSlideUI()
        {
            if (slides == null || slides.Length == 0) return;

            currentIndex = Mathf.Clamp(currentIndex, 0, slides.Length - 1);
            TutorialSlide slide = slides[currentIndex];
            bool hasImage = slide.image != null;

            if (slideImage != null)
            {
                slideImage.sprite = slide.image;
                slideImage.color = hasImage ? Color.white : new Color(0.95f, 0.96f, 0.98f, 1f);
            }

            bool showText = !hasImage || !hideTextWhenImageAssigned;
            if (slideTitleText != null)
            {
                slideTitleText.gameObject.SetActive(showText);
                slideTitleText.text = slide.title;
            }

            if (slideDescriptionText != null)
            {
                slideDescriptionText.gameObject.SetActive(showText);
                slideDescriptionText.text = slide.description;
            }

            if (pageCounterText != null)
            {
                pageCounterText.text = $"{currentIndex + 1} / {slides.Length}";
            }

            if (previousButton != null)
            {
                previousButton.interactable = currentIndex > 0;
            }

            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = currentIndex >= slides.Length - 1 ? "GO" : ">";
            }

            if (dotIndicators != null)
            {
                for (int i = 0; i < dotIndicators.Length; i++)
                {
                    if (dotIndicators[i] != null)
                    {
                        dotIndicators[i].gameObject.SetActive(i < slides.Length);
                        dotIndicators[i].color = i == currentIndex ? activeDotColor : inactiveDotColor;
                    }
                }
            }
        }
    }
}
