using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MainMenuCandies : MonoBehaviour
    {
        [SerializeField] private Sprite candySprite;
        [SerializeField, Min(0)] private int minCount = 4;
        [SerializeField, Min(0)] private int maxCount = 5;
        [SerializeField] private Vector2 scaleRange = new Vector2(2f, 3f);
        [SerializeField] private Vector2Int gridSize = new Vector2Int(3, 2);
        [SerializeField] private float edgePadding = 40f;
        [SerializeField, Range(0f, 1f)] private float alpha = 0.9f;

        private void Start()
        {
            if (candySprite == null) return;

            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            yield return null;

            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            if (canvas == null) yield break;

            Canvas.ForceUpdateCanvases();

            RectTransform canvasRect = canvas.GetComponent<RectTransform>();
            if (canvasRect == null) yield break;

            float width = canvasRect.rect.width;
            float height = canvasRect.rect.height;

            if (width < 1f || height < 1f)
            {
                float scaleFactor = canvas.scaleFactor > 0.0001f ? canvas.scaleFactor : 1f;
                width = Screen.width / scaleFactor;
                height = Screen.height / scaleFactor;
            }

            int min = Mathf.Min(minCount, maxCount);
            int max = Mathf.Max(minCount, maxCount);
            int count = Random.Range(min, max + 1);

            int columns = Mathf.Max(1, gridSize.x);
            int rows = Mathf.Max(1, gridSize.y);
            int cellCount = columns * rows;

            List<int> availableCells = new List<int>(cellCount);
            for (int i = 0; i < cellCount; i++) availableCells.Add(i);

            for (int i = 0; i < count; i++)
            {
                if (availableCells.Count == 0) break;

                int pick = Random.Range(0, availableCells.Count);
                int cellIndex = availableCells[pick];
                availableCells.RemoveAt(pick);

                SpawnCandy(canvas.transform, width, height, columns, rows, cellIndex, i);
            }
        }

        private void SpawnCandy(Transform parent, float width, float height, int columns, int rows, int cellIndex, int index)
        {
            GameObject candyObject = new GameObject($"FloatingCandy_{index}",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(FloatingUIImage));

            RectTransform rect = candyObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(0);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(candySprite.rect.width, candySprite.rect.height);

            Image image = candyObject.GetComponent<Image>();
            image.sprite = candySprite;
            image.raycastTarget = true;
            image.preserveAspect = true;
            image.color = new Color(1f, 1f, 1f, alpha);

            float scale = Random.Range(scaleRange.x, scaleRange.y);
            rect.localScale = Vector3.one * scale;

            float halfCandyWidth = candySprite.rect.width * scale * 0.5f;
            float halfCandyHeight = candySprite.rect.height * scale * 0.5f;

            float usableWidth = Mathf.Max(1f, width - edgePadding * 2f);
            float usableHeight = Mathf.Max(1f, height - edgePadding * 2f);
            float cellWidth = usableWidth / columns;
            float cellHeight = usableHeight / rows;

            int column = cellIndex % columns;
            int row = cellIndex / columns;

            float centerX = -width * 0.5f + edgePadding + cellWidth * (column + 0.5f);
            float centerY = -height * 0.5f + edgePadding + cellHeight * (row + 0.5f);

            float jitterX = Mathf.Max(0f, cellWidth * 0.5f - halfCandyWidth - 4f);
            float jitterY = Mathf.Max(0f, cellHeight * 0.5f - halfCandyHeight - 4f);

            rect.anchoredPosition = new Vector2(
                centerX + Random.Range(-jitterX, jitterX),
                centerY + Random.Range(-jitterY, jitterY));
        }
    }
}
