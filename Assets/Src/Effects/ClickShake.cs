using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Effects
{
    public class ClickShake : MonoBehaviour
    {
        [SerializeField] private float cameraStrength = 0.024f;
        [SerializeField] private float canvasStrength = 0.6f;
        [SerializeField] private float duration = 0.12f;

        private static ClickShake instance;

        private Coroutine shakeRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;

            GameObject host = new GameObject("ClickShake");
            DontDestroyOnLoad(host);
            host.AddComponent<ClickShake>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void Update()
        {
            if (Mouse.current == null) return;
            if (Mouse.current.leftButton.wasPressedThisFrame) Shake();
        }

        private void Shake()
        {
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);

            MouseParallax parallax = FindAnyObjectByType<MouseParallax>();
            if (parallax != null)
            {
                parallax.Shake(cameraStrength, duration);
                shakeRoutine = null;
                return;
            }

            shakeRoutine = StartCoroutine(ShakeCanvasRoutine());
        }

        private IEnumerator ShakeCanvasRoutine()
        {
            List<RectTransform> targets = new List<RectTransform>();
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);

            foreach (Canvas canvas in canvases)
            {
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

                Transform root = canvas.transform;
                for (int i = 0; i < root.childCount; i++)
                {
                    if (root.GetChild(i) is RectTransform rect) targets.Add(rect);
                }
            }

            if (targets.Count == 0)
            {
                shakeRoutine = StartCoroutine(ShakeCameraRoutine());
                yield break;
            }

            Vector2 applied = Vector2.zero;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (canvasStrength * damp);
                Vector2 delta = offset - applied;

                for (int i = 0; i < targets.Count; i++)
                {
                    if (targets[i] == null) continue;
                    targets[i].localPosition += (Vector3)delta;
                }

                applied = offset;
                yield return null;
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] == null) continue;
                targets[i].localPosition -= (Vector3)applied;
            }

            shakeRoutine = null;
        }

        private IEnumerator ShakeCameraRoutine()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                shakeRoutine = null;
                yield break;
            }

            Transform camTransform = cam.transform;
            Vector3 applied = Vector3.zero;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (cameraStrength * damp);
                Vector3 target = new Vector3(offset.x, offset.y, 0f);
                camTransform.localPosition += target - applied;
                applied = target;
                yield return null;
            }

            camTransform.localPosition -= applied;
            shakeRoutine = null;
        }
    }
}
