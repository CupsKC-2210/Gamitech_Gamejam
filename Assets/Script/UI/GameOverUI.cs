using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gamitech.Player;

namespace Gamitech.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [Header("Referensi Player")]
        [SerializeField] private PlayerArmor playerArmor;

        [Header("Komponen UI Game Over")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private RectTransform cardTransform;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text reasonText;

        [Header("Scene Tujuan")]
        [SerializeField] private string mainMenuSceneName = "MainMenuScene";

        [Header("Animasi Pop-In")]
        [SerializeField] private float popDuration = 0.22f;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip gameOverSfx;
        [SerializeField, Range(0f, 1f)] private float gameOverSfxVolume = 0.85f;

        private Coroutine popCoroutine;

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

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (playerArmor != null)
            {
                playerArmor.PlayerDiedWithCause += ShowGameOver;
            }
        }

        private void OnDisable()
        {
            if (playerArmor != null)
            {
                playerArmor.PlayerDiedWithCause -= ShowGameOver;
            }
        }

        /// <summary>
        /// Menampilkan panel Game Over dengan pesan sesuai penyebab kematian.
        /// </summary>
        public void ShowGameOver(PlayerArmor.DeathCause cause)
        {
            if (titleText != null)
            {
                titleText.text = "GAME OVER";
            }

            if (reasonText != null)
            {
                reasonText.text = GetDeathMessage(cause);
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            AudioChannelVolume.PlaySfx2D(gameOverSfx, gameOverSfxVolume);

            if (cardTransform != null && gameObject.activeInHierarchy)
            {
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                }

                popCoroutine = StartCoroutine(PopInCardRoutine());
            }
        }

        /// <summary>
        /// Dipanggil oleh tombol RESTART lewat Inspector Button > OnClick().
        /// </summary>
        public void RestartGame()
        {
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.name);
        }

        /// <summary>
        /// Dipanggil oleh tombol MAIN MENU lewat Inspector Button > OnClick().
        /// </summary>
        public void BackToMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Debug.LogWarning($"Scene '{mainMenuSceneName}' belum terdaftar di Build Settings / Scene List.");
            }
        }

        private IEnumerator PopInCardRoutine()
        {
            float elapsed = 0f;
            Vector3 startScale = new Vector3(0.82f, 0.82f, 1f);
            cardTransform.localScale = startScale;

            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                cardTransform.localScale = Vector3.Lerp(startScale, Vector3.one, eased);
                yield return null;
            }

            cardTransform.localScale = Vector3.one;
            popCoroutine = null;
        }

        private static string GetDeathMessage(PlayerArmor.DeathCause cause)
        {
            return cause switch
            {
                PlayerArmor.DeathCause.Pitfall => "Swallowed by the abyss...",
                PlayerArmor.DeathCause.Enemy => "Defeated with zero armor!",
                _ => "No armor left! One hit is fatal."
            };
        }
    }
}
