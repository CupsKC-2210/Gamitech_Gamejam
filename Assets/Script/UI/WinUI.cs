using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gamitech.World;

namespace Gamitech.UI
{
    public class WinUI : MonoBehaviour
    {
        [Header("Referensi Goal")]
        [SerializeField] private LevelGoal levelGoal;

        [Header("Komponen UI Win")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private RectTransform cardTransform;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text summaryText;

        [Header("Scene Tujuan")]
        [SerializeField] private string mainMenuSceneName = "MainMenuScene";

        [Header("Animasi Pop-In")]
        [SerializeField] private float popDuration = 0.22f;

        private Coroutine popCoroutine;

        private void Awake()
        {
            if (levelGoal == null)
            {
                levelGoal = FindFirstObjectByType<LevelGoal>();
            }

            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (levelGoal == null)
            {
                levelGoal = FindFirstObjectByType<LevelGoal>();
            }

            if (levelGoal != null)
            {
                levelGoal.GoalReached += ShowWin;
            }
        }

        private void OnDisable()
        {
            if (levelGoal != null)
            {
                levelGoal.GoalReached -= ShowWin;
            }
        }

        public void ShowWin(int remainingArmor, int maxArmor)
        {
            if (titleText != null)
            {
                titleText.text = "STAGE CLEAR!";
            }

            if (summaryText != null)
            {
                summaryText.text = remainingArmor <= 0
                    ? "Mastered Lose to Win with 0 shields left!"
                    : $"Cleared the stage with {remainingArmor}/{maxArmor} shields!";
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            if (cardTransform != null && gameObject.activeInHierarchy)
            {
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                }

                popCoroutine = StartCoroutine(PopInCardRoutine());
            }
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.name);
        }

        public void BackToMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Debug.LogWarning($"Scene '{mainMenuSceneName}' belum terdaftar di Build Settings.");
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
    }
}
