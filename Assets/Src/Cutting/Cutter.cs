using System.Collections.Generic;
using Packages;
using UnityEngine;

namespace Cutting
{
    public static class Cutter
    {
        private struct CutRecord
        {
            public Vector2 start;
            public Vector2 end;
        }

        private static readonly Dictionary<GameObject, CutRecord> cutRecords = new Dictionary<GameObject, CutRecord>();
        public static event System.Action OnObjectCut;

        public static bool TryGetCutRecord(GameObject target, out Vector2 start, out Vector2 end)
        {
            if (!ReferenceEquals(target, null) && cutRecords.TryGetValue(target, out CutRecord record))
            {
                start = record.start;
                end = record.end;
                return true;
            }

            start = Vector2.zero;
            end = Vector2.zero;
            return false;
        }

        public static void ClearCutRecords()
        {
            cutRecords.Clear();
        }

        public static void CutAlongLine(
            GameObject target,
            Vector2 worldStart,
            Vector2 worldEnd,
            float cutPower = 2f,
            int minPixels = 25)
        {
            if (target == null) return;

            SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            Sprite original = sr.sprite;
            Texture2D srcTex = original.texture;
            Rect rect = original.rect;
            float ppu = original.pixelsPerUnit;

            int width = Mathf.RoundToInt(rect.width);
            int height = Mathf.RoundToInt(rect.height);
            int startX = Mathf.RoundToInt(rect.x);
            int beginY = Mathf.RoundToInt(rect.y);

            Vector2 localStart = target.transform.InverseTransformPoint(worldStart);
            Vector2 localEnd = target.transform.InverseTransformPoint(worldEnd);

            Vector2 pivot = original.pivot;
            Vector2 texLineStart = localStart * ppu + pivot;
            Vector2 texLineEnd = localEnd * ppu + pivot;

            Vector2 lineDir = (texLineEnd - texLineStart).normalized;
            if (lineDir.sqrMagnitude < 0.0001f) return;

            Vector2 cutNormal = new Vector2(-lineDir.y, lineDir.x);

            Color[] originalPixels = srcTex.GetPixels(startX, beginY, width, height);
            Color[] pixelsA = new Color[originalPixels.Length];
            Color[] pixelsB = new Color[originalPixels.Length];

            int countA = 0;
            int countB = 0;

            int minXA = width, maxXA = 0, minYA = height, maxYA = 0;
            int minXB = width, maxXB = 0, minYB = height, maxYB = 0;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int idx = y * width + x;
                    Color c = originalPixels[idx];

                    if (c.a <= 0.01f) continue;

                    Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) - texLineStart;
                    if (Vector2.Dot(offset, cutNormal) >= 0f)
                    {
                        pixelsA[idx] = c;
                        countA++;
                        if (x < minXA) minXA = x;
                        if (x > maxXA) maxXA = x;
                        if (y < minYA) minYA = y;
                        if (y > maxYA) maxYA = y;
                    }
                    else
                    {
                        pixelsB[idx] = c;
                        countB++;
                        if (x < minXB) minXB = x;
                        if (x > maxXB) maxXB = x;
                        if (y < minYB) minYB = y;
                        if (y > maxYB) maxYB = y;
                    }
                }
            }

            if (countA < minPixels || countB < minPixels) return;

            int widthA = maxXA - minXA + 1;
            int heightA = maxYA - minYA + 1;
            int widthB = maxXB - minXB + 1;
            int heightB = maxYB - minYB + 1;

            if (widthA < 3 || heightA < 3 || widthB < 3 || heightB < 3) return;

            cutRecords[target] = new CutRecord { start = worldStart, end = worldEnd };
            MoodSystem.AddCut();

            Sprite spriteA = BuildHalfSprite(pixelsA, width, height, ppu, srcTex.filterMode);
            Sprite spriteB = BuildHalfSprite(pixelsB, width, height, ppu, srcTex.filterMode);

            Vector2 worldDir = (worldEnd - worldStart).normalized;
            Vector2 worldPushDir = new Vector2(-worldDir.y, worldDir.x);

            SpawnHalf(target, "Half_A", spriteA, worldPushDir, cutPower, sr);
            SpawnHalf(target, "Half_B", spriteB, -worldPushDir, cutPower, sr);

            OnObjectCut?.Invoke();

            var looseSweet = target.GetComponent<Sweets.DraggableSweet>();
            var targetCuttable = target.GetComponent<CuttableObject>();
            if (looseSweet != null && (targetCuttable == null || targetCuttable.contentItems.Count == 0))
            {
                Handler.RegisterRemovedContent(looseSweet);
            }

            Object.Destroy(target);
        }

        private static Sprite BuildHalfSprite(Color[] pixels, int width, int height, float ppu, FilterMode filterMode)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = filterMode;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ppu);
        }

        private static void SpawnHalf(GameObject originalObj, string suffix, Sprite halfSprite, Vector2 pushDir, float force, SpriteRenderer originalSr)
        {
            GameObject halfObj = new GameObject($"{originalObj.name}_{suffix}");

            halfObj.transform.SetParent(originalObj.transform.parent, false);
            halfObj.transform.localPosition = originalObj.transform.localPosition;
            halfObj.transform.localRotation = originalObj.transform.localRotation;
            halfObj.transform.localScale = originalObj.transform.localScale;

            halfObj.transform.position += (Vector3)(pushDir * 0.05f);

            halfObj.tag = originalObj.tag;
            halfObj.layer = originalObj.layer;

            SpriteRenderer sr = halfObj.AddComponent<SpriteRenderer>();
            sr.sprite = halfSprite;
            sr.color = originalSr.color;
            sr.sortingLayerID = originalSr.sortingLayerID;
            sr.sortingOrder = originalSr.sortingOrder;

            halfObj.AddComponent<PolygonCollider2D>();

            Rigidbody2D rb = halfObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 8f;
            rb.angularDamping = 6f;
            rb.constraints = RigidbodyConstraints2D.None;

            HandDragger dragger = halfObj.AddComponent<HandDragger>();
            Transform area = originalObj.transform.parent;
            if (area != null && area.name == "ItemsRoot" && area.parent != null)
            {
                area = area.parent;
            }
            dragger.Initialize(area);

            if (force > 0f)
            {
                rb.AddForce(pushDir * force, ForceMode2D.Impulse);
                rb.AddTorque((pushDir.x + pushDir.y) * force * 0.15f, ForceMode2D.Impulse);
            }
        }
    }
}