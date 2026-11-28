using UnityEngine;

namespace Tooling
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class ToolSelectionButton : MonoBehaviour
    {
        public Tools toolType = Tools.HAND;

        public Sprite sprNormal;

        public Sprite sprOutline;

        [TextArea(1, 4)]
        public string toolDesc = "";

        private SpriteRenderer spriteRenderer;
        private bool hovered;
        private bool selected;

        public Tools Tool => toolType;
        public string Description => toolDesc;

        public void Initialize()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (sprNormal == null && spriteRenderer != null)
            {
                sprNormal = spriteRenderer.sprite;
            }

            ApplySprite();
        }

        public bool IsPointerOver(Vector3 worldPoint)
        {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return false;

            Bounds bounds = spriteRenderer.bounds;
            Vector3 point = new Vector3(worldPoint.x, worldPoint.y, bounds.center.z);
            return bounds.Contains(point);
        }

        public void SetHovered(bool value)
        {
            if (hovered == value) return;

            hovered = value;
            ApplySprite();
        }

        public void SetSelected(bool value)
        {
            if (selected == value) return;

            selected = value;
            ApplySprite();
        }

        private void ApplySprite()
        {
            if (spriteRenderer == null) return;

            Sprite target = (hovered || selected) && sprOutline != null
                ? sprOutline
                : sprNormal;

            if (target != null) spriteRenderer.sprite = target;
        }
    }
}
