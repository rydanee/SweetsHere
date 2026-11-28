using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MainMenu
{
    public class CRTBootUp : MonoBehaviour
    {
        [SerializeField] private RawImage tvScreenOverlay;
        [SerializeField] private float bootDuration = 1.1f;
        [SerializeField] private float delayBeforeStart = 0.1f;

        private Material tvMaterial;
        private Texture2D screenTexture;

        private static readonly int ShutdownID = Shader.PropertyToID("_Shutdown");

        private void Start()
        {
            if (tvScreenOverlay != null)
            {
                tvMaterial = Instantiate(tvScreenOverlay.material);
                tvScreenOverlay.material = tvMaterial;

                tvMaterial.SetFloat(ShutdownID, 1f);
                tvScreenOverlay.color = Color.black;
                tvScreenOverlay.gameObject.SetActive(true);

                StartCoroutine(TurnOnTV());
            }
        }

        private IEnumerator TurnOnTV()
        {
            yield return new WaitForSecondsRealtime(delayBeforeStart);

            tvScreenOverlay.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();

            screenTexture = ScreenCapture.CaptureScreenshotAsTexture();
            tvScreenOverlay.texture = screenTexture;
            tvScreenOverlay.color = Color.white;

            tvMaterial.SetFloat(ShutdownID, 1f);
            tvScreenOverlay.gameObject.SetActive(true);

            Material activeMat = tvScreenOverlay.materialForRendering;
            float elapsed = 0f;

            while (elapsed < bootDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(elapsed / bootDuration);
                float reverseProgress = 1f - Mathf.SmoothStep(0f, 1f, progress);

                activeMat.SetFloat(ShutdownID, reverseProgress);
                tvMaterial.SetFloat(ShutdownID, reverseProgress);

                yield return null;
            }

            activeMat.SetFloat(ShutdownID, 0f);
            tvMaterial.SetFloat(ShutdownID, 0f);
            tvScreenOverlay.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (tvMaterial != null) Destroy(tvMaterial);
            if (screenTexture != null) Destroy(screenTexture);
        }
    }
}