using System;
using System.Collections;
using UnityEngine;
using TMPro;

namespace Dialogues
{
    public class Handler : MonoBehaviour
    {
        [SerializeField] public GameObject dlgPrefab1;
        [SerializeField] public GameObject dlgPrefab2;
        [SerializeField] private Transform dialogueRoot;

        [SerializeField] private float openDur = 0.25f;
        [SerializeField] private float closeDur = 0.16f;
        [SerializeField] private float slideOffset = -0.35f;
        [SerializeField] private float overshoot = 1.70158f;
        [SerializeField] private float charSpawnDur = 0.18f;
        [SerializeField] private float charLift = 0.15f;

        [NonSerialized] public static Handler instance;

        private GameObject currentDialogue;
        private GameObject closingDialogue;
        private Coroutine typingCoroutine;
        private Coroutine animCoroutine;
        private static bool loggedMissingHandler;

        public static bool IsTyping => instance != null && instance.isTyping;
        private bool isTyping = false;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning("Dialogues.Handler: в сцене найден второй обработчик диалогов, лишний будет удалён.", this);
                Destroy(gameObject);
                return;
            }

            instance = this;

            if (dialogueRoot == null) dialogueRoot = transform;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void OnDisable()
        {
            isTyping = false;

            if (closingDialogue != null)
            {
                Destroy(closingDialogue);
                closingDialogue = null;
            }
        }

        public static Coroutine NewDialogue(string text, Color color, float cps, Vector2? position = null)
        {
            if (instance == null)
            {
                if (!loggedMissingHandler)
                {
                    loggedMissingHandler = true;
                    Debug.LogError("Dialogues.Handler: реплика не показана — в сцене нет объекта с компонентом Dialogues.Handler. " +
                                   "Добавьте объект 'Dialogues' с этим компонентом (и назначьте dialogue1prefab / dialogue2prefab).");
                }
                return null;
            }

            if (string.IsNullOrEmpty(text)) return null;

            int type = text.Length < 20 ? 0 : 1;
            return instance.SpawnDialogue(text, color, cps, type, position);
        }

        private Coroutine SpawnDialogue(string text, Color color, float cps, int type = 0, Vector2? position = null)
        {
            Vector2 finalPos = position ?? new Vector2(1f, 3.2f);

            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            typingCoroutine = null;
            animCoroutine = null;

            if (currentDialogue != null) Destroy(currentDialogue);
            currentDialogue = null;

            if (closingDialogue != null)
            {
                Destroy(closingDialogue);
                closingDialogue = null;
            }

            GameObject targetPrefab = type == 1 ? dlgPrefab2 : dlgPrefab1;

            if (targetPrefab == null)
            {
                Debug.LogError($"Dialogues.Handler: префаб диалога не назначен (поле {(type == 1 ? "dialogue2prefab" : "dialogue1prefab")}). " +
                               "Назначьте префабы в инспекторе — временно используется резервный пузырь, чтобы босс продолжал говорить.", this);
                targetPrefab = BuildFallbackBubble(type == 1);
            }
            else
            {
                GameObject probe = targetPrefab;
                if (probe.GetComponentInChildren<TMP_Text>(true) == null)
                {
                    Debug.LogError($"Dialogues.Handler: в префабе '{targetPrefab.name}' нет компонента TMP_Text. " +
                                   "Используется резервный пузырь.", this);
                    targetPrefab = BuildFallbackBubble(type == 1);
                }
            }

            if (dialogueRoot == null) dialogueRoot = transform;

            currentDialogue = Instantiate(targetPrefab, dialogueRoot);
            if (currentDialogue == null)
            {
                Debug.LogError("Dialogues.Handler: не удалось создать объект диалога — использую резервный пузырь.", this);
                currentDialogue = BuildFallbackBubble(type == 1);
                currentDialogue.transform.SetParent(dialogueRoot, false);
            }
            currentDialogue.name = targetPrefab.name + "_runtime";

            CleanupOrphanBubbles();

            Vector3 targetPos = new Vector3(finalPos.x, finalPos.y, 0f);
            Vector3 targetScale = currentDialogue.transform.localScale;

            TMP_Text tmpText = currentDialogue.GetComponentInChildren<TMP_Text>();
            if (tmpText == null)
            {
                Debug.LogError("Dialogues.Handler: в созданном диалоге не найден TMP_Text!", this);
                isTyping = false;
                return null;
            }

            tmpText.text = text;
            tmpText.color = color;
            tmpText.maxVisibleCharacters = 99999;

            Renderer textRenderer = tmpText.GetComponent<Renderer>();
            if (textRenderer != null) textRenderer.enabled = false;

            isTyping = true;
            animCoroutine = StartCoroutine(AnimateOpenAndType(currentDialogue.transform, targetPos, targetScale, tmpText, textRenderer, color, cps));
            return animCoroutine;
        }

        public static void RemoveCurrentDialogue()
        {
            if (instance != null)
            {
                instance.DeleteDialogue();
            }
        }

        private void DeleteDialogue()
        {
            if (currentDialogue == null) return;

            if (typingCoroutine != null)
            {
                isTyping = false;

                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }

            if (animCoroutine != null)
            {
                StopCoroutine(animCoroutine);
                animCoroutine = null;
            }

            GameObject dialogueToClose = currentDialogue;
            currentDialogue = null;
            closingDialogue = dialogueToClose;
            StartCoroutine(AnimateClose(dialogueToClose));
        }

        private void CleanupOrphanBubbles()
        {
            if (dialogueRoot == null) return;

            for (int i = dialogueRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = dialogueRoot.GetChild(i);
                if (child == null || child.gameObject == currentDialogue) continue;
                if (child.name.EndsWith("_runtime")) Destroy(child.gameObject);
            }
        }

        private IEnumerator AnimateOpenAndType(
    Transform target,
    Vector3 targetPos,
    Vector3 targetScale,
    TMP_Text tmpText,
    Renderer textRenderer,
    Color targetColor,
    float cps)
        {
            Vector3 startPos = targetPos + new Vector3(0f, slideOffset, 0f);
            Vector3 startScale = targetScale * 0.6f;

            target.localPosition = startPos;
            target.localScale = startScale;

            float elapsed = 0f;
            while (elapsed < openDur)
            {
                if (target == null) yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / openDur);
                float tMinus1 = t - 1f;
                float back = 1f + (overshoot + 1f) * Mathf.Pow(tMinus1, 3f) + overshoot * Mathf.Pow(tMinus1, 2f);

                target.localScale = Vector3.LerpUnclamped(startScale, targetScale, back);
                target.localPosition = Vector3.LerpUnclamped(startPos, targetPos, back);

                yield return null;
            }

            if (target != null)
            {
                target.localScale = targetScale;
                target.localPosition = targetPos;
            }

            animCoroutine = null;
            typingCoroutine = StartCoroutine(TypewriterRoutine(tmpText, textRenderer, targetColor, cps));
            yield return typingCoroutine;
            isTyping = false;
        }

        private IEnumerator AnimateClose(GameObject dialogueObj)
        {
            if (dialogueObj == null) yield break;

            Transform target = dialogueObj.transform;
            Vector3 startPos = target.localPosition;
            Vector3 endPos = startPos + new Vector3(0f, slideOffset * 0.7f, 0f);
            Vector3 startScale = target.localScale;
            Vector3 endScale = startScale * 0.5f;

            SpriteRenderer sr = dialogueObj.GetComponentInChildren<SpriteRenderer>();
            TMP_Text tmp = dialogueObj.GetComponentInChildren<TMP_Text>();
            Color srStartColor = sr != null ? sr.color : Color.white;
            Color tmpStartColor = tmp != null ? tmp.color : Color.white;

            float elapsed = 0f;
            while (elapsed < closeDur)
            {
                if (dialogueObj == null) yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / closeDur);

                float easeIn = t * t * t;

                target.localScale = Vector3.Lerp(startScale, endScale, easeIn);
                target.localPosition = Vector3.Lerp(startPos, endPos, easeIn);

                float alpha = 1f - t;
                if (sr != null) sr.color = new Color(srStartColor.r, srStartColor.g, srStartColor.b, srStartColor.a * alpha);
                if (tmp != null) tmp.color = new Color(tmpStartColor.r, tmpStartColor.g, tmpStartColor.b, tmpStartColor.a * alpha);

                yield return null;
            }

            if (dialogueObj != null)
            {
                Destroy(dialogueObj);
            }

            if (closingDialogue == dialogueObj) closingDialogue = null;
        }

        private IEnumerator TypewriterRoutine(TMP_Text tmpText, Renderer textRenderer, Color targetColor, float cps)
        {
            if (tmpText == null) yield break;

            yield return null;
            if (tmpText == null) yield break;

            tmpText.color = targetColor;
            tmpText.maxVisibleCharacters = 99999;
            tmpText.ForceMeshUpdate();

            TMP_TextInfo textInfo = tmpText.textInfo;
            int totalCharacters = textInfo.characterCount;

            if (totalCharacters == 0)
            {
                if (textRenderer != null) textRenderer.enabled = true;
                yield break;
            }

            Color32 baseColor = targetColor;
            Color32 hiddenColor = new Color32(baseColor.r, baseColor.g, baseColor.b, 0);

            Vector3[][] baseVertices = new Vector3[textInfo.meshInfo.Length][];
            for (int m = 0; m < textInfo.meshInfo.Length; m++)
            {
                baseVertices[m] = (Vector3[])textInfo.meshInfo[m].vertices.Clone();
                Color32[] colors = textInfo.meshInfo[m].colors32;
                for (int c = 0; c < colors.Length; c++)
                {
                    colors[c] = hiddenColor;
                }
            }

            tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            if (textRenderer != null) textRenderer.enabled = true;

            float charInterval = cps > 0f ? 1f / cps : 0f;
            float totalDuration = (totalCharacters - 1) * charInterval + charSpawnDur;
            float elapsed = 0f;

            while (elapsed < totalDuration)
            {
                if (tmpText == null) yield break;

                elapsed += Time.deltaTime;

                for (int i = 0; i < totalCharacters; i++)
                {
                    TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
                    if (!charInfo.isVisible) continue;

                    int matIndex = charInfo.materialReferenceIndex;
                    int vertIndex = charInfo.vertexIndex;

                    Vector3[] verts = textInfo.meshInfo[matIndex].vertices;
                    Color32[] colors = textInfo.meshInfo[matIndex].colors32;
                    Vector3[] origVerts = baseVertices[matIndex];

                    float charStartTime = i * charInterval;
                    float t = charSpawnDur > 0f
                        ? Mathf.Clamp01((elapsed - charStartTime) / charSpawnDur)
                        : (elapsed >= charStartTime ? 1f : 0f);

                    float ease = 1f - Mathf.Pow(1f - t, 3f);

                    Vector3 offset = new Vector3(0f, -charLift * (1f - ease), 0f);
                    byte alpha = (byte)Mathf.RoundToInt(baseColor.a * ease);
                    Color32 vertColor = new Color32(baseColor.r, baseColor.g, baseColor.b, alpha);

                    for (int v = 0; v < 4; v++)
                    {
                        verts[vertIndex + v] = origVerts[vertIndex + v] + offset;
                        colors[vertIndex + v] = vertColor;
                    }
                }

                tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
                yield return null;
            }

            if (tmpText != null)
            {
                for (int m = 0; m < textInfo.meshInfo.Length; m++)
                {
                    System.Array.Copy(baseVertices[m], textInfo.meshInfo[m].vertices, baseVertices[m].Length);
                    Color32[] colors = textInfo.meshInfo[m].colors32;
                    for (int c = 0; c < colors.Length; c++)
                    {
                        colors[c] = baseColor;
                    }
                }
                tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            }

            typingCoroutine = null;
        }

        private GameObject BuildFallbackBubble(bool big)
        {
            GameObject root = new GameObject("FallbackDialogue", typeof(SpriteRenderer));
            SpriteRenderer bubbleRenderer = root.GetComponent<SpriteRenderer>();
            bubbleRenderer.sprite = CreateRoundedRectSprite(big ? 256 : 256, big ? 150 : 100, 26, 64f);
            bubbleRenderer.sortingOrder = 10;

            GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(MeshRenderer), typeof(TextMeshPro));
            textObject.transform.SetParent(root.transform, false);

            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.sizeDelta = new Vector2(17f, big ? 9f : 6f);

            TextMeshPro tmp = textObject.GetComponent<TextMeshPro>();
            tmp.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/04b03-Cyrillic SDF");
            tmp.fontSizeMin = 1.5f;
            tmp.fontSizeMax = 4f;
            tmp.enableAutoSizing = true;

            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.margin = new Vector4(0.6f, 0.4f, 0.6f, 0.4f);
            tmp.color = Color.black;

            MeshRenderer textRenderer = textObject.GetComponent<MeshRenderer>();
            textRenderer.sortingOrder = 11;

            return root;
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int cornerRadius, float pixelsPerUnit)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;

            Color32 transparent = new Color32(0, 0, 0, 0);
            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = IsInsideRoundedRect(x, y, width, height, cornerRadius) ? white : transparent;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit);

            sprite.name = "FallbackBubble";

            return sprite;
        }

        private static bool IsInsideRoundedRect(int x, int y, int width, int height, int radius)
        {
            int cx = x;
            int cy = y;

            if (cx < radius) cx = radius;
            else if (cx > width - 1 - radius) cx = width - 1 - radius;

            if (cy < radius) cy = radius;
            else if (cy > height - 1 - radius) cy = height - 1 - radius;

            int dx = x - cx;
            int dy = y - cy;

            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
