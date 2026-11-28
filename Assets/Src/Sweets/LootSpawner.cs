using System.Collections.Generic;
using UnityEngine;

namespace Sweets
{
    public class LootSpawner : MonoBehaviour
    {
        [SerializeField] public GameObject itemPrefab;
        [SerializeField] public List<SweetEntry> itemList = new List<SweetEntry>();
        [SerializeField] private List<Sprite> spriteCatalog = new List<Sprite>();
        [Range(0f, 100f)]
        [SerializeField] private float spawnChance = 30f;
        [SerializeField] private Vector3 spawnOffset = Vector3.zero;
        [SerializeField] private int sortOffset = -1;

        public static float CandyTargetSize = 2.145f;

        public static float HiddenCandyTargetSize = CandyTargetSize * 0.55f;

        public static float ContainerTargetSize = 2.4f;

        private const float AlignedAngleChance = 0.85f;

        public static float PickSpawnAngle()
        {
            if (Random.value < AlignedAngleChance)
            {
                return Random.Range(0, 4) * 90f;
            }

            return Random.Range(0f, 360f);
        }
        public List<SweetEntry> Sweets => itemList;

        private void Awake()
        {
            if (spriteCatalog != null)
            {
                for (int i = 0; i < spriteCatalog.Count; i++)
                {
                    DaySchedule.RegisterSprite(spriteCatalog[i]);
                }
            }

            if (itemList != null)
            {
                for (int i = 0; i < itemList.Count; i++)
                {
                    SweetEntry entry = itemList[i];
                    if (entry != null) DaySchedule.RegisterSprite(entry.sprNormal);
                }
            }

            ApplyScheduleCatalog();
        }

        private void ApplyScheduleCatalog()
        {
            DaySchedule.Initialize();

            List<SweetEntry> merged = new List<SweetEntry>();
            HashSet<string> knownIds = new HashSet<string>();

            IReadOnlyList<DaySchedule.ItemDef> catalog = DaySchedule.AllItems;
            for (int i = 0; i < catalog.Count; i++)
            {
                SweetEntry entry = catalog[i]?.Entry;
                if (entry == null || string.IsNullOrWhiteSpace(entry.ItemId)) continue;
                if (!knownIds.Add(entry.ItemId)) continue;
                merged.Add(entry);
            }

            if (itemList != null)
            {
                for (int i = 0; i < itemList.Count; i++)
                {
                    SweetEntry entry = itemList[i];
                    if (entry == null || entry.sprNormal == null) continue;

                    string id = entry.ItemId;
                    if (string.IsNullOrWhiteSpace(id) || !knownIds.Add(id)) continue;
                    merged.Add(entry);
                }
            }

            itemList.Clear();
            itemList.AddRange(merged);
        }

        private void OnDestroy()
        {
        }

        public static SweetEntry stGetRandomSweet()
        {
            return GameServices.Current.Loot != null ? GameServices.Current.Loot.GetRandomSweet() : null;
        }

        private SweetEntry GetRandomSweet()
        {
            if (itemList == null || itemList.Count == 0) return null;

            SweetEntry entry = null;
            int safety = itemList.Count * 4;
            while (entry == null && safety-- > 0)
            {
                SweetEntry candidate = itemList[Random.Range(0, itemList.Count)];
                if (candidate != null && candidate.sprNormal != null) entry = candidate;
            }
            return entry;
        }

        public GameObject SpawnSweet(
            SweetEntry entry,
            Transform parent,
            Vector3 position,
            int sortingLayerID,
            int baseSortingOrder,
            float angleDegrees = 0f,
            Vector3? localScale = null,
            bool startInvisible = false,
            float targetSizeOverride = 0f)
        {
            if (itemPrefab == null || entry == null || entry.sprNormal == null) return null;

            GameObject sweetObj = Instantiate(itemPrefab, parent);
            sweetObj.name = $"Sweet_{entry.sprNormal.name}";
            sweetObj.transform.position = position + spawnOffset;
            sweetObj.transform.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);

            float targetSize;
            if (targetSizeOverride > 0.0001f)
            {
                targetSize = targetSizeOverride;
            }
            else if (localScale.HasValue)
            {
                Vector3 s = localScale.Value;
                targetSize = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                if (targetSize <= 0.0001f) targetSize = 1f;
            }
            else
            {
                float maxSide = Mathf.Max(entry.sprNormal.bounds.size.x, entry.sprNormal.bounds.size.y);
                targetSize = maxSide > 0.0001f ? CandyTargetSize / maxSide : 1f;
            }

            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            sweetObj.transform.localScale = new Vector3(
                Mathf.Abs(parentScale.x) > 0.0001f ? targetSize / parentScale.x : targetSize,
                Mathf.Abs(parentScale.y) > 0.0001f ? targetSize / parentScale.y : targetSize,
                1f);

            if (!sweetObj.TryGetComponent(out DraggableSweet draggableSweet))
            {
                draggableSweet = sweetObj.AddComponent<DraggableSweet>();
            }
            draggableSweet.SetSprites(entry.sprNormal, entry.sprOutline);
            draggableSweet.Configure(entry);

            if (sweetObj.TryGetComponent<SpriteRenderer>(out SpriteRenderer sr))
            {
                sr.drawMode = SpriteDrawMode.Simple;
                sr.sprite = entry.sprNormal;
                sr.size = entry.sprNormal.bounds.size;
                sr.sortingLayerID = sortingLayerID;
                sr.sortingOrder = baseSortingOrder + sortOffset;

                Color c = sr.color;
                c.a = startInvisible ? 0f : 1f;
                sr.color = c;
            }

            return sweetObj;
        }

        public GameObject TrySpawnLoot(Transform parent, Vector3 position, int sortingLayerID, int baseSortingOrder)
        {
            if (Random.Range(0f, 100f) >= spawnChance) return null;

            SweetEntry entry = GetRandomSweet();
            if (entry == null) return null;

            return SpawnSweet(entry, parent, position, sortingLayerID, baseSortingOrder, PickSpawnAngle(), null, true);
        }
    }
}
