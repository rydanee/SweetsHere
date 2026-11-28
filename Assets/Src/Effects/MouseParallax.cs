using UnityEngine;
using UnityEngine.InputSystem;

namespace Effects
{
    [RequireComponent(typeof(Camera))]
    public class MouseParallax : MonoBehaviour
    {
        [Tooltip("Максимальное смещение камеры в мировых единицах.")]
        [SerializeField] private float maxOffset = 0.22f;
        [Tooltip("Время сглаживания. Чем больше, тем плавнее и ленивее движение.")]
        [SerializeField] private float smoothTime = 0.25f;
        [Tooltip("Если включено, картинка визуально следует за мышкой; если выключено — экран/камера двигается в сторону мышки.")]
        [SerializeField] private bool contentFollowsMouse = false;
        [Tooltip("Объект, чьи границы нельзя выпускать за край экрана (обычно фон).")]
        [SerializeField] private string coverObjectName = "BackGround";

        private Camera cam;
        private Vector3 basePosition;
        private Vector3 currentOffset;
        private Vector3 velocity;
        private Bounds coverBounds;
        private bool hasCover;

        private float shakeTimeLeft;
        private float shakeDuration;
        private float shakeStrength;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            basePosition = transform.localPosition;

            GameObject cover = GameObject.Find(coverObjectName);
            if (cover != null && cover.TryGetComponent(out SpriteRenderer renderer))
            {
                coverBounds = renderer.bounds;
                hasCover = true;
            }
        }

        public void Shake(float strength, float duration)
        {
            shakeStrength = strength;
            shakeDuration = Mathf.Max(0.0001f, duration);
            shakeTimeLeft = shakeDuration;
        }

        private void LateUpdate()
        {
            Vector3 target = Vector3.zero;

            if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 screen = Mouse.current.position.ReadValue();
                float nx = Mathf.Clamp(screen.x / Screen.width * 2f - 1f, -1f, 1f);
                float ny = Mathf.Clamp(screen.y / Screen.height * 2f - 1f, -1f, 1f);

                float direction = contentFollowsMouse ? -1f : 1f;
                target = new Vector3(nx, ny, 0f) * (maxOffset * direction);
            }

            if (hasCover && cam != null)
            {
                float halfHeight = cam.orthographicSize;
                float halfWidth = halfHeight * cam.aspect;

                float minX = coverBounds.min.x + halfWidth - basePosition.x;
                float maxX = coverBounds.max.x - halfWidth - basePosition.x;
                float minY = coverBounds.min.y + halfHeight - basePosition.y;
                float maxY = coverBounds.max.y - halfHeight - basePosition.y;

                target.x = minX <= maxX ? Mathf.Clamp(target.x, minX, maxX) : 0f;
                target.y = minY <= maxY ? Mathf.Clamp(target.y, minY, maxY) : 0f;
            }

            currentOffset = Vector3.SmoothDamp(currentOffset, target, ref velocity, smoothTime);

            Vector3 shakeOffset = Vector3.zero;
            if (shakeTimeLeft > 0f)
            {
                shakeTimeLeft = Mathf.Max(0f, shakeTimeLeft - Time.unscaledDeltaTime);
                float damp = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
                damp *= damp;

                Vector2 random = Random.insideUnitCircle * (shakeStrength * damp);
                shakeOffset = new Vector3(random.x, random.y, 0f);
            }

            transform.localPosition = basePosition + currentOffset + shakeOffset;
        }
    }
}
