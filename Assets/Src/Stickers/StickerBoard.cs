using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Stickers
{
    public class StickerBoard : MonoBehaviour
    {
        private enum StickerInfoType
        {
            Allowed,
            Disposal
        }

        private struct StickerInfo
        {
            public string Text;
            public List<Sprite> Icons;
        }

        [SerializeField] private Texture2D stickerSheet;
        [SerializeField] private float stickerH = 0.75f;
        [SerializeField] private float maxTilt = 12f;

        [SerializeField] private float hoverScale = 1.15f;
        [SerializeField] private float hoverSmooth = 14f;

        [SerializeField] private Color panelColor = new Color(0f, 0f, 0f, 0.78f);
        [SerializeField] private Color textColor = new Color(1f, 0.96f, 0.85f, 1f);
        [SerializeField] private float iconSize = 54f;

        private readonly List<GameObject> stickers = new List<GameObject>();
        private readonly List<string> stickerTexts = new List<string>();

        private readonly List<Vector3> stickerBaseScales = new List<Vector3>();
        private readonly List<Vector3> stickerBasePositions = new List<Vector3>();
        private readonly List<Quaternion> stickerBaseRotations = new List<Quaternion>();
        private readonly List<Sprite> ownedSprites = new List<Sprite>();
        private readonly List<GameObject> iconObjects = new List<GameObject>();

        private Sprite[] stickerSprites;
        private SpriteRenderer areaRenderer;

        private GameObject infoPanel;
        private TMP_Text infoLabel;
        private RectTransform iconRow;
        private string shownText;

        private CanvasGroup panelGroup;
        private RectTransform panelRect;
        private RectTransform canvasRect;
        private Vector2 panelTargetPosition;
        private float panelFade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            GameObject area = GameServices.Current.StickerArea != null ? GameServices.Current.StickerArea.gameObject : null;
            if (area == null) return;

            if (area.GetComponent<StickerBoard>() == null)
            {
                area.AddComponent<StickerBoard>();
            }
        }

        private void Awake()
        {
            areaRenderer = GetComponent<SpriteRenderer>();
            BuildStickerSprites();
            BuildOverlay();
        }

        private void OnEnable()
        {
            GameEvents.DayStarted += HandleDayStarted;
        }

        private void OnDisable()
        {
            GameEvents.DayStarted -= HandleDayStarted;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ownedSprites.Count; i++)
            {
                Sprite sprite = ownedSprites[i];
                if (sprite == null) continue;

                Texture2D texture = sprite.texture;
                Destroy(sprite);

                if (texture != null && texture != stickerSheet) Destroy(texture);
            }

            ownedSprites.Clear();
        }

        private void Start()
        {
            RefreshRules();
            SpawnForDay(Mathf.Max(1, GameState.dayNumber));
        }

        private void HandleDayStarted(int day)
        {
            RefreshRules();
            SpawnForDay(Mathf.Max(1, day));
        }

        private static void RefreshRules()
        {
            Sweets.InspectionRules rules = GameServices.Current.Rules;
            if (rules != null) rules.EnsureRulesCurrent();
        }

        private void Update()
        {
            if (Mouse.current == null || infoPanel == null) return;

            if (Interaction.Menu.IsOpen)
            {
                shownText = null;
                AnimateStickers(-1);
                AnimateInfoPanel(false);
                return;
            }

            Vector3 mouseWorld = GetMouseWorld();
            int hoveredIndex = -1;

            for (int i = 0; i < stickers.Count; i++)
            {
                GameObject sticker = stickers[i];
                if (sticker == null) continue;
                if (!sticker.TryGetComponent(out SpriteRenderer sr) || sr.sprite == null) continue;

                Bounds bounds = sr.bounds;
                Vector3 point = new Vector3(mouseWorld.x, mouseWorld.y, bounds.center.z);

                if (bounds.Contains(point))
                {
                    hoveredIndex = i;
                    break;
                }
            }

            bool hovered = hoveredIndex >= 0;

            if (hovered)
            {
                UpdatePanelPosition(hoveredIndex);
            }

            AnimateStickers(hoveredIndex);
            AnimateInfoPanel(hovered);

            if (!hovered)
            {
                shownText = null;
                return;
            }

            string text = stickerTexts[hoveredIndex];
            if (shownText == text) return;

            shownText = text;
            ShowInfoText(text);
        }

        private void SpawnForDay(int day)
        {
            for (int i = 0; i < stickers.Count; i++)
            {
                if (stickers[i] != null) Destroy(stickers[i]);
            }

            stickers.Clear();
            stickerTexts.Clear();
            stickerBaseScales.Clear();
            stickerBasePositions.Clear();
            stickerBaseRotations.Clear();
            shownText = null;

            if (stickerSprites == null || stickerSprites.Length == 0) return;

            List<string> texts = Sweets.DaySchedule.GetStickersUpToDay(day);
            int count = texts != null ? texts.Count : 0;
            if (count == 0) return;

            int[] spriteOrder = ShuffledIndices(stickerSprites.Length);

            int layerID = areaRenderer != null ? areaRenderer.sortingLayerID : 0;
            int order = 3;

            Vector3 areaScale = transform.lossyScale;
            float scaleX = Mathf.Max(0.0001f, Mathf.Abs(areaScale.x));
            float scaleY = Mathf.Max(0.0001f, Mathf.Abs(areaScale.y));

            Bounds localBounds = areaRenderer != null && areaRenderer.sprite != null
                ? areaRenderer.sprite.bounds
                : new Bounds(Vector3.zero, new Vector3(2f, 2f, 0f));

            int columns = count <= 4 ? 2 : 3;
            int rows = Mathf.CeilToInt(count / (float)columns);

            float usableW = localBounds.size.x * 0.8f;
            float usableH = localBounds.size.y * 0.8f;
            float stepX = usableW / Mathf.Max(1, columns);
            float stepY = usableH / Mathf.Max(1, rows);

            float startX = -usableW * 0.5f + stepX * 0.5f;
            float startY = usableH * 0.5f - stepY * 0.5f;

            float targetHeight = count > 4 ? stickerH * 0.6f : stickerH;

            for (int i = 0; i < count; i++)
            {
                Sprite sprite = stickerSprites[spriteOrder[i % spriteOrder.Length]];

                float localScaleY = targetHeight / Mathf.Max(0.0001f, sprite.bounds.size.y * scaleY);
                float localScaleX = localScaleY * (scaleY / scaleX);

                GameObject sticker = new GameObject($"Sticker_Day{day}_{i + 1}");
                sticker.transform.SetParent(transform, false);

                int col = i % columns;
                int row = i / columns;

                float x = startX + col * stepX + Random.Range(-stepX * 0.08f, stepX * 0.08f);
                float y = startY - row * stepY + Random.Range(-stepY * 0.08f, stepY * 0.08f);

                sticker.transform.localPosition = new Vector3(x, y, 0f);
                sticker.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-maxTilt, maxTilt));
                sticker.transform.localScale = new Vector3(localScaleX, localScaleY, 1f);

                SpriteRenderer sr = sticker.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerID = layerID;
                sr.sortingOrder = order;

                stickers.Add(sticker);
                stickerTexts.Add(texts[i]);
                stickerBaseScales.Add(sticker.transform.localScale);
                stickerBasePositions.Add(sticker.transform.localPosition);
                stickerBaseRotations.Add(sticker.transform.localRotation);
            }
        }

        private void AnimateStickers(int hoveredIndex)
        {
            float smoothing = 1f - Mathf.Exp(-Mathf.Max(0.01f, hoverSmooth) * Time.unscaledDeltaTime);

            for (int i = 0; i < stickers.Count; i++)
            {
                GameObject sticker = stickers[i];
                if (sticker == null || i >= stickerBaseScales.Count) continue;

                bool hovered = i == hoveredIndex;

                Vector3 targetScale = hovered ? stickerBaseScales[i] * hoverScale : stickerBaseScales[i];

                Vector3 targetPosition = stickerBasePositions[i];

                Quaternion targetRotation = hovered ? Quaternion.identity : stickerBaseRotations[i];

                sticker.transform.localScale = Vector3.Lerp(
                    sticker.transform.localScale, targetScale, smoothing);
                sticker.transform.localPosition = Vector3.Lerp(
                    sticker.transform.localPosition, targetPosition, smoothing);
                sticker.transform.localRotation = Quaternion.Slerp(
                    sticker.transform.localRotation, targetRotation, smoothing);
            }
        }

        private void UpdatePanelPosition(int hoveredIndex)
        {
            if (canvasRect == null || panelRect == null) return;
            if (hoveredIndex < 0 || hoveredIndex >= stickers.Count) return;

            GameObject sticker = stickers[hoveredIndex];
            if (sticker == null) return;
            if (!sticker.TryGetComponent(out SpriteRenderer sr) || sr.sprite == null) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Bounds bounds = sr.bounds;
            float panelWidth = panelRect.rect.width;
            float panelHeight = panelRect.rect.height;

            Vector2 belowScreen = RectTransformUtility.WorldToScreenPoint(
                cam,
                new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, belowScreen, null, out Vector2 belowLocal))
            {
                return;
            }

            float minX = canvasRect.rect.xMin + 20f;
            float maxX = canvasRect.rect.xMax - panelWidth - 20f;
            float minY = canvasRect.rect.yMin + 20f;
            float maxY = canvasRect.rect.yMax - panelHeight - 20f;

            Vector2 target = new Vector2(
                belowLocal.x - panelWidth * 0.5f,
                belowLocal.y - panelHeight - 18f);

            if (target.y < minY)
            {
                Vector2 aboveScreen = RectTransformUtility.WorldToScreenPoint(
                    cam,
                    new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        canvasRect, aboveScreen, null, out Vector2 aboveLocal))
                {
                    target.y = aboveLocal.y + 18f;
                }
            }

            if (minX <= maxX) target.x = Mathf.Clamp(target.x, minX, maxX);
            else target.x = canvasRect.rect.xMin + 20f;

            if (minY <= maxY) target.y = Mathf.Clamp(target.y, minY, maxY);
            else target.y = canvasRect.rect.yMin + 20f;

            panelTargetPosition = target;
        }

        private void AnimateInfoPanel(bool hovered)
        {
            if (panelGroup == null || panelRect == null) return;

            float smoothing = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            panelFade = Mathf.Lerp(panelFade, hovered ? 1f : 0f, smoothing);

            panelGroup.alpha = panelFade;

            if (hovered)
            {
                float follow = 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime);
                panelRect.anchoredPosition = Vector2.Lerp(panelRect.anchoredPosition, panelTargetPosition, follow);
            }
        }

        private static int[] ShuffledIndices(int length)
        {
            int[] order = new int[length];
            for (int i = 0; i < length; i++) order[i] = i;

            for (int i = length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            return order;
        }

        private void ShowInfoText(string text)
        {
            if (infoLabel != null) infoLabel.text = text;

            for (int i = 0; i < iconObjects.Count; i++)
            {
                if (iconObjects[i] != null) Destroy(iconObjects[i]);
            }
            iconObjects.Clear();

            if (iconRow != null) iconRow.gameObject.SetActive(false);
        }

        private void ShowInfo(StickerInfoType type)
        {
            StickerInfo info = BuildInfo(type);

            if (infoLabel != null) infoLabel.text = info.Text;

            for (int i = 0; i < iconObjects.Count; i++)
            {
                if (iconObjects[i] != null) Destroy(iconObjects[i]);
            }
            iconObjects.Clear();

            if (iconRow == null) return;

            float x = 0f;
            for (int i = 0; i < info.Icons.Count; i++)
            {
                Sprite sprite = info.Icons[i];
                if (sprite == null) continue;

                GameObject icon = new GameObject(
                    "StickerItemIcon",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));

                icon.transform.SetParent(iconRow, false);

                RectTransform rect = icon.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0.5f);
                rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(iconSize, iconSize);
                rect.anchoredPosition = new Vector2(x, 0f);

                Image image = icon.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;

                iconObjects.Add(icon);
                x += iconSize + 10f;
            }

            iconRow.gameObject.SetActive(iconObjects.Count > 0);
        }

        private StickerInfo BuildInfo(StickerInfoType type)
        {
            StickerInfo info = new StickerInfo
            {
                Text = string.Empty,
                Icons = new List<Sprite>()
            };

            Sweets.InspectionRules rules = GameServices.Current.Rules;

            switch (type)
            {
                case StickerInfoType.Allowed:
                    {
                        List<SweetEntry> entries = rules != null
                            ? rules.GetAllowedEntries()
                            : new List<SweetEntry>();

                        info.Text = "<b>РАЗРЕШЕНО:</b>\n" + JoinNames(entries) +
                                    "\nТакие предметы оставлять\nв посылке.";
                        AddIcons(info.Icons, entries);
                        break;
                    }

                case StickerInfoType.Disposal:
                    {
                        List<SweetEntry> entries = rules != null
                            ? rules.GetForbiddenEntries()
                            : new List<SweetEntry>();

                        string forbiddenLine = entries.Count > 0
                            ? "\nЗапрещено: " + JoinNames(entries)
                            : string.Empty;

                        info.Text = "<b>УТИЛИЗАЦИЯ</b>\n" +
                                    "Запрещённое убирать из посылки\n" +
                                    "вниз экрана, разрешённое — оставлять." +
                                    forbiddenLine;
                        AddIcons(info.Icons, entries);
                        break;
                    }

            }

            return info;
        }

        private static string JoinNames(List<SweetEntry> entries)
        {
            if (entries == null || entries.Count == 0) return "нет";

            List<string> names = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                SweetEntry entry = entries[i];
                if (entry == null) continue;

                string name = entry.DisplayName;
                if (!string.IsNullOrWhiteSpace(name) && !names.Contains(name))
                {
                    names.Add(name);
                }
            }

            return names.Count > 0 ? string.Join(", ", names) : "нет";
        }

        private static void AddIcons(List<Sprite> icons, List<SweetEntry> entries)
        {
            if (icons == null || entries == null) return;

            for (int i = 0; i < entries.Count; i++)
            {
                SweetEntry entry = entries[i];
                if (entry == null || entry.sprNormal == null) continue;
                if (icons.Contains(entry.sprNormal)) continue;

                icons.Add(entry.sprNormal);
            }
        }

        private static Vector3 GetMouseWorld()
        {
            Camera cam = Camera.main;
            if (cam == null) return Vector3.zero;

            Vector2 screen = Mouse.current.position.ReadValue();
            float depth = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world.z = 0f;
            return world;
        }

        private void BuildOverlay()
        {
            GameObject canvasObject = new GameObject(
                "StickerOverlay",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));

            canvasObject.transform.SetParent(null, false);
            canvasRect = canvasObject.GetComponent<RectTransform>();

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 899;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            infoPanel = new GameObject(
                "StickerInfoPanel",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            infoPanel.transform.SetParent(canvasObject.transform, false);

            panelRect = infoPanel.GetComponent<RectTransform>();

            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.sizeDelta = new Vector2(660f, 300f);
            panelRect.anchoredPosition = new Vector2(30f, 320f);

            panelGroup = infoPanel.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;

            panelTargetPosition = panelRect.anchoredPosition;

            Image image = infoPanel.GetComponent<Image>();
            image.color = panelColor;
            image.raycastTarget = false;

            GameObject labelObject = new GameObject(
                "StickerInfoText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));

            labelObject.transform.SetParent(infoPanel.transform, false);

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(22f, 88f);
            labelRect.offsetMax = new Vector2(-22f, -18f);

            infoLabel = labelObject.GetComponent<TMP_Text>();
            infoLabel.text = string.Empty;
            infoLabel.alignment = TextAlignmentOptions.TopLeft;
            infoLabel.fontSize = 28f;
            infoLabel.color = textColor;
            infoLabel.raycastTarget = false;
            infoLabel.outlineWidth = 0.15f;
            infoLabel.outlineColor = new Color(0f, 0f, 0f, 0.9f);

            TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/04b03-Cyrillic SDF");
            if (pixelFont != null) infoLabel.font = pixelFont;

            GameObject rowObject = new GameObject(
                "StickerItemIcons",
                typeof(RectTransform));

            rowObject.transform.SetParent(infoPanel.transform, false);

            iconRow = rowObject.GetComponent<RectTransform>();
            iconRow.anchorMin = new Vector2(0f, 0f);
            iconRow.anchorMax = new Vector2(1f, 0f);
            iconRow.pivot = new Vector2(0f, 0f);
            iconRow.offsetMin = new Vector2(22f, 18f);
            iconRow.offsetMax = new Vector2(-22f, 78f);

            iconRow.gameObject.SetActive(false);
        }

        private void BuildStickerSprites()
        {
            if (stickerSheet == null)
            {
                Sprite fallback = CreateFallbackStickerSprite();
                if (fallback != null)
                {
                    ownedSprites.Add(fallback);
                    stickerSprites = new[] { fallback };
                }
                return;
            }

            int width = Mathf.Max(1, stickerSheet.width / 2);
            int height = Mathf.Max(1, stickerSheet.height / 2);

            Vector2Int[] origins =
            {
                new Vector2Int(0, 0),
                new Vector2Int(width, 0),
                new Vector2Int(0, height),
                new Vector2Int(width, height)
            };

            stickerSprites = new Sprite[origins.Length];

            for (int i = 0; i < origins.Length; i++)
            {
                Vector2Int origin = origins[i];
                Sprite sprite = Sprite.Create(
                    stickerSheet,
                    new Rect(origin.x, origin.y, width, height),
                    new Vector2(0.5f, 0.5f),
                    100f);

                if (sprite == null) continue;

                stickerSprites[i] = sprite;
                ownedSprites.Add(sprite);
            }
        }

        private Sprite CreateFallbackStickerSprite()
        {
            const int width = 14;
            const int height = 14;

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 paper = new Color32(247, 235, 196, 255);
            Color32 border = new Color32(120, 95, 60, 255);
            Color32 accent = new Color32(198, 62, 62, 255);

            Color32[] pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool edge = x < 2 || x >= width - 2 || y < 2 || y >= height - 2;
                    pixels[y * width + x] = edge ? border : paper;
                }
            }

            for (int y = height - 6; y < height - 3; y++)
            {
                for (int x = 3; x < 6; x++)
                {
                    pixels[y * width + x] = accent;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
        }
    }
}
