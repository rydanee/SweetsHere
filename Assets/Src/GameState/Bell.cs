using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer))]
public class Bell : MonoBehaviour
{
    [SerializeField] private Sprite bellSprite;

    [SerializeField] private Sprite bellHoverSprite;

    [SerializeField] private Sprite litSprite;

    [SerializeField] private Sprite ringSprite;

    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private SpriteRenderer ringRenderer;

    private const float HoverScale = 1.15f;

    private static Bell instance;
    private static bool pending;

    private Vector3 baseScale = Vector3.one;
    private Vector3 ringBaseScale = Vector3.one;
    private Color ringBaseColor = Color.white;
    private bool ringing;

    public static bool IsAvailable => Resolve() != null;

    private static Bell Resolve()
    {
        if (instance != null) return instance;

        instance = FindAnyObjectByType<Bell>(FindObjectsInactive.Include);
        return instance;
    }

    public static void Cancel()
    {
        pending = false;

        Bell bell = Resolve();
        if (bell != null) bell.RefreshAppearance();
    }

    public static void RequestNextGuest()
    {
        if (MoodSystem.IsFired) return;

        Bell bell = Resolve();

        if (bell == null)
        {
            Guests.Handler.NewGuest();
            return;
        }

        pending = true;
        bell.RefreshAppearance();
    }        private void Awake()
        {
            instance = this;
            pending = false;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (ringRenderer == null) ringRenderer = GetComponentInChildren<SpriteRenderer>(true);

        baseScale = transform.localScale;

        if (ringRenderer != null)
        {
            ringBaseScale = ringRenderer.transform.localScale;
            ringBaseColor = ringRenderer.color;

            if (ringSprite != null) ringRenderer.sprite = ringSprite;

            ringRenderer.sortingOrder = 3;
            ringRenderer.gameObject.SetActive(false);
        }

        RefreshAppearance();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void RefreshAppearance()
    {
        if (spriteRenderer == null) return;

        spriteRenderer.sprite = pending && litSprite != null ? litSprite : bellSprite;
        spriteRenderer.enabled = true;
        spriteRenderer.sortingOrder = 3;
    }

    private void Update()
    {
        if (Interaction.Menu.IsOpen) return;

        float back = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        float smoothing = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);

        if (!pending || Mouse.current == null)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale, back);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, back);
            if (spriteRenderer != null && bellSprite != null)
                spriteRenderer.sprite = pending && litSprite != null ? litSprite : bellSprite;
            return;
        }

        Vector3 mouseWorld = GetMouseWorld();
        bool hovered = IsPointerOver(mouseWorld);

        Vector3 targetScale = hovered ? baseScale * HoverScale : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, smoothing);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, back);

        Sprite targetSprite = hovered && bellHoverSprite != null ? bellHoverSprite
            : (pending && litSprite != null ? litSprite : bellSprite);
        if (spriteRenderer != null && spriteRenderer.sprite != targetSprite)
            spriteRenderer.sprite = targetSprite;

        if (hovered && Mouse.current.leftButton.wasPressedThisFrame && !ringing)
        {
            StartCoroutine(RingAndCall());
        }
    }

    private System.Collections.IEnumerator RingAndCall()
    {
        ringing = true;
        pending = false;

        Effects.Sfx.PlayBell();

        if (ringRenderer != null)
        {
            ringRenderer.gameObject.SetActive(true);

            float elapsed = 0f;
            const float duration = 0.45f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                ringRenderer.transform.localScale =
                    ringBaseScale * Mathf.Lerp(0.6f, 2.2f, 1f - Mathf.Pow(1f - t, 3f));

                Color color = ringBaseColor;
                color.a *= 0.85f * (1f - t);
                ringRenderer.color = color;

                transform.localRotation =
                    Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 6f) * 12f * (1f - t));
                yield return null;
            }

            ringRenderer.gameObject.SetActive(false);
        }

        transform.localRotation = Quaternion.identity;
        transform.localScale = baseScale;
        RefreshAppearance();

        Dialogues.Handler.RemoveCurrentDialogue();

        yield return new WaitForSeconds(0.15f);

        if (!MoodSystem.IsFired)
        {
            Guests.Handler.NewGuest();
        }

        ringing = false;
    }

    private bool IsPointerOver(Vector3 worldPoint)
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return false;

        Bounds bounds = spriteRenderer.bounds;
        Vector3 point = new Vector3(worldPoint.x, worldPoint.y, bounds.center.z);
        return bounds.Contains(point);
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
}
