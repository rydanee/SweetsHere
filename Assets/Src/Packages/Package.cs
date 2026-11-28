using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Packages
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Package : MonoBehaviour
    {
        [SerializeField] private float gravity = 25f;
        [SerializeField] private float maxStartTilt = 10f;

        [SerializeField] private bool bounceOnLand = true;
        [SerializeField] private float bounceH = 0.15f;
        [SerializeField] private float bounceDur = 0.12f;
        [SerializeField] private float squashPower = 0.12f;

        [SerializeField] private float deliveryRadius = 2.5f;

        [SerializeField] private int dragOrder = 3;
        [SerializeField] private int throwOrder = 1;

        public static bool IsAnyPackageDragging { get; private set; } = false;
        public static bool IsReadyToDrag { get; set; } = false;

        private Vector3 originalScale;
        private SpriteRenderer spriteRenderer;
        private Collider2D packageCollider;

        private bool isDragging = false;
        private Vector3 dragOffset;
        private bool isDelivered = false;

        private void Awake()
        {
            originalScale = transform.localScale;
            spriteRenderer = GetComponent<SpriteRenderer>();
            packageCollider = GetComponent<Collider2D>();

            spriteRenderer.sortingOrder = dragOrder;

            IsReadyToDrag = false;
            isDragging = false;
            IsAnyPackageDragging = false;
            isDelivered = false;
        }

        private void OnDisable()
        {
            if (isDragging)
            {
                IsAnyPackageDragging = false;
            }

            isDragging = false;
        }

        public void DropTo(Vector2 targetPosition)
        {
            if (isDelivered) return;
            StopAllCoroutines();
            StartCoroutine(FallRoutine(targetPosition));
        }

        private void Update()
        {
            if (isDelivered) return;

            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null) return;

            Vector3 mouseWorld = GetMouseWorldPos(cam, mouse);

            if (isDragging)
            {
                transform.position = mouseWorld + dragOffset;
                UpdateHoveredGuestHighlight();

                if (!mouse.leftButton.isPressed)
                {
                    EndDrag();
                }

                return;
            }

            if (!IsReadyToDrag) return;
            if (GameState.deskState != Interaction.DeskState.INTERACTING) return;
            if (!mouse.leftButton.wasPressedThisFrame) return;
            if (!IsPointerOver(mouseWorld)) return;
            if (Tooling.ToolSystem.IsPointerOverButton(mouseWorld)) return;
            if (Sweets.DraggableSweet.PointerOverFoundSweet(mouseWorld)) return;

            isDragging = true;
            IsAnyPackageDragging = true;

            dragOffset = transform.position - mouseWorld;
            spriteRenderer.sortingOrder = dragOrder;
        }

        private void EndDrag()
        {
            isDragging = false;
            IsAnyPackageDragging = false;

            Guests.Guest guestUnderBox = FindClosestGuest();

            if (guestUnderBox != null)
            {
                DeliverPackage(guestUnderBox);
            }
            else
            {
                spriteRenderer.sortingOrder = dragOrder;
                DropTo(new Vector2(transform.position.x, -2f));
            }
        }

        private bool IsPointerOver(Vector3 worldPoint)
        {
            if (packageCollider != null && packageCollider.enabled && packageCollider.OverlapPoint(worldPoint))
            {
                return true;
            }

            if (spriteRenderer == null || spriteRenderer.sprite == null) return false;

            Bounds bounds = spriteRenderer.bounds;
            Vector3 point = new Vector3(worldPoint.x, worldPoint.y, bounds.center.z);
            return bounds.Contains(point);
        }

        private static Vector3 GetMouseWorldPos(Camera cam, Mouse mouse)
        {
            Vector2 screen = mouse.position.ReadValue();
            float depth = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world.z = 0f;
            return world;
        }

        private Guests.Guest FindClosestGuest()
        {
            Guests.Guest[] allGuests = Object.FindObjectsByType<Guests.Guest>(FindObjectsInactive.Exclude);
            foreach (Guests.Guest guest in allGuests)
            {
                float distance = Vector2.Distance(transform.position, guest.transform.position);
                if (distance <= deliveryRadius)
                {
                    return guest;
                }
            }
            return null;
        }

        private void UpdateHoveredGuestHighlight()
        {
            Guests.Guest guest = FindClosestGuest();
            Guests.Guest[] allGuests = Object.FindObjectsByType<Guests.Guest>(FindObjectsInactive.Exclude);
            foreach (Guests.Guest g in allGuests)
            {
                g.SetHighlight(g == guest);
            }
        }

        private void DeliverPackage(Guests.Guest guest)
        {
            isDelivered = true;

            transform.SetParent(null);
            spriteRenderer.sortingOrder = throwOrder;

            Collider2D[] colliders = GetComponents<Collider2D>();
            foreach (Collider2D col in colliders)
            {
                col.enabled = false;
            }

            string scolding = BuildScoldingMessage();
            bool hasProblem = !string.IsNullOrEmpty(scolding);
            bool tutorial = Tutorial.TutorialManager.IsTutorialActive;

            if (!tutorial)
            {
                GameEvents.RaisePackageDelivered(new GameEvents.DeliveryInfo
                {
                    FoundForbidden = CountRemovedForbidden(),
                    CorrectBox = !hasProblem,
                    HasProblem = hasProblem,
                    Scolding = scolding
                });
            }

            guest.ReceivePackageAndLeave(sayThanks: !hasProblem && !tutorial);

            StopAllCoroutines();
            StartCoroutine(DropAndPassThroughRoutine());
        }

        private static int CountRemovedForbidden()
        {
            IReadOnlyList<Handler.RemovedContent> removed = Handler.RemovedContents;
            int count = 0;

            for (int i = 0; i < removed.Count; i++)
            {
                if (!removed[i].IsAllowed) count++;
            }

            return count;
        }

        private static string BuildScoldingMessage()
        {
            string forbiddenLeft = null;
            string allowedRemoved = null;

            IReadOnlyList<Sweets.DraggableSweet> contents = Handler.CurrentContents;

            for (int i = 0; i < contents.Count; i++)
            {
                Sweets.DraggableSweet sweet = contents[i];
                if (sweet == null || sweet.IsAllowed || forbiddenLeft != null) continue;
                forbiddenLeft = sweet.ItemName;
            }

            IReadOnlyList<Handler.RemovedContent> removed = Handler.RemovedContents;

            for (int i = 0; i < removed.Count; i++)
            {
                Handler.RemovedContent item = removed[i];
                if (!item.IsAllowed) continue;
                if (Sweets.DaySchedule.IsDiabetic(item.ItemId)) continue;

                if (allowedRemoved == null) allowedRemoved = item.Name;
            }

            string limitProblem = BuildLimitProblem(contents, removed);
            if (limitProblem != null) return limitProblem;

            if (forbiddenLeft != null)
            {
                return string.Format(Sweets.DaySchedule.Messages.forbiddenLeft, DisplayName(forbiddenLeft));
            }

            if (allowedRemoved != null)
            {
                return string.Format(Sweets.DaySchedule.Messages.allowedRemoved, DisplayName(allowedRemoved));
            }

            return null;
        }

        private static string BuildLimitProblem(
            IReadOnlyList<Sweets.DraggableSweet> contents,
            IReadOnlyList<Handler.RemovedContent> removed)
        {
            int day = Mathf.Max(1, GameState.dayNumber);
            Sweets.DaySchedule.Initialize();

            Dictionary<string, int> current = new Dictionary<string, int>();
            Dictionary<string, int> taken = new Dictionary<string, int>();

            for (int i = 0; i < contents.Count; i++)
            {
                Sweets.DraggableSweet sweet = contents[i];
                if (sweet == null || string.IsNullOrWhiteSpace(sweet.ItemId)) continue;
                current.TryGetValue(sweet.ItemId, out int value);
                current[sweet.ItemId] = value + 1;
            }

            for (int i = 0; i < removed.Count; i++)
            {
                Handler.RemovedContent item = removed[i];
                if (string.IsNullOrWhiteSpace(item.ItemId)) continue;
                taken.TryGetValue(item.ItemId, out int value);
                taken[item.ItemId] = value + 1;
            }

            IReadOnlyList<Sweets.DaySchedule.ItemDef> all = Sweets.DaySchedule.AllItems;

            for (int i = 0; i < all.Count; i++)
            {
                Sweets.DaySchedule.ItemDef def = all[i];
                if (def == null) continue;

                int limit = Sweets.DaySchedule.GetLimit(day, def.Id);
                if (limit <= 0) continue;

                current.TryGetValue(def.Id, out int currentCount);
                taken.TryGetValue(def.Id, out int removedCount);
                int total = currentCount + removedCount;
                int allowedRemoval = Mathf.Max(0, total - limit);

                if (removedCount > allowedRemoval)
                {
                    return string.Format(Sweets.DaySchedule.Messages.limitRemoved, def.DisplayName, limit);
                }

                if (currentCount > limit)
                {
                    return string.Format(Sweets.DaySchedule.Messages.limitLeft, def.DisplayName, currentCount, limit);
                }
            }

            return null;
        }

        private static string DisplayName(string itemName)
        {
            return string.IsNullOrWhiteSpace(itemName) ? "предмет" : itemName;
        }

        private IEnumerator DropAndPassThroughRoutine()
        {
            spriteRenderer.sortingOrder = throwOrder;
            float currentSpeed = 0f;
            float fallGravity = 45f;

            while (transform.position.y > -15f)
            {
                currentSpeed += fallGravity * Time.deltaTime;
                transform.position += Vector3.down * currentSpeed * Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator FallRoutine(Vector2 targetPosition)
        {
            Vector3 startPos = transform.position;
            Vector3 endPos = new Vector3(targetPosition.x, targetPosition.y, startPos.z);

            float totalDistance = Vector2.Distance(startPos, targetPosition);
            float currentSpeed = 0f;
            float distanceTravelled = 0f;

            float startAngle = Random.Range(-maxStartTilt, maxStartTilt);

            while (distanceTravelled < totalDistance)
            {
                currentSpeed += gravity * Time.deltaTime;
                distanceTravelled += currentSpeed * Time.deltaTime;

                float t = totalDistance > 0.001f ? Mathf.Clamp01(distanceTravelled / totalDistance) : 1f;
                transform.position = Vector3.Lerp(startPos, endPos, t);

                float currentAngle = Mathf.Lerp(startAngle, 0f, t);
                transform.rotation = Quaternion.Euler(0f, 0f, currentAngle);

                yield return null;
            }

            transform.position = endPos;
            transform.rotation = Quaternion.identity;

            if (!isDelivered) spriteRenderer.sortingOrder = dragOrder;

            if (bounceOnLand && bounceDur > 0f)
            {
                float elapsed = 0f;
                while (elapsed < bounceDur)
                {
                    if (isDelivered) yield break;

                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / bounceDur);

                    float hopOffset = Mathf.Sin(t * Mathf.PI) * bounceH;
                    transform.position = endPos + Vector3.up * hopOffset;

                    float squash = (1f - t) * squashPower;
                    transform.localScale = new Vector3(
                        originalScale.x * (1f + squash),
                        originalScale.y * (1f - squash),
                        originalScale.z
                    );

                    yield return null;
                }
            }

            if (!isDelivered)
            {
                transform.position = endPos;
                transform.localScale = originalScale;
            }
        }
    }
}
