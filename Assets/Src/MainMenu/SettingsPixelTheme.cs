using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Canvas))]
    public class SettingsPixelTheme : MonoBehaviour
    {
        private static readonly Color BaseColor = new Color32(0x32, 0x54, 0x75, 0xFF);
        private static readonly Color OutlineColor = new Color32(0x24, 0x3F, 0x5A, 0xFF);
        private static readonly Color TextColor = new Color32(0xB1, 0xB1, 0xB2, 0xFF);

        private Sprite panelSprite;
        private Sprite buttonSprite;
        private Sprite trackSprite;
        private Sprite fillSprite;
        private Sprite handleSprite;
        private Sprite checkSprite;
        private Sprite arrowSprite;
        private Sprite itemSprite;

        private void Awake()
        {
            BuildSprites();
            ApplyTheme();
        }

        private void BuildSprites()
        {
            panelSprite = CreatePanelSprite("PixelPanel", 24, 8, 3, 2);
            buttonSprite = CreatePanelSprite("PixelButton", 24, 8, 3, 2);
            trackSprite = CreateSolidSprite("PixelTrack", 8, OutlineColor);
            fillSprite = CreateSolidSprite("PixelFill", 8, TextColor);
            handleSprite = CreatePanelSprite("PixelHandle", 16, 6, 2, 1);
            checkSprite = CreateCheckSprite("PixelCheck", 16);
            arrowSprite = CreateArrowSprite("PixelArrow", 12, 8);
            itemSprite = CreatePanelSprite("PixelItem", 16, 6, 2, 1);
        }

        private void ApplyTheme()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.pixelPerfect = true;

            Transform settings = transform.Find("SettingsBackground");
            if (settings == null) return;

            ThemeSelectableColors(settings);

            ApplyImage(settings, "VolumeSlider/Background", trackSprite, Image.Type.Simple);
            ApplyImage(settings, "VolumeSlider/Fill Area/Fill", fillSprite, Image.Type.Simple);
            ApplyImage(settings, "VolumeSlider/Handle Slide Area/Handle", handleSprite, Image.Type.Simple);
            ApplyImage(settings, "FullscreenToggle/Background/Checkmark", checkSprite, Image.Type.Simple);
            ApplyImage(settings, "ResDropdown/Arrow", arrowSprite, Image.Type.Simple);
            ApplyImage(settings, "QuitSettingsButton", buttonSprite, Image.Type.Sliced);
            ApplyImage(settings, "ResDropdown", buttonSprite, Image.Type.Sliced);
            ApplyImage(settings, "FullscreenToggle/Background", buttonSprite, Image.Type.Sliced);

            Transform template = settings.Find("ResDropdown/Template");
            if (template != null)
            {
                foreach (Image image in template.GetComponentsInChildren<Image>(true))
                {
                    switch (image.gameObject.name)
                    {
                        case "Template":
                        case "Background":
                            Assign(image, panelSprite, Image.Type.Sliced);
                            break;
                        case "Item Background":
                            Assign(image, itemSprite, Image.Type.Sliced);
                            break;
                        case "Item Checkmark":
                            Assign(image, checkSprite, Image.Type.Simple);
                            break;
                        case "Scrollbar":
                            Assign(image, trackSprite, Image.Type.Simple);
                            break;
                        case "Handle":
                            Assign(image, handleSprite, Image.Type.Simple);
                            break;
                    }
                }
            }

            foreach (Image image in settings.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite == null)
                {
                    Assign(image, panelSprite, Image.Type.Sliced);
                }
            }

            foreach (TMP_Text text in settings.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = TextColor;
                TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/04b03-Cyrillic SDF");
                if (pixelFont != null)
                {
                    text.font = pixelFont;
                    text.fontSharedMaterial = pixelFont.material;
                }
            }

            foreach (Text text in settings.GetComponentsInChildren<Text>(true))
            {
                text.color = TextColor;
            }
        }

        private static void ThemeSelectableColors(Transform root)
        {
            foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(true))
            {
                ColorBlock colors = selectable.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
                colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
                colors.selectedColor = Color.white;
                colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0f;
                selectable.colors = colors;
            }
        }

        private static void ApplyImage(Transform root, string path, Sprite sprite, Image.Type type)
        {
            Transform target = root.Find(path);
            if (target == null) return;

            Image image = target.GetComponent<Image>();
            if (image != null) Assign(image, sprite, type);
        }

        private static void Assign(Image image, Sprite sprite, Image.Type type)
        {
            image.material = null;
            image.sprite = sprite;
            image.type = type;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 1f;
        }

        private static Texture2D CreateTexture(int width, int height)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            return texture;
        }

        private static Sprite CreatePanelSprite(string name, int size, int sliceBorder, int outlineThickness, int cornerCut)
        {
            Texture2D texture = CreateTexture(size, size);
            Color32[] pixels = new Color32[size * size];
            Color32 fill = BaseColor;
            Color32 outline = OutlineColor;
            Color32 clear = new Color32(0, 0, 0, 0);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool cut = (x < cornerCut && y < cornerCut)
                        || (x < cornerCut && y >= size - cornerCut)
                        || (x >= size - cornerCut && y < cornerCut)
                        || (x >= size - cornerCut && y >= size - cornerCut);

                    if (cut)
                    {
                        pixels[y * size + x] = clear;
                        continue;
                    }

                    int distanceToEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    pixels[y * size + x] = distanceToEdge < outlineThickness ? outline : fill;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect,
                new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
        }

        private static Sprite CreateSolidSprite(string name, int size, Color32 color)
        {
            Texture2D texture = CreateTexture(size, size);
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCheckSprite(string name, int size)
        {
            Texture2D texture = CreateTexture(size, size);
            Color32[] pixels = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 color = TextColor;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            DrawLine(pixels, size, 4, size / 2, 7, 4, color);
            DrawLine(pixels, size, 7, 4, size - 4, size - 4, color);

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateArrowSprite(string name, int width, int height)
        {
            Texture2D texture = CreateTexture(width, height);
            Color32[] pixels = new Color32[width * height];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 color = TextColor;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (int y = 0; y < height; y++)
            {
                int inset = height - 1 - y;
                for (int x = inset; x < width - inset; x++)
                {
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawLine(Color32[] pixels, int size, int x0, int y0, int x1, int y1, Color32 color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;

            while (true)
            {
                SetPixel(pixels, size, x0, y0, color);
                SetPixel(pixels, size, x0 + 1, y0, color);
                SetPixel(pixels, size, x0, y0 + 1, color);
                SetPixel(pixels, size, x0 + 1, y0 + 1, color);

                if (x0 == x1 && y0 == y1) break;

                int doubled = error * 2;
                if (doubled >= dy)
                {
                    error += dy;
                    x0 += sx;
                }
                if (doubled <= dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
        }

        private static void SetPixel(Color32[] pixels, int size, int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            pixels[y * size + x] = color;
        }
    }
}
