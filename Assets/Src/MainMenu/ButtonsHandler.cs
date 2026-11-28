using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace MainMenu
{
    public class ButtonsHandler : MonoBehaviour
    {
        [SerializeField] private float startY = -496f;
        [SerializeField] private float endY = 0f;
        [SerializeField] private float duration = 1.0f;
        [SerializeField] private Image settings;

        [SerializeField] private RawImage tvScreenOverlay;
        [SerializeField] private float shutdownDuration = 1.1f;
        [SerializeField] private int playSceneIndex = 1;

        private Material tvMaterial;
        private Texture2D screenTexture;
        private bool isTransitioning = false;

        private static readonly int ShutdownID = Shader.PropertyToID("_Shutdown");

        private void Start()
        {
            if (tvScreenOverlay != null)
            {
                tvMaterial = Instantiate(tvScreenOverlay.material);
                tvScreenOverlay.material = tvMaterial;

                tvMaterial.SetFloat(ShutdownID, 0f);
                tvScreenOverlay.gameObject.SetActive(false);
            }
        }

        private IEnumerator TurnOffTV()
        {
            if (tvScreenOverlay == null || tvMaterial == null)
                yield break;

            yield return new WaitForEndOfFrame();

            screenTexture = ScreenCapture.CaptureScreenshotAsTexture();
            tvScreenOverlay.texture = screenTexture;

            tvMaterial.SetFloat(ShutdownID, 0f);
            tvScreenOverlay.gameObject.SetActive(true);

            float elapsed = 0f;

            while (elapsed < shutdownDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(elapsed / shutdownDuration);
                float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

                tvMaterial.SetFloat(ShutdownID, smoothProgress);

                yield return null;
            }

            tvMaterial.SetFloat(ShutdownID, 1f);
        }

        private IEnumerator ShowSettingsCoroutine()
        {
            settings.rectTransform.anchoredPosition = new Vector2(0, startY);

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(elapsed / duration);
                float t = progress * progress;

                float newY = Mathf.Lerp(startY, endY, t);

                settings.rectTransform.anchoredPosition = new Vector2(0f, newY);

                yield return null;
            }

            settings.rectTransform.anchoredPosition = new Vector2(0f, endY);
        }

        public void OnPlayButtonPressed()
        {
            if (isTransitioning) return;

            StartCoroutine(PlayCoroutine());
        }

        private IEnumerator PlayCoroutine()
        {
            isTransitioning = true;

            yield return StartCoroutine(TurnOffTV());

            SceneManager.LoadScene(playSceneIndex);
        }

        public void OnSettingsButtonPressed()
        {
            StartCoroutine(ShowSettingsCoroutine());
        }

        public void OnQuitButtonPressed()
        {
            if (isTransitioning) return;

            StartCoroutine(QuitCoroutine());
        }

        private IEnumerator QuitCoroutine()
        {
            isTransitioning = true;

            yield return StartCoroutine(TurnOffTV());

            Application.Quit();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void OnDestroy()
        {
            if (tvMaterial != null)
            {
                Destroy(tvMaterial);
            }

            if (screenTexture != null)
            {
                Destroy(screenTexture);
            }
        }
    }
}