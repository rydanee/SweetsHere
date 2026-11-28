using System;
using System.Collections;
using System.Collections.Generic;
using Cutting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Interaction
{
    public class Menu : MonoBehaviour
    {
        [SerializeField] private Vector3 hiddenPos = new Vector3(0f, 800f);
        [SerializeField] private Vector3 shownPos = new Vector3(0f, 0f);

        [SerializeField] private float dur = 0.3f;
        [NonSerialized] private Mouse mouse;
        [NonSerialized] public Collider2D lastHighlighted;
        [SerializeField] public Sprite okOutline;
        [SerializeField] public Sprite okButton;

        [SerializeField] private GameObject objPrefab;
        [SerializeField] private Color initColor = Color.black;
        [SerializeField] private float colorFadeDur = 0.5f;

        [SerializeField, Range(0f, 0.4f)] private float spawnEdgePad = 0.18f;

        [SerializeField] private float containerPad = 0.28f;

        private const int PlacementAttempts = 80;
        private const int OpacityGridSize = 5;
        private const float OpacityThreshold = 0.9f;

        private Coroutine moveCoroutine;
        private Coroutine colorCoroutine;
        private GameObject currentSweet;
        private Transform currentItemsRoot;
        private readonly List<GameObject> currentContainers = new List<GameObject>();
        private readonly List<GameObject> currentSweets = new List<GameObject>();
        private bool isMenuOpen = false;

        private struct PreparedItem
        {
            public SweetEntry Entry;
            public bool IsContainer;
            public SweetEntry Hidden;
        }

        private readonly List<PreparedItem> preparedItems = new List<PreparedItem>();
        private bool contentsPrepared;

        public static void ResetForNewPackage()
        {
            Menu menu = GameServices.Current.Menu;
            if (menu == null) return;

            menu.contentsPrepared = false;
            menu.preparedItems.Clear();
        }

        public static bool IsOpen { get; private set; }

        public void ToggleMenu()
        {
            if (Packages.Package.IsAnyPackageDragging) return;

            isMenuOpen = !isMenuOpen;
            IsOpen = isMenuOpen;

            if (isMenuOpen)
            {
                if (!gameObject.activeSelf)
                {
                    transform.localPosition = new Vector3(hiddenPos.x, hiddenPos.y, transform.localPosition.z);
                    gameObject.SetActive(true);
                }

                if (!contentsPrepared)
                {
                    PreparePackageContents(Mathf.Max(1, GameState.dayNumber));
                    SpawnPreparedContents();
                    contentsPrepared = true;
                }
            }

            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
            }

            if (colorCoroutine != null)
            {
                StopCoroutine(colorCoroutine);
            }

            moveCoroutine = StartCoroutine(AnimateMenu());
        }

        private IEnumerator AnimateMenu()
        {
            float elapsedTime = 0f;

            while (elapsedTime < dur)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / dur);

                float tMinus1 = t - 1f;
                float curve = 1f + Mathf.Pow(tMinus1, 3f);

                if (isMenuOpen)
                {
                    transform.localPosition = Vector3.LerpUnclamped(hiddenPos, shownPos, curve);
                }
                else
                {
                    transform.localPosition = Vector3.LerpUnclamped(shownPos, hiddenPos, curve);
                }

                yield return null;
            }

            transform.localPosition = isMenuOpen ? shownPos : hiddenPos;
            moveCoroutine = null;

            if (isMenuOpen)
            {
                if (currentContainers.Count > 0)
                {
                    Color originalColor = objPrefab.GetComponent<SpriteRenderer>().color;
                    colorCoroutine = StartCoroutine(FadeContainersColorRoutine(originalColor));
                }
                else
                {
                    BeginCuttingImmediately();
                }
            }

        }

        private void BeginCuttingImmediately()
        {
            GameState.deskState = DeskState.CUTTING;

            for (int i = 0; i < currentSweets.Count; i++)
            {
                if (currentSweets[i] != null
                    && currentSweets[i].TryGetComponent<SpriteRenderer>(out SpriteRenderer srenderer))
                {
                    srenderer.color = Color.white;
                }
            }

            if (currentSweet != null
                && currentSweet.TryGetComponent<SpriteRenderer>(out SpriteRenderer singleRenderer))
            {
                singleRenderer.color = Color.white;
            }
        }

        private IEnumerator FadeContainersColorRoutine(Color toColor)
        {
            float elapsedTime = 0f;

            while (elapsedTime < colorFadeDur)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / colorFadeDur);

                for (int i = 0; i < currentContainers.Count; i++)
                {
                    if (currentContainers[i] == null) continue;
                    if (!currentContainers[i].TryGetComponent<SpriteRenderer>(out SpriteRenderer renderer)) continue;
                    renderer.color = Color.Lerp(initColor, toColor, t);
                }

                yield return null;
            }

            for (int i = 0; i < currentContainers.Count; i++)
            {
                if (currentContainers[i] == null) continue;
                if (!currentContainers[i].TryGetComponent<SpriteRenderer>(out SpriteRenderer renderer)) continue;
                renderer.color = toColor;
            }

            colorCoroutine = null;

            if (!isMenuOpen) yield break;

            BeginCuttingImmediately();
        }

        public void ForceClose()
        {
            if (!isMenuOpen) return;
            ToggleMenu();
        }

        void Awake()
        {
            mouse = Mouse.current;
            GameServices.Current.EnsureTools();
        }

        private void OnDisable()
        {
            isMenuOpen = false;
            IsOpen = false;
        }

        void Update()
        {
            if (!isMenuOpen || Mouse.current == null) return;

            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
            Vector2 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

            if (Packages.Package.IsAnyPackageDragging)
            {
                if (lastHighlighted != null)
                {
                    if (lastHighlighted.CompareTag("CuttingMenu") && lastHighlighted.TryGetComponent<SpriteRenderer>(out SpriteRenderer lastRenderer))
                    {
                        lastRenderer.sprite = okButton;
                    }
                    lastHighlighted = null;
                }
                return;
            }

            if (lastHighlighted != null && hit.collider != lastHighlighted)
            {
                if (lastHighlighted.CompareTag("CuttingMenu")
                    && lastHighlighted.TryGetComponent<SpriteRenderer>(out SpriteRenderer lastRenderer))
                {
                    lastRenderer.sprite = okButton;
                }

                lastHighlighted = null;
            }

            if (hit.collider == null) return;

            if (hit.collider.CompareTag("CuttingMenu"))
            {
                if (hit.collider.TryGetComponent(out SpriteRenderer okRenderer))
                {
                    okRenderer.sprite = okOutline;
                }

                lastHighlighted = hit.collider;

                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    ToggleMenu();
                    GameState.deskState = DeskState.INTERACTING;

                    Packages.Package.IsReadyToDrag = true;
                }
            }
        }

        Vector3 GetSafePointInsideSprite(SpriteRenderer containerSr, Sprite candySpr, float candyTargetSize = 0f)
        {
            if (candyTargetSize <= 0.0001f) candyTargetSize = Sweets.LootSpawner.CandyTargetSize;
            Sprite container = containerSr.sprite;
            if (container == null || candySpr == null) return containerSr.transform.position;

            Texture2D tex = container.texture;
            Rect texRect = container.textureRect;
            Bounds containerBounds = containerSr.bounds;

            int rectX = Mathf.Max(0, Mathf.RoundToInt(texRect.x));
            int rectY = Mathf.Max(0, Mathf.RoundToInt(texRect.y));
            int rectW = Mathf.Min(Mathf.RoundToInt(texRect.width), tex.width - rectX);
            int rectH = Mathf.Min(Mathf.RoundToInt(texRect.height), tex.height - rectY);

            if (rectW <= 0 || rectH <= 0) return containerBounds.center;

            Color[] pixels = tex.GetPixels(rectX, rectY, rectW, rectH);

            float maxSide = Mathf.Max(candySpr.bounds.size.x, candySpr.bounds.size.y);
            float fit = maxSide > 0.0001f ? candyTargetSize / maxSide : 1f;

            Vector2 candyWorld = new Vector2(
                Mathf.Abs(candySpr.bounds.size.x * fit),
                Mathf.Abs(candySpr.bounds.size.y * fit));

            Vector2 candyHalf = candyWorld * 0.5f * 1.15f;

            float padX = containerBounds.size.x > 0.0001f ? candyHalf.x / containerBounds.size.x : 0.45f;
            float padY = containerBounds.size.y > 0.0001f ? candyHalf.y / containerBounds.size.y : 0.45f;

            padX = Mathf.Clamp(padX, 0.02f, 0.45f);
            padY = Mathf.Clamp(padY, 0.02f, 0.45f);

            Vector2? point = FindOpaquePoint(containerBounds, pixels, rectW, rectH,
                containerSr.flipX, containerSr.flipY, padX, padY, spawnEdgePad);

            if (!point.HasValue)
            {
                point = FindOpaquePoint(containerBounds, pixels, rectW, rectH,
                    containerSr.flipX, containerSr.flipY, padX, padY, 0f);
            }

            if (point.HasValue)
            {
                return new Vector3(point.Value.x, point.Value.y, containerSr.transform.position.z);
            }

            return containerBounds.center;
        }

        Vector2? FindOpaquePoint(
            Bounds bounds, Color[] pixels, int texWidth, int texHeight,
            bool flipX, bool flipY, float padX, float padY, float margin)
        {
            float minX = padX + margin;
            float maxX = 1f - padX - margin;
            float minY = padY + margin;
            float maxY = 1f - padY - margin;

            if (minX >= maxX || minY >= maxY) return null;

            for (int i = 0; i < PlacementAttempts; i++)
            {
                float normX = UnityEngine.Random.Range(minX, maxX);
                float normY = UnityEngine.Random.Range(minY, maxY);

                if (!IsAreaOpaque(pixels, texWidth, texHeight, normX, normY, padX, padY, flipX, flipY))
                {
                    continue;
                }

                float worldX = Mathf.Lerp(bounds.min.x, bounds.max.x, normX);
                float worldY = Mathf.Lerp(bounds.min.y, bounds.max.y, normY);
                return new Vector2(worldX, worldY);
            }

            return null;
        }

        bool IsAreaOpaque(
            Color[] pixels, int texWidth, int texHeight,
            float cx, float cy, float rx, float ry, bool flipX, bool flipY)
        {
            for (int gy = 0; gy < OpacityGridSize; gy++)
            {
                float oy = Mathf.Lerp(-ry, ry, gy / (float)(OpacityGridSize - 1));

                for (int gx = 0; gx < OpacityGridSize; gx++)
                {
                    float ox = Mathf.Lerp(-rx, rx, gx / (float)(OpacityGridSize - 1));

                    float sx = cx + ox;
                    float sy = cy + oy;

                    if (sx < 0f || sx > 1f || sy < 0f || sy > 1f) return false;

                    float texNormX = flipX ? 1f - sx : sx;
                    float texNormY = flipY ? 1f - sy : sy;

                    int px = Mathf.Clamp(Mathf.FloorToInt(texNormX * texWidth), 0, texWidth - 1);
                    int py = Mathf.Clamp(Mathf.FloorToInt(texNormY * texHeight), 0, texHeight - 1);

                    if (pixels[py * texWidth + px].a < OpacityThreshold)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void ClearCuttingArea(Transform cuttingArea)
        {
            Transform[] children = cuttingArea.GetComponentsInChildren<Transform>();

            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];
                if (child == null || child == cuttingArea) continue;
                Destroy(child.gameObject);
            }
        }

        private static Transform PrepareItemsRoot(Transform cuttingArea)
        {
            GameObject rootObj = new GameObject("ItemsRoot");
            Transform root = rootObj.transform;
            root.SetParent(cuttingArea, false);

            Vector3 lossy = cuttingArea.lossyScale;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = new Vector3(
                Mathf.Abs(lossy.x) > 0.0001f ? 1f / lossy.x : 1f,
                Mathf.Abs(lossy.y) > 0.0001f ? 1f / lossy.y : 1f,
                1f);

            return root;
        }

        private static void FitContainer(GameObject container, SpriteRenderer renderer)
        {
            if (container == null || renderer == null || renderer.sprite == null) return;

            Vector2 spriteSize = renderer.sprite.bounds.size;
            float maxSide = Mathf.Max(spriteSize.x, spriteSize.y);
            float scale = maxSide > 0.0001f
                ? Sweets.LootSpawner.ContainerTargetSize / maxSide
                : 1f;

            container.transform.localScale = new Vector3(scale, scale, 1f);

            BoxCollider2D box = container.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = spriteSize;
                box.offset = renderer.sprite.bounds.center;
            }
        }

        private static void MakeCuttable(GameObject go, SpriteRenderer sr, SweetEntry entry)
        {
            if (go == null || entry == null || !entry.isAllowed) return;

            go.tag = "Cuttable";

            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null) box = go.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null)
            {
                box.size = sr.sprite.bounds.size;
                box.offset = sr.sprite.bounds.center;
            }

            if (go.GetComponent<Cutting.CuttableObject>() == null)
            {
                go.AddComponent<Cutting.CuttableObject>();
            }
        }

        private Sweets.LootSpawner ResolveSpawner()
        {
            return GameServices.Current.Loot != null
                ? GameServices.Current.Loot
                : GetComponent<Sweets.LootSpawner>();
        }

        private Vector3 FindContainerPosition(Transform cuttingArea, GameObject container, List<Bounds> occupied)
        {
            SpriteRenderer containerRenderer = container.GetComponent<SpriteRenderer>();

            Bounds area = GetCuttingAreaHitbox(cuttingArea);

            Vector3 size = containerRenderer != null && containerRenderer.sprite != null
                ? containerRenderer.sprite.bounds.size
                : new Vector3(1f, 1f, 0f);

            Vector3 scale = container.transform.lossyScale;
            size = new Vector3(
                Mathf.Abs(size.x * scale.x),
                Mathf.Abs(size.y * scale.y),
                0f);

            float margin = Mathf.Max(0f, containerPad);
            float halfWidth = Mathf.Min(size.x * 0.5f, area.extents.x * 0.8f);
            float halfHeight = Mathf.Min(size.y * 0.5f, area.extents.y * 0.8f);

            float minX = area.min.x + halfWidth + margin;
            float maxX = area.max.x - halfWidth - margin;
            float minY = area.min.y + halfHeight + margin;
            float maxY = area.max.y - halfHeight - margin;

            if (minX > maxX)
            {
                float center = area.center.x;
                minX = maxX = center;
            }

            if (minY > maxY)
            {
                float center = area.center.y;
                minY = maxY = center;
            }

            for (int attempt = 0; attempt < 60; attempt++)
            {
                Vector3 candidate = new Vector3(
                    UnityEngine.Random.Range(minX, maxX),
                    UnityEngine.Random.Range(minY, maxY),
                    cuttingArea.position.z);

                Bounds candidateBounds = new Bounds(candidate, new Vector3(halfWidth * 2f, halfHeight * 2f, 0f));
                bool overlaps = false;

                for (int i = 0; i < occupied.Count; i++)
                {
                    Bounds other = occupied[i];
                    other.Expand(margin * 2f);

                    if (candidateBounds.Intersects(other))
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                {
                    return candidate;
                }
            }

            return new Vector3(
                area.center.x + UnityEngine.Random.Range(-area.extents.x * 0.2f, area.extents.x * 0.2f),
                area.center.y + UnityEngine.Random.Range(-area.extents.y * 0.2f, area.extents.y * 0.2f),
                cuttingArea.position.z);
        }

        private static Bounds GetCuttingAreaHitbox(Transform cuttingArea)
        {
            if (cuttingArea == null)
                return new Bounds(Vector3.zero, new Vector3(4f, 3f, 0f));

            EdgeCollider2D edge = cuttingArea.GetComponent<EdgeCollider2D>();
            if (edge != null && edge.points.Length > 0)
            {
                Vector2[] points = edge.points;
                Bounds bounds = new Bounds(edge.transform.TransformPoint(points[0]), Vector3.zero);
                for (int i = 1; i < points.Length; i++)
                {
                    bounds.Encapsulate(edge.transform.TransformPoint(points[i]));
                }
                return bounds;
            }

            BoxCollider2D box = cuttingArea.GetComponent<BoxCollider2D>();
            if (box != null) return box.bounds;

            SpriteRenderer areaRenderer = cuttingArea.GetComponent<SpriteRenderer>();
            if (areaRenderer != null && areaRenderer.sprite != null) return areaRenderer.bounds;

            return new Bounds(cuttingArea.position, new Vector3(4f, 3f, 0f));
        }

        private static Transform FindCuttingArea()
        {
            GameObject area = GameServices.Current.CuttingArea != null ? GameServices.Current.CuttingArea.gameObject : null;

            if (area == null)
            {
                Debug.LogWarning("Interaction.Menu: не найден объект CuttingMenu/CuttingArea.");
                return null;
            }

            return area.transform;
        }

        private void PreparePackageContents(int day)
        {
            preparedItems.Clear();
            Sweets.DaySchedule.Initialize();

            Sweets.DaySchedule.DayConfig config = Sweets.DaySchedule.GetDay(day);
            if (config == null) return;

            List<string> pool = new List<string>();
            if (config.SpawnPool != null)
            {
                for (int i = 0; i < config.SpawnPool.Length; i++)
                {
                    string id = config.SpawnPool[i];
                    if (!string.IsNullOrWhiteSpace(id)) pool.Add(id);
                }
            }

            if (pool.Count == 0) return;

            bool hasSugar = false;
            for (int i = 0; i < pool.Count; i++)
            {
                if (Sweets.DaySchedule.IsSugar(pool[i]))
                {
                    hasSugar = true;
                    break;
                }
            }

            bool forceSugar = UnityEngine.Random.value < Sweets.DaySchedule.Violations.sugarChance;
            bool forceLimitBreak = UnityEngine.Random.value < Sweets.DaySchedule.Violations.limitBreakChance;

            int itemCount = Mathf.Max(1, UnityEngine.Random.Range(config.ItemsMin, config.ItemsMax + 1));

            int containerCount = 0;
            if (config.ContainersMax > 0)
            {
                containerCount = UnityEngine.Random.Range(config.ContainersMin, config.ContainersMax + 1);
                containerCount = Mathf.Clamp(containerCount, config.ContainersMin, config.ContainersMax);
            }

            List<string> selected = new List<string>();
            Dictionary<string, int> counts = new Dictionary<string, int>();
            Dictionary<string, int> diabeticCounts = new Dictionary<string, int>();

            string excessAllowed = null;
            if (UnityEngine.Random.value < Sweets.DaySchedule.Violations.excessAllowedChance)
            {
                List<string> candidates = new List<string>();
                for (int i = 0; i < pool.Count; i++)
                {
                    if (Sweets.DaySchedule.IsDiabetic(pool[i])
                        && Sweets.DaySchedule.GetLimit(day, pool[i]) > 0)
                    {
                        candidates.Add(pool[i]);
                    }
                }

                if (candidates.Count > 0)
                {
                    excessAllowed = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                }
            }

            for (int i = 0; i < itemCount; i++)
            {
                string id = PickAllowedId(day, pool, diabeticCounts, excessAllowed, counts);
                if (id == null) continue;

                counts.TryGetValue(id, out int cur);
                selected.Add(id);
                counts[id] = cur + 1;

                if (Sweets.DaySchedule.IsPaired(id))
                {
                    counts.TryGetValue(id, out int cur2);
                    if (cur2 < Sweets.DaySchedule.MaxSamePerPackage(id))
                    {
                        selected.Add(id);
                        counts[id] = cur2 + 1;
                    }
                }
            }

            if (forceSugar)
            {
                string sugar = Sweets.DaySchedule.PickSugarId(pool);
                if (sugar != null) selected.Add(sugar);
            }
            if (forceLimitBreak)
            {
                string limited = Sweets.DaySchedule.PickLimitedId(day, pool);
                if (limited != null) selected.Add(limited);
            }
            if (selected.Count == 0) return;
            if (config.MinContainers > 0)
            {
                EnsureMinSelected(selected, pool, Sweets.DaySchedule.IsContainer, config.MinContainers, null);
            }

            if (config.MinLooseSugar > 0 && hasSugar)
            {
                EnsureMinSelected(
                    selected,
                    pool,
                    Sweets.DaySchedule.IsSugar,
                    config.MinLooseSugar,
                    Sweets.DaySchedule.IsContainer);
            }

            containerCount = Mathf.Max(containerCount, config.MinContainers);
            int containersUsed = 0;

            for (int i = 0; i < selected.Count; i++)
            {
                string id = selected[i];
                SweetEntry entry = Sweets.DaySchedule.GetEntry(id);
                if (entry == null) continue;

                bool isContainer = day >= 3
                    && Sweets.DaySchedule.IsContainer(id)
                    && (containersUsed < containerCount || Sweets.DaySchedule.IsPaired(id));

                SweetEntry hidden = null;

                if (isContainer)
                {
                    containersUsed++;

                    string hiddenId = Sweets.DaySchedule.PickHiddenId(day, pool, id);
                    if (hasSugar
                        && !string.IsNullOrWhiteSpace(hiddenId)
                        && UnityEngine.Random.value < config.HideChance)
                    {
                        hidden = Sweets.DaySchedule.GetEntry(hiddenId);
                    }
                }

                preparedItems.Add(new PreparedItem
                {
                    Entry = entry,
                    IsContainer = isContainer,
                    Hidden = hidden
                });
            }
        }

        private static string PickAllowedId(
            int day,
            List<string> pool,
            Dictionary<string, int> diabeticCounts,
            string excessAllowed,
            Dictionary<string, int> counts)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                string id = pool[UnityEngine.Random.Range(0, pool.Count)];

                counts.TryGetValue(id, out int have);
                if (have >= Sweets.DaySchedule.MaxSamePerPackage(id)) continue;

                if (Sweets.DaySchedule.IsDiabetic(id))
                {
                    int limit = Sweets.DaySchedule.GetLimit(day, id);
                    if (limit > 0)
                    {
                        diabeticCounts.TryGetValue(id, out int count);
                        int max = limit + (id == excessAllowed ? 1 : 0);
                        if (count >= max) continue;
                    }

                    diabeticCounts.TryGetValue(id, out int value);
                    diabeticCounts[id] = value + 1;
                }

                return id;
            }

            return null;
        }

        private static void EnsureMinSelected(
            List<string> selected,
            List<string> pool,
            Func<string, bool> predicate,
            int minCount,
            Func<string, bool> avoid)
        {
            int count = 0;
            for (int i = 0; i < selected.Count; i++)
            {
                if (predicate(selected[i])) count++;
            }

            if (count >= minCount) return;

            List<string> candidates = new List<string>();
            for (int i = 0; i < pool.Count; i++)
            {
                if (predicate(pool[i])) candidates.Add(pool[i]);
            }

            if (candidates.Count == 0) return;

            for (int i = selected.Count - 1; i >= 0 && count < minCount; i--)
            {
                if (predicate(selected[i])) continue;
                if (avoid != null && avoid(selected[i])) continue;

                selected[i] = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                count++;
            }
        }

        private void SpawnPreparedContents()
        {
            Transform cuttingArea = FindCuttingArea();
            if (cuttingArea == null) return;

            ClearCuttingArea(cuttingArea);
            currentItemsRoot = PrepareItemsRoot(cuttingArea);

            currentContainers.Clear();
            currentSweets.Clear();
            currentSweet = null;

            List<Bounds> occupied = new List<Bounds>();
            Dictionary<string, int> initialCounts = new Dictionary<string, int>();

            for (int i = 0; i < preparedItems.Count; i++)
            {
                PreparedItem item = preparedItems[i];
                if (item.Entry == null) continue;

                if (item.IsContainer)
                {
                    CreateScheduleContainer(cuttingArea, occupied, item.Entry, item.Hidden);
                }
                else
                {
                    SpawnLooseSweet(cuttingArea, occupied, item.Entry);
                }

                CountItem(initialCounts, item.Entry);
                if (item.Hidden != null) CountItem(initialCounts, item.Hidden);
            }

            for (int i = 0; i < currentSweets.Count; i++)
            {
                ClampSweetToCuttingArea(currentSweets[i]);
            }

            Packages.Handler.SetInitialCounts(initialCounts);
        }

        private static void CountItem(Dictionary<string, int> counts, SweetEntry entry)
        {
            if (entry == null) return;

            string id = entry.ItemId;
            if (string.IsNullOrWhiteSpace(id)) return;

            counts.TryGetValue(id, out int value);
            counts[id] = value + 1;
        }

        private void CreateScheduleContainer(
            Transform cuttingArea,
            List<Bounds> occupied,
            SweetEntry containerEntry,
            SweetEntry hidden)
        {
            if (objPrefab == null) return;

            Transform itemsRoot = currentItemsRoot != null ? currentItemsRoot : cuttingArea;

            GameObject container = Instantiate(objPrefab, itemsRoot);
            container.name = $"Container_{containerEntry.ItemId}";

            SpriteRenderer renderer = container.GetComponent<SpriteRenderer>();
            if (renderer != null && containerEntry.sprNormal != null)
            {
                renderer.sprite = containerEntry.sprNormal;
                renderer.color = initColor;
            }

            FitContainer(container, renderer);

            container.transform.position = FindContainerPosition(cuttingArea, container, occupied);
            container.transform.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-9f, 9f));

            Cutting.HandDragger handDragger = container.GetComponent<Cutting.HandDragger>();
            if (handDragger == null) handDragger = container.AddComponent<Cutting.HandDragger>();
            handDragger.Initialize(cuttingArea);

            Cutting.CuttableObject cuttable = container.GetComponent<Cutting.CuttableObject>();
            if (cuttable == null) cuttable = container.AddComponent<Cutting.CuttableObject>();

            cuttable.contentItems.Clear();
            cuttable.contentItem = null;

            if (hidden != null && hidden.sprNormal != null)
            {
                float hiddenSize = Sweets.LootSpawner.HiddenCandyTargetSize;
                Vector3 position = renderer != null
                    ? GetSafePointInsideSprite(renderer, hidden.sprNormal, hiddenSize)
                    : container.transform.position;

                int layerID = renderer != null ? renderer.sortingLayerID : 0;
                int order = renderer != null ? renderer.sortingOrder : 0;

                Sweets.LootSpawner spawner = GameServices.Current.Loot != null
                    ? GameServices.Current.Loot
                    : GetComponent<Sweets.LootSpawner>();

                GameObject sweetObject = spawner != null
                    ? spawner.SpawnSweet(
                        hidden,
                        itemsRoot,
                        position,
                        layerID,
                        order,
                        Sweets.LootSpawner.PickSpawnAngle(),
                        null,
                        startInvisible: true,
                        targetSizeOverride: hiddenSize)
                    : null;

                if (sweetObject != null)
                {
                    cuttable.contentItems.Add(hidden);
                    if (cuttable.contentItem == null) cuttable.contentItem = hidden;

                    if (sweetObject.TryGetComponent(out Sweets.DraggableSweet draggableSweet))
                    {
                        draggableSweet.SetContainer(container);
                        Packages.Handler.RegisterContent(draggableSweet);
                    }

                    currentSweets.Add(sweetObject);
                }
            }

            if (renderer != null)
            {
                occupied.Add(renderer.bounds);
            }

            currentContainers.Add(container);
        }

        private void SpawnLooseSweet(Transform cuttingArea, List<Bounds> occupied, SweetEntry entry)
        {
            if (entry == null || entry.sprNormal == null) return;

            Sweets.LootSpawner spawner = GameServices.Current.Loot != null
                ? GameServices.Current.Loot
                : GetComponent<Sweets.LootSpawner>();

            if (spawner == null) return;

            Vector3 position = FindLoosePosition(cuttingArea, occupied);

            Transform itemsRoot = currentItemsRoot != null ? currentItemsRoot : cuttingArea;

            GameObject sweetObject = spawner.SpawnSweet(
                entry,
                itemsRoot,
                position,
                0,
                7,
                Sweets.LootSpawner.PickSpawnAngle(),
                null,
                startInvisible: false);

            if (sweetObject == null) return;

            if (sweetObject.TryGetComponent(out Sweets.DraggableSweet sweet))
            {
                sweet.SetContainer(null);
                sweet.MarkFound();
                Packages.Handler.RegisterContent(sweet);
            }

            MakeCuttable(sweetObject, sweetObject.GetComponent<SpriteRenderer>(), entry);

            currentSweets.Add(sweetObject);
            if (currentSweet == null) currentSweet = sweetObject;

            float occSize = Sweets.LootSpawner.CandyTargetSize * 1.2f;
            occupied.Add(new Bounds(position, new Vector3(occSize, occSize, 0f)));
        }

        private void ClampSweetToCuttingArea(GameObject sweetObject)
        {
            if (sweetObject == null) return;

            Transform cuttingArea = FindCuttingArea();
            if (cuttingArea == null) return;

            SpriteRenderer sr = sweetObject.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            Bounds area = GetCuttingAreaHitbox(cuttingArea);
            Bounds sweet = sr.bounds;

            float minX = area.min.x + sweet.extents.x;
            float maxX = area.max.x - sweet.extents.x;
            float minY = area.min.y + sweet.extents.y;
            float maxY = area.max.y - sweet.extents.y;

            if (minX > maxX) { minX = maxX = area.center.x; }
            if (minY > maxY) { minY = maxY = area.center.y; }

            Vector3 pos = sweetObject.transform.position;
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            sweetObject.transform.position = pos;
        }

        private Vector3 FindLoosePosition(Transform cuttingArea, List<Bounds> occupied)
        {
            Bounds area = GetCuttingAreaHitbox(cuttingArea);

            float itemHalf = Sweets.LootSpawner.CandyTargetSize * 0.5f;
            float margin = Mathf.Max(0.03f, itemHalf + 0.03f);
            float minX = area.min.x + margin;
            float maxX = area.max.x - margin;
            float minY = area.min.y + margin;
            float maxY = area.max.y - margin;

            if (minX > maxX)
            {
                float center = area.center.x;
                minX = maxX = center;
            }

            if (minY > maxY)
            {
                float center = area.center.y;
                minY = maxY = center;
            }

            for (int attempt = 0; attempt < 60; attempt++)
            {
                Vector3 candidate = new Vector3(
                    UnityEngine.Random.Range(minX, maxX),
                    UnityEngine.Random.Range(minY, maxY),
                    cuttingArea.position.z);

                bool overlaps = false;
                float minDist = Sweets.LootSpawner.CandyTargetSize;
                for (int i = 0; i < occupied.Count; i++)
                {
                    if (Vector3.Distance(candidate, occupied[i].center) < minDist)
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps) return candidate;
            }

            return new Vector3(area.center.x, area.center.y, cuttingArea.position.z);
        }

    }

}
