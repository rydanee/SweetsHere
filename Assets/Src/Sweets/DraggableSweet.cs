using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sweets
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class DraggableSweet : MonoBehaviour
    {
        [SerializeField] private bool needsCut = true;

        [SerializeField] private float spawnDur = 0.7f;
        [SerializeField] private float spawnSpin = 10f;
        [SerializeField, Min(1f)] private float foundScale = 1.25f;
        [SerializeField] private Sprite sprOutline;
        [SerializeField] private float ringDur = 0.5f;
        [SerializeField] private float ringScale = 2.2f;

        [SerializeField] private float collectZoneH = 1.2f;
        [SerializeField] private float collectDur = 0.45f;
        [SerializeField] private float collectSpin = 270f;

        [SerializeField] private float dragSpinInertia = 90f;
        [SerializeField] private float dragSpinDamping = 3.5f;
        [SerializeField] private float dragMaxSpin = 720f;

        private static readonly List<DraggableSweet> instances = new List<DraggableSweet>();

        private SpriteRenderer spriteRenderer;
        private Camera mainCam;
        private GameObject container;
        private Transform containerTransform;
        private Vector3 followOffset;
        private Coroutine foundCoroutine;
        private Sprite sprNormal;

        private string itemName;
        private string itemId;
        private bool isAllowed;

        private bool isDragging;
        private float dragAngularVelocity;
        private bool isHovered;
        private bool isFoundLatch;
        private bool hasResolvedFound;
        private bool isCollecting;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private Vector3 dragOffset;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            mainCam = Camera.main;
        }

        private void Start()
        {
            baseScale = transform.localScale;
            baseRotation = transform.rotation;
        }

        private void OnEnable()
        {
            if (!instances.Contains(this)) instances.Add(this);
            Cutting.Cutter.OnObjectCut += HandleObjectCut;
        }

        private void OnDisable()
        {
            instances.Remove(this);
            Cutting.Cutter.OnObjectCut -= HandleObjectCut;
            isDragging = false;
            isCollecting = false;
        }

        private void OnDestroy()
        {
            Cutting.Cutter.OnObjectCut -= HandleObjectCut;
        }

        public void SetContainer(GameObject cuttableObject)
        {
            container = cuttableObject;
            containerTransform = cuttableObject != null ? cuttableObject.transform : null;

            followOffset = containerTransform != null
                ? transform.position - containerTransform.position
                : Vector3.zero;
        }

        private void HandleObjectCut()
        {
            if (isFoundLatch || container == null) return;

            if (Cutting.Cutter.TryGetCutRecord(container, out _, out _))
            {
                isFoundLatch = true;
            }
        }

        public void Configure(SweetEntry entry)
        {
            if (entry == null) return;

            itemId = entry.ItemId;
            itemName = string.IsNullOrWhiteSpace(entry.itemName)
                ? entry.DisplayName
                : entry.itemName;

            isAllowed = GameServices.Current.Rules != null
                ? GameServices.Current.Rules.IsAllowed(entry)
                : DaySchedule.IsAllowed(Mathf.Max(1, GameState.dayNumber), entry.ItemId);
        }

        public string ItemName => itemName;
        public string ItemId => itemId;
        public bool IsAllowed => isAllowed;

        public void MarkFound()
        {
            isFoundLatch = true;
        }

        public bool IsContainerCut()
        {
            if (ReferenceEquals(container, null)) return false;

            return Cutting.Cutter.TryGetCutRecord(container, out _, out _);
        }

        public void SetSprites(Sprite normal, Sprite outline)
        {
            sprNormal = normal;
            sprOutline = outline;

            if (isHovered && spriteRenderer != null)
            {
                isHovered = outline != null;
                spriteRenderer.sprite = outline != null ? outline : normal;
            }
        }

        public bool IsFound()
        {
            if (!needsCut) return true;

            if (isFoundLatch) return true;

            if (ReferenceEquals(container, null)) return false;

            if (!Cutting.Cutter.TryGetCutRecord(container, out _, out _))
            {
                return false;
            }

            isFoundLatch = true;
            return true;
        }

        private void Update()
        {
            if (mainCam == null || Mouse.current == null) return;

            if (GameState.deskState != Interaction.DeskState.CUTTING)
            {
                isDragging = false;
                SetHovered(false);
                return;
            }

            if (isCollecting)
            {
                SetHovered(false);
                return;
            }

            bool found = IsFound();
            bool handSelected = GameState.selectedTool == Tools.HAND;

            if (!handSelected) isDragging = false;

            if (found && !hasResolvedFound)
            {
                hasResolvedFound = true;
                RevealSpawnedSweet();
            }

            Vector3 mouseWorld = GetMouseWorld();
            bool overSweet = handSelected && IsVisible() && IsPointerOverSweet(mouseWorld);

            SetHovered(overSweet || isDragging);

            if (!isDragging && handSelected && Mouse.current.leftButton.wasPressedThisFrame && overSweet)
            {
                isDragging = true;
                dragOffset = transform.position - mouseWorld;
            }

            if (!isDragging)
            {
                ApplyDragInertia(Time.deltaTime);
                return;
            }

            if (Mouse.current.leftButton.isPressed)
            {
                float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                Vector3 target = mouseWorld + dragOffset;
                target.z = transform.position.z;
                Vector3 delta = target - transform.position;
                transform.position = target;

                float torque = (dragOffset.x * delta.y - dragOffset.y * delta.x) / dt;
                float targetSpin = Mathf.Clamp(torque * dragSpinInertia, -dragMaxSpin, dragMaxSpin);
                dragAngularVelocity = Mathf.Lerp(
                    dragAngularVelocity, targetSpin, 1f - Mathf.Exp(-10f * dt));
                transform.Rotate(0f, 0f, dragAngularVelocity * dt);

                TryCollect();
            }
            else
            {
                isDragging = false;
                TryCollect();
            }
        }

        private void ApplyDragInertia(float dt)
        {
            if (isCollecting || dt <= 0f) return;

            if (Mathf.Abs(dragAngularVelocity) > 0.05f)
            {
                transform.Rotate(0f, 0f, dragAngularVelocity * dt);
            }

            dragAngularVelocity *= Mathf.Exp(-dragSpinDamping * dt);
            if (Mathf.Abs(dragAngularVelocity) < 0.05f) dragAngularVelocity = 0f;
        }

        private void LateUpdate()
        {
            if (containerTransform == null) return;
            if (isDragging || isCollecting) return;
            if (IsFound()) return;

            transform.position = containerTransform.position + followOffset;
        }

        private bool IsVisible()
        {
            return spriteRenderer != null && spriteRenderer.color.a > 0.05f;
        }

        private void RevealSpawnedSweet()
        {
            if (spriteRenderer == null) return;

            Color color = spriteRenderer.color;
            if (color.a < 1f)
            {
                color.a = 1f;
                spriteRenderer.color = color;
            }
        }

        private Vector3 GetMouseWorld()
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            float depth = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
            Vector3 world = mainCam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world.z = transform.position.z;
            return world;
        }

        private bool IsPointerOverSweet(Vector3 worldPoint, float padding = 0f)
        {
            Sprite sprite = sprNormal != null
                ? sprNormal
                : (spriteRenderer != null ? spriteRenderer.sprite : null);

            if (sprite == null) return false;

            Vector3 lossy = transform.lossyScale;
            float halfX = Mathf.Abs(sprite.bounds.size.x * lossy.x) * 0.5f + padding;
            float halfY = Mathf.Abs(sprite.bounds.size.y * lossy.y) * 0.5f + padding;

            Vector3 center = transform.TransformPoint(sprite.bounds.center);

            return Mathf.Abs(worldPoint.x - center.x) <= halfX
                && Mathf.Abs(worldPoint.y - center.y) <= halfY;
        }

        private void SetHovered(bool hovered)
        {
            if (spriteRenderer == null) return;
            if (hovered && sprOutline == null) hovered = false;
            if (isHovered == hovered) return;

            isHovered = hovered;

            Sprite target = hovered ? sprOutline : sprNormal;
            if (target != null) spriteRenderer.sprite = target;
        }

        public static bool PointerOverFoundSweet(Vector3 worldPoint)
        {
            for (int i = 0; i < instances.Count; i++)
            {
                DraggableSweet sweet = instances[i];
                if (sweet == null || !sweet.isActiveAndEnabled) continue;
                if (sweet.isCollecting) continue;
                if (sweet.IsFound() && sweet.IsPointerOverSweet(worldPoint)) return true;
            }

            return false;
        }

        private IEnumerator FoundRoutine()
        {
            SpawnOutlineRing();

            Vector3 targetScale = GetFoundScale();
            float elapsed = 0f;

            while (elapsed < spawnDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / spawnDur);

                float eased = EaseOutBack(t);
                transform.localScale = Vector3.LerpUnclamped(baseScale, targetScale, eased);

                float wobble = Mathf.Sin(t * Mathf.PI * 3f) * spawnSpin * (1f - t);
                transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, wobble);

                yield return null;
            }

            transform.localScale = targetScale;
            transform.rotation = baseRotation;
            foundCoroutine = null;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        private Vector3 GetFoundScale()
        {
            return baseScale * foundScale;
        }

        private void SpawnOutlineRing()
        {
            if (sprOutline == null || spriteRenderer == null) return;

            GameObject ring = new GameObject("FoundRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localRotation = Quaternion.identity;
            ring.transform.localScale = Vector3.one;

            SpriteRenderer ringRenderer = ring.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = sprOutline;
            ringRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            ringRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
            ringRenderer.color = new Color(1f, 1f, 1f, 0.9f);

            StartCoroutine(AnimateRing(ring, ringRenderer));
        }

        private IEnumerator AnimateRing(GameObject ring, SpriteRenderer ringRenderer)
        {
            float elapsed = 0f;

            while (elapsed < ringDur && ring != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / ringDur);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                ring.transform.localScale = Vector3.one * Mathf.Lerp(1f, ringScale, easeOut);

                Color color = ringRenderer.color;
                color.a = 0.9f * (1f - t);
                ringRenderer.color = color;

                yield return null;
            }

            if (ring != null) Destroy(ring);
        }

        private float GetBottomWorldY()
        {
            float depth = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
            return mainCam.ViewportToWorldPoint(new Vector3(0.5f, 0f, depth)).y;
        }

        private bool IsInCollectZone()
        {
            return transform.position.y <= GetBottomWorldY() + collectZoneH;
        }

        private void TryCollect()
        {
            if (isCollecting || !IsFound() || !IsInCollectZone()) return;

            isCollecting = true;
            isDragging = false;

            Packages.Handler.RegisterRemovedContent(this);

            if (foundCoroutine != null)
            {
                StopCoroutine(foundCoroutine);
                foundCoroutine = null;
                transform.localScale = GetFoundScale();
                transform.rotation = baseRotation;
            }

            StartCoroutine(CollectRoutine());
        }

        private IEnumerator CollectRoutine()
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            float startAngle = transform.eulerAngles.z;
            float bottom = GetBottomWorldY();

            Vector3 endPos = new Vector3(startPos.x, bottom - 2f, startPos.z);

            float elapsed = 0f;

            while (elapsed < collectDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / collectDur);

                float ease = t * t;
                Vector3 pos = Vector3.LerpUnclamped(startPos, endPos, ease);
                pos.x += Mathf.Sin(t * Mathf.PI * 2f) * 0.15f * (1f - t);
                transform.position = pos;

                transform.rotation = Quaternion.Euler(0f, 0f, startAngle + collectSpin * ease);
                transform.localScale = startScale * (1f - 0.85f * t);

                if (spriteRenderer != null)
                {
                    Color color = spriteRenderer.color;
                    color.a = 1f - t;
                    spriteRenderer.color = color;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
