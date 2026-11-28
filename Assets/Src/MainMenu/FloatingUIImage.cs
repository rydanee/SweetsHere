using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    [RequireComponent(typeof(RectTransform))]
    public class FloatingUIImage : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private float bobAmplitudeMin = 10f;
        [SerializeField] private float bobAmplitudeMax = 26f;
        [SerializeField] private float bobSpeedMin = 0.35f;
        [SerializeField] private float bobSpeedMax = 0.8f;

        [SerializeField] private float driftAmplitudeMin = 5f;
        [SerializeField] private float driftAmplitudeMax = 18f;
        [SerializeField] private float driftSpeedMin = 0.2f;
        [SerializeField] private float driftSpeedMax = 0.5f;

        [SerializeField] private float rotationAmplitudeMin = 4f;
        [SerializeField] private float rotationAmplitudeMax = 12f;
        [SerializeField] private float rotationSpeedMin = 0.25f;
        [SerializeField] private float rotationSpeedMax = 0.7f;

        [SerializeField] private float linearDamping = 4.5f;
        [SerializeField] private float angularDamping = 3.5f;
        [SerializeField] private float restitution = 0.35f;
        [SerializeField] private float stopSpeed = 12f;
        [SerializeField] private float stopAngularSpeed = 12f;
        [SerializeField] private float maxSpeed = 2500f;
        [SerializeField] private float maxAngularSpeed = 1080f;
        [SerializeField] private float dragVelocitySmoothing = 0.35f;
        [SerializeField] private float floatResumeSpeed = 2f;

        [SerializeField] private float torqueGain = 0.02f;
        [SerializeField] private float dragAngularDamping = 6f;
        [SerializeField] private float minOrbitRadius = 18f;

        private enum State
        {
            Floating,
            Dragging,
            Inertia
        }

        private RectTransform rect;
        private State state = State.Floating;

        private Vector2 basePosition;
        private Quaternion baseRotation;
        private float floatWeight = 1f;

        private float bobAmplitude;
        private float bobSpeed;
        private float driftAmplitude;
        private float driftSpeed;
        private float rotationAmplitude;
        private float rotationSpeed;
        private float phase;

        private Vector2 velocity;
        private float angularVelocity;
        private Vector2 pivot;
        private Vector2 lastPivot;
        private Vector2 lastCenter;
        private Vector2 grabOffset;
        private Quaternion grabRotation;
        private float orbitAngle;
        private float orbitVelocity;
        private Vector2 frameDragDelta;

        private void Start()
        {
            rect = (RectTransform)transform;
            basePosition = rect.anchoredPosition;
            baseRotation = rect.localRotation;
            phase = Random.value * Mathf.PI * 2f;

            bobAmplitude = Random.Range(bobAmplitudeMin, bobAmplitudeMax);
            bobSpeed = Random.Range(bobSpeedMin, bobSpeedMax);
            driftAmplitude = Random.Range(driftAmplitudeMin, driftAmplitudeMax);
            driftSpeed = Random.Range(driftSpeedMin, driftSpeedMax);
            rotationAmplitude = Random.Range(rotationAmplitudeMin, rotationAmplitudeMax);
            rotationSpeed = Random.Range(rotationSpeedMin, rotationSpeedMax);
        }

        private void Update()
        {
            if (rect == null) return;

            switch (state)
            {
                case State.Floating:
                    UpdateFloating();
                    break;
                case State.Dragging:
                    UpdateDragging();
                    break;
                case State.Inertia:
                    UpdateInertia();
                    break;
            }
        }

        private void UpdateFloating()
        {
            floatWeight = Mathf.MoveTowards(floatWeight, 1f, Time.unscaledDeltaTime * floatResumeSpeed);

            if (floatWeight <= 0f)
            {
                rect.anchoredPosition = basePosition;
                rect.localRotation = baseRotation;
                return;
            }

            float time = Time.unscaledTime;
            float x = Mathf.Sin(time * driftSpeed + phase) * driftAmplitude
                + Mathf.Sin(time * bobSpeed * 0.41f + phase * 1.9f) * driftAmplitude * 0.4f;
            float y = Mathf.Sin(time * bobSpeed + phase * 1.3f) * bobAmplitude;

            rect.anchoredPosition = basePosition + new Vector2(x, y) * floatWeight;
            rect.localRotation = baseRotation * Quaternion.Euler(0f, 0f,
                Mathf.Sin(time * rotationSpeed + phase * 0.7f) * rotationAmplitude * floatWeight);
        }

        private void UpdateDragging()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt <= 0f) return;

            Vector2 pivotDelta = pivot - lastPivot;
            lastPivot = pivot;
            frameDragDelta += pivotDelta;

            Vector2 force = frameDragDelta / dt;
            Vector2 lever = Rotate(grabOffset, orbitAngle);
            float torque = lever.x * force.y - lever.y * force.x;

            orbitVelocity += torque * torqueGain * dt;
            orbitVelocity *= Mathf.Exp(-dragAngularDamping * dt);
            orbitVelocity = Mathf.Clamp(orbitVelocity, -maxAngularSpeed, maxAngularSpeed);
            orbitAngle += orbitVelocity * dt;

            Vector2 center = pivot - Rotate(grabOffset, orbitAngle);
            rect.anchoredPosition = center;
            ClampToParent();
            center = rect.anchoredPosition;
            rect.localRotation = grabRotation * Quaternion.Euler(0f, 0f, orbitAngle);

            Vector2 instantaneous = (center - lastCenter) / dt;
            velocity = Vector2.Lerp(velocity, instantaneous, dragVelocitySmoothing);
            velocity = Vector2.ClampMagnitude(velocity, maxSpeed);
            lastCenter = center;

            angularVelocity = orbitVelocity;
            frameDragDelta = Vector2.zero;
        }

        private void UpdateInertia()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            velocity *= Mathf.Exp(-linearDamping * dt);
            Vector2 next = rect.anchoredPosition + velocity * dt;

            if (GetParentLimits(out float maxX, out float maxY))
            {
                if (next.x > maxX)
                {
                    next.x = maxX;
                    velocity.x = -Mathf.Abs(velocity.x) * restitution;
                }
                else if (next.x < -maxX)
                {
                    next.x = -maxX;
                    velocity.x = Mathf.Abs(velocity.x) * restitution;
                }

                if (next.y > maxY)
                {
                    next.y = maxY;
                    velocity.y = -Mathf.Abs(velocity.y) * restitution;
                }
                else if (next.y < -maxY)
                {
                    next.y = -maxY;
                    velocity.y = Mathf.Abs(velocity.y) * restitution;
                }
            }

            rect.anchoredPosition = next;
            rect.localRotation = rect.localRotation * Quaternion.Euler(0f, 0f, angularVelocity * dt);

            angularVelocity *= Mathf.Exp(-angularDamping * dt);

            if (velocity.sqrMagnitude <= stopSpeed * stopSpeed && Mathf.Abs(angularVelocity) <= stopAngularSpeed)
            {
                Land();
            }
        }

        private void Land()
        {
            state = State.Floating;
            basePosition = rect.anchoredPosition;
            baseRotation = rect.localRotation;
            floatWeight = 0f;
            velocity = Vector2.zero;
            angularVelocity = 0f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            state = State.Dragging;
            velocity = Vector2.zero;
            angularVelocity = 0f;
            orbitVelocity = 0f;
            orbitAngle = 0f;
            frameDragDelta = Vector2.zero;

            if (!TryGetLocalPoint(eventData, out pivot)) return;
            lastPivot = pivot;
            lastCenter = rect.anchoredPosition;
            grabRotation = rect.localRotation;

            if (TryGetCandyLocalPoint(eventData, out Vector2 candyPoint))
            {
                grabOffset = grabRotation * ((Vector3)candyPoint * Mathf.Abs(rect.localScale.x));
            }
            else
            {
                grabOffset = Vector2.zero;
            }

            if (grabOffset.sqrMagnitude < minOrbitRadius * minOrbitRadius)
            {
                Vector2 direction = grabOffset.sqrMagnitude > 0.0001f
                    ? grabOffset.normalized
                    : Vector2.right;
                grabOffset = direction * minOrbitRadius;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (state != State.Dragging || rect == null) return;
            if (TryGetLocalPoint(eventData, out Vector2 localPoint))
            {
                pivot = localPoint;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (state != State.Dragging) return;

            velocity = Vector2.ClampMagnitude(velocity, maxSpeed);
            angularVelocity = Mathf.Clamp(angularVelocity, -maxAngularSpeed, maxAngularSpeed);

            if (velocity.sqrMagnitude <= stopSpeed * stopSpeed
                && Mathf.Abs(angularVelocity) <= stopAngularSpeed)
            {
                Land();
            }
            else
            {
                state = State.Inertia;
            }
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }

        private bool TryGetLocalPoint(PointerEventData eventData, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (rect == null || rect.parent is not RectTransform parentRect) return false;

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, GetEventCamera(), out localPoint);
        }

        private bool TryGetCandyLocalPoint(PointerEventData eventData, out Vector2 localPoint)
        {
            if (rect == null)
            {
                localPoint = Vector2.zero;
                return false;
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, GetEventCamera(), out localPoint);
        }

        private Camera GetEventCamera()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
        }

        private bool GetParentLimits(out float maxX, out float maxY)
        {
            maxX = 0f;
            maxY = 0f;

            if (rect == null || rect.parent is not RectTransform parentRect) return false;

            float halfWidth = rect.rect.width * Mathf.Abs(rect.localScale.x) * 0.5f;
            float halfHeight = rect.rect.height * Mathf.Abs(rect.localScale.y) * 0.5f;

            maxX = Mathf.Max(0f, parentRect.rect.width * 0.5f - halfWidth);
            maxY = Mathf.Max(0f, parentRect.rect.height * 0.5f - halfHeight);
            return true;
        }

        private void ClampToParent()
        {
            if (!GetParentLimits(out float maxX, out float maxY)) return;

            Vector2 position = rect.anchoredPosition;
            rect.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, -maxX, maxX),
                Mathf.Clamp(position.y, -maxY, maxY));
        }
    }
}
