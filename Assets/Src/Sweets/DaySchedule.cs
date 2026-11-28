using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sweets
{
    public static class DaySchedule
    {
        public enum Category
        {
            Sugar,
            Diabetic,
            Normal
        }

        public class ItemDef
        {
            public string Id;
            public string DisplayName;
            public Category Category;
            public bool IsAllowed;
            public SweetEntry Entry;
            public bool IsContainer;
            public string HiddenSweetId;
        }

        public class DayConfig
        {
            public int Day;
            public int GuestsMin;
            public int GuestsMax;
            public int ItemsMin;
            public int ItemsMax;
            public int ContainersMin;
            public int ContainersMax;
            public float HideChance;
            public string[] SpawnPool;
            public Dictionary<string, int> Limits;
            public int MinLooseSugar;
            public int MinContainers;
            public string BossMessage;
            public string[] NewStickers;
        }

        public const int LastDay = 30;

        private static readonly Dictionary<string, ItemDef> items = new Dictionary<string, ItemDef>();
        private static readonly List<ItemDef> ordered = new List<ItemDef>();
        private static readonly Dictionary<int, DayConfig> days = new Dictionary<int, DayConfig>();
        private static readonly List<Sprite> registeredSprites = new List<Sprite>();
        private static Dictionary<string, Sprite> spriteLookup;
        private static bool initialized;

        public static void RegisterSprite(Sprite sprite)
        {
            if (sprite == null) return;

            registeredSprites.Add(sprite);

            if (spriteLookup != null)
            {
                string key = Normalize(sprite.name);
                if (!string.IsNullOrEmpty(key) && !spriteLookup.ContainsKey(key))
                {
                    spriteLookup[key] = sprite;
                }
            }
        }

        public static IReadOnlyList<ItemDef> AllItems => ordered;

        private static Content.ViolationData violationSettings = new Content.ViolationData();
        private static Content.MessageData messageSettings = new Content.MessageData();

        public static Content.ViolationData Violations => violationSettings;
        public static Content.MessageData Messages => messageSettings;

        public static void Initialize()
        {
            if (initialized) return;
            initialized = true;

            Content.ContentRoot root = Content.ContentData.Load();
            violationSettings = root.violations ?? new Content.ViolationData();
            messageSettings = root.messages ?? new Content.MessageData();

            Dictionary<string, Sprite> spriteMap = BuildSpriteMap();
            spriteLookup = spriteMap;

            Dictionary<string, ItemDef> nextItems = new Dictionary<string, ItemDef>();
            List<ItemDef> nextOrdered = new List<ItemDef>();

            Content.ItemData[] itemData = root.items ?? Array.Empty<Content.ItemData>();
            for (int i = 0; i < itemData.Length; i++)
            {
                AddItem(nextItems, nextOrdered, itemData[i], spriteMap);
            }

            days.Clear();
            Content.DayData[] dayData = root.days ?? Array.Empty<Content.DayData>();
            for (int i = 0; i < dayData.Length; i++)
            {
                AddDay(dayData[i]);
            }

            items.Clear();
            foreach (KeyValuePair<string, ItemDef> pair in nextItems) items[pair.Key] = pair.Value;
            ordered.Clear();
            ordered.AddRange(nextOrdered);
        }

        private static void AddItem(
            Dictionary<string, ItemDef> targetItems,
            List<ItemDef> targetOrdered,
            Content.ItemData data,
            Dictionary<string, Sprite> spriteMap)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.id)) return;
            if (targetItems.ContainsKey(data.id)) return;

            if (!Enum.TryParse(data.category, true, out Category category)) category = Category.Normal;

            Sprite sprite = GetSprite(spriteMap, data.aliases ?? Array.Empty<string>());

            if (sprite == null) sprite = CreateFallbackSprite(data.id);

            SweetEntry entry = new SweetEntry
            {
                itemId = data.id,
                itemName = data.displayName,
                sprNormal = sprite,
                sprOutline = sprite,
                isAllowed = data.isAllowed,
                category = category
            };

            ItemDef def = new ItemDef
            {
                Id = data.id,
                DisplayName = data.displayName,
                Category = category,
                IsAllowed = data.isAllowed,
                Entry = entry,
                IsContainer = data.isContainer,
                HiddenSweetId = string.IsNullOrWhiteSpace(data.hiddenSweetId) ? null : data.hiddenSweetId
            };

            targetItems[data.id] = def;
            targetOrdered.Add(def);
        }

        private static void AddDay(Content.DayData data)
        {
            if (data == null || data.day < 1) return;

            Dictionary<string, int> limits = new Dictionary<string, int>();
            if (data.limits != null)
            {
                for (int i = 0; i < data.limits.Length; i++)
                {
                    Content.LimitData limit = data.limits[i];
                    if (limit == null || string.IsNullOrWhiteSpace(limit.id)) continue;
                    limits[limit.id] = Mathf.Max(0, limit.value);
                }
            }

            days[data.day] = new DayConfig
            {
                Day = data.day,
                GuestsMin = Mathf.Max(1, data.guestsMin),
                GuestsMax = Mathf.Max(Mathf.Max(1, data.guestsMin), data.guestsMax),
                ItemsMin = Mathf.Max(0, data.itemsMin),
                ItemsMax = Mathf.Max(Mathf.Max(0, data.itemsMin), data.itemsMax),
                ContainersMin = Mathf.Max(0, data.containersMin),
                ContainersMax = Mathf.Max(Mathf.Max(0, data.containersMin), data.containersMax),
                HideChance = Mathf.Clamp01(data.hideChance),
                SpawnPool = data.spawnPool ?? Array.Empty<string>(),
                Limits = limits,
                MinLooseSugar = Mathf.Max(0, data.minLooseSugar),
                MinContainers = Mathf.Max(0, data.minContainers),
                BossMessage = data.bossMessage ?? string.Empty,
                NewStickers = data.newStickers ?? Array.Empty<string>()
            };
        }

        public static ItemDef GetItem(string id)
        {
            Initialize();
            if (string.IsNullOrWhiteSpace(id)) return null;
            return items.TryGetValue(id, out ItemDef def) ? def : null;
        }

        public static SweetEntry GetEntry(string id)
        {
            return GetItem(id)?.Entry;
        }

        public static DayConfig GetDay(int day)
        {
            Initialize();

            int target = Mathf.Clamp(day, 1, LastDay);
            if (days.TryGetValue(target, out DayConfig config)) return config;

            int nearest = 1;
            foreach (int known in days.Keys)
            {
                if (Mathf.Abs(known - target) < Mathf.Abs(nearest - target)) nearest = known;
            }

            return days.TryGetValue(nearest, out config)
                ? config
                : new DayConfig { Day = target, SpawnPool = Array.Empty<string>(), NewStickers = Array.Empty<string>() };
        }

        public static bool IsSugar(string id)
        {
            ItemDef def = GetItem(id);
            return def != null && def.Category == Category.Sugar;
        }

        public static bool IsDiabetic(string id)
        {
            ItemDef def = GetItem(id);
            return def != null && def.Category == Category.Diabetic;
        }

        public static bool IsNormal(string id)
        {
            ItemDef def = GetItem(id);
            return def != null && def.Category == Category.Normal;
        }

        public static bool IsContainer(string id)
        {
            ItemDef def = GetItem(id);
            return def != null && def.IsContainer;
        }

        public static int MaxSamePerPackage(string id)
        {
            if (IsContainer(id)) return 1;
            return 2;
        }

        private static readonly HashSet<string> PairedIds = new HashSet<string>
        {
            "shoe",
            "sock",
            "trainer"
        };

        public static bool IsPaired(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && PairedIds.Contains(id);
        }

        public static string PickSugarId(List<string> pool)
        {
            List<string> sugars = new List<string>();
            for (int i = 0; i < pool.Count; i++)
            {
                if (IsSugar(pool[i])) sugars.Add(pool[i]);
            }
            if (sugars.Count == 0) return null;
            return sugars[UnityEngine.Random.Range(0, sugars.Count)];
        }

        public static string PickLimitedId(int day, List<string> pool)
        {
            List<string> limited = new List<string>();
            for (int i = 0; i < pool.Count; i++)
            {
                string id = pool[i];
                if (GetLimit(day, id) > 0) limited.Add(id);
            }
            if (limited.Count == 0) return null;
            return limited[UnityEngine.Random.Range(0, limited.Count)];
        }

        public static string GetHiddenSweetForContainer(string containerId)
        {
            ItemDef def = GetItem(containerId);
            return def != null ? def.HiddenSweetId : null;
        }

        public static string PickHiddenId(int day, List<string> pool, string containerId)
        {
            List<string> sugars = new List<string>();
            List<string> limited = new List<string>();

            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    CollectHiddenCandidate(day, pool[i], containerId, sugars, limited);
                }
            }

            DayConfig config = GetDay(day);
            if (config != null && config.Limits != null)
            {
                foreach (KeyValuePair<string, int> pair in config.Limits)
                {
                    if (pair.Value > 0) CollectHiddenCandidate(day, pair.Key, containerId, sugars, limited);
                }
            }

            if (sugars.Count > 0 && (limited.Count == 0 || UnityEngine.Random.value < 0.65f))
            {
                return sugars[UnityEngine.Random.Range(0, sugars.Count)];
            }

            if (limited.Count > 0)
            {
                return limited[UnityEngine.Random.Range(0, limited.Count)];
            }

            if (sugars.Count > 0)
            {
                return sugars[UnityEngine.Random.Range(0, sugars.Count)];
            }

            return null;
        }

        private static void CollectHiddenCandidate(
            int day,
            string id,
            string containerId,
            List<string> sugars,
            List<string> limited)
        {
            if (string.IsNullOrWhiteSpace(id) || id == containerId) return;

            ItemDef def = GetItem(id);
            if (def == null || def.IsContainer) return;

            List<string> target = null;
            if (def.Category == Category.Sugar)
            {
                target = sugars;
            }
            else if (def.Category == Category.Diabetic && GetLimit(day, id) > 0)
            {
                target = limited;
            }

            if (target != null && !target.Contains(id)) target.Add(id);
        }

        public static bool IsAllowed(int day, string id)
        {
            ItemDef def = GetItem(id);
            return def == null || def.IsAllowed;
        }

        public static bool IsForbidden(int day, string id)
        {
            return !IsAllowed(day, id);
        }

        public static int GetLimit(int day, string id)
        {
            DayConfig config = GetDay(day);
            if (config.Limits != null && config.Limits.TryGetValue(id, out int limit))
            {
                return Mathf.Max(0, limit);
            }

            return 0;
        }

        public static string GetBossMessage(int day)
        {
            return GetDay(day).BossMessage;
        }

        public static string[] GetNewStickers(int day)
        {
            return GetDay(day).NewStickers;
        }

        public static List<string> GetStickersUpToDay(int day)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            int clamped = Mathf.Clamp(day, 1, LastDay);

            for (int d = 1; d <= clamped; d++)
            {
                string[] stickers = GetDay(d).NewStickers;
                if (stickers == null) continue;

                for (int i = 0; i < stickers.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(stickers[i]) && seen.Add(stickers[i]))
                    {
                        result.Add(stickers[i]);
                    }
                }
            }

            return result;
        }

        public static int GetGuestsMin(int day) => GetDay(day).GuestsMin;
        public static int GetGuestsMax(int day) => GetDay(day).GuestsMax;
        public static int GetItemsMin(int day) => GetDay(day).ItemsMin;
        public static int GetItemsMax(int day) => GetDay(day).ItemsMax;
        public static int GetContainersMin(int day) => GetDay(day).ContainersMin;
        public static int GetContainersMax(int day) => GetDay(day).ContainersMax;
        public static float GetHideChance(int day) => GetDay(day).HideChance;

        private static Dictionary<string, Sprite> BuildSpriteMap()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();

            Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite == null) continue;

                string key = Normalize(sprite.name);
                if (string.IsNullOrEmpty(key)) continue;
                if (!map.ContainsKey(key)) map[key] = sprite;
            }

            for (int i = 0; i < registeredSprites.Count; i++)
            {
                Sprite sprite = registeredSprites[i];
                if (sprite == null) continue;

                string key = Normalize(sprite.name);
                if (string.IsNullOrEmpty(key)) continue;
                if (!map.ContainsKey(key)) map[key] = sprite;
            }

            return map;
        }

        private static string Normalize(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;

            string key = name.Trim().ToLowerInvariant();

            int copyIndex = key.IndexOf(" (", StringComparison.Ordinal);
            if (copyIndex > 0) key = key.Substring(0, copyIndex);

            int suffix = key.LastIndexOf('_');
            if (suffix > 0 && int.TryParse(key.Substring(suffix + 1), out _))
            {
                key = key.Substring(0, suffix);
            }

            return key;
        }

        private static Sprite GetSprite(Dictionary<string, Sprite> map, params string[] names)
        {
            if (map == null || names == null) return null;

            for (int i = 0; i < names.Length; i++)
            {
                string key = Normalize(names[i]);
                if (string.IsNullOrEmpty(key)) continue;
                if (map.TryGetValue(key, out Sprite sprite) && sprite != null) return sprite;
            }

            return null;
        }

        private static Sprite CreateFallbackSprite(string id)
        {
            const int size = 32;
            Color32[] pixels = new Color32[size * size];
            Color32 fill = new Color32(220, 220, 220, 255);
            Color32 border = new Color32(80, 80, 80, 255);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    pixels[y * size + x] = edge ? border : fill;
                }
            }

            return CreateSprite(id, pixels, size, size);
        }

        private static Sprite CreateSprite(string name, Color32[] pixels, int width, int height)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                32f);

            sprite.name = name + "_0";
            return sprite;
        }

        private static float Edge(int ax, int ay, int bx, int by, int cx, int cy)
        {
            return (cx - ax) * (by - ay) - (cy - ay) * (bx - ax);
        }

    }
}
