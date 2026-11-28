using UnityEngine;
using UnityEngine.InputSystem;

namespace Cutting
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class HandDragger : MonoBehaviour
    {
        [SerializeField] private float boundsPad = 0.02f;
        [SerializeField] private bool keepInside = true;

        [SerializeField] private float spinInertia = 90f;
        [SerializeField] private float spinDamping = 3.5f;
        [SerializeField] private float maxSpin = 720f;

        private SpriteRenderer spriteRenderer;
        private SpriteRenderer areaRenderer;
        private Rigidbody2D body;

        private bool isDragging;
        private Vector3 dragOffset;
        private float angularVelocity;

        public void Initialize(Transform area)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            areaRenderer = area != null ? area.GetComponent<SpriteRenderer>() : null;
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            if (GameState.deskState != Interaction.DeskState.CUTTING
                || GameState.selectedTool != Tools.HAND
                || Mouse.current == null)
            {
                if (isDragging) StopDragging();
                angularVelocity = 0f;
                return;
            }

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 mouseWorld = GetMouseWorld();

            bool overItem = IsPointerOver(mouseWorld);

            if (!isDragging
                && overItem
                && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (Tooling.ToolSystem.IsPointerOverButton(mouseWorld)) return;
                if (Sweets.DraggableSweet.PointerOverFoundSweet(mouseWorld)) return;

                isDragging = true;
                dragOffset = transform.position - mouseWorld;

                if (body != null) body.simulated = false;
            }

            if (isDragging && Mouse.current.leftButton.isPressed)
            {
                Vector3 target = mouseWorld + dragOffset;
                target.z = transform.position.z;

                Vector3 newPosition = keepInside ? ClampToArea(target) : target;
                Vector3 delta = newPosition - transform.position;
                transform.position = newPosition;

                float torque = (dragOffset.x * delta.y - dragOffset.y * delta.x) / dt;
                float targetSpin = Mathf.Clamp(torque * spinInertia, -maxSpin, maxSpin);
                angularVelocity = Mathf.Lerp(
                    angularVelocity, targetSpin, 1f - Mathf.Exp(-10f * dt));
                transform.Rotate(0f, 0f, angularVelocity * dt);
                return;
            }

            if (isDragging && !Mouse.current.leftButton.isPressed)
            {
                StopDragging();
            }

            ApplyInertiaSpin(dt);
        }

        private void StopDragging()
        {
            isDragging = false;

            if (body != null)
            {
                body.simulated = true;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = angularVelocity;
            }
        }

        private void ApplyInertiaSpin(float dt)
        {
            if (body != null && body.simulated)
            {
                angularVelocity = 0f;
                return;
            }

            if (Mathf.Abs(angularVelocity) > 0.05f)
            {
                transform.Rotate(0f, 0f, angularVelocity * dt);
            }

            angularVelocity *= Mathf.Exp(-spinDamping * dt);
            if (Mathf.Abs(angularVelocity) < 0.05f) angularVelocity = 0f;
        }

        private bool IsPointerOver(Vector3 worldPoint)
        {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return false;

            Bounds bounds = spriteRenderer.bounds;
            Vector3 point = new Vector3(worldPoint.x, worldPoint.y, bounds.center.z);
            return bounds.Contains(point);
        }

        private Vector3 ClampToArea(Vector3 target)
        {
            if (areaRenderer == null || areaRenderer.sprite == null) return target;
            if (spriteRenderer == null || spriteRenderer.sprite == null) return target;

            Bounds area = areaRenderer.bounds;
            Bounds item = spriteRenderer.bounds;

            float halfWidth = item.extents.x;
            float halfHeight = item.extents.y;

            float minX = area.min.x + halfWidth + boundsPad;
            float maxX = area.max.x - halfWidth - boundsPad;
            float minY = area.min.y + halfHeight + boundsPad;
            float maxY = area.max.y - halfHeight - boundsPad;

            target.x = minX <= maxX ? Mathf.Clamp(target.x, minX, maxX) : area.center.x;
            target.y = minY <= maxY ? Mathf.Clamp(target.y, minY, maxY) : area.center.y;
            target.z = transform.position.z;

            return target;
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
}
