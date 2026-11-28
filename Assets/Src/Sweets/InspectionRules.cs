using System.Collections.Generic;
using UnityEngine;

namespace Sweets
{
    public class InspectionRules : MonoBehaviour
    {
        [SerializeField] private bool rebuildOnStart = true;
        [SerializeField] private bool useSpawnerList = true;
        [SerializeField] private List<SweetEntry> itemList = new List<SweetEntry>();

        private readonly HashSet<SweetEntry> allowedItems = new HashSet<SweetEntry>();
        private readonly Dictionary<SweetEntry, SweetEntry> canonicalByEntry = new Dictionary<SweetEntry, SweetEntry>();
        private readonly List<SweetEntry> pool = new List<SweetEntry>();
        private bool hasGeneratedRules;
        private int generatedDay = -1;

        private void OnDestroy()
        {
            GameEvents.DayStarted -= HandleDayStarted;
        }

        private void Start()
        {
            GameEvents.DayStarted += HandleDayStarted;
            if (rebuildOnStart) EnsureRulesCurrent();
        }

        private void HandleDayStarted(int day)
        {
            if (!rebuildOnStart || day <= 1) return;
            if (hasGeneratedRules && generatedDay == day) return;
            GenerateRules();
        }

        public void EnsureRulesCurrent()
        {
            if (!rebuildOnStart) return;

            int day = Mathf.Max(1, GameState.dayNumber);
            if (hasGeneratedRules && generatedDay == day) return;
            GenerateRules();
        }

        public List<SweetEntry> GetAllowedEntries()
        {
            return GetEntries(true);
        }

        public List<SweetEntry> GetForbiddenEntries()
        {
            return GetEntries(false);
        }

        private List<SweetEntry> GetEntries(bool wantAllowed)
        {
            List<SweetEntry> result = new List<SweetEntry>();
            BuildPool();

            for (int i = 0; i < pool.Count; i++)
            {
                SweetEntry entry = pool[i];
                if (entry == null) continue;

                bool allowed = hasGeneratedRules
                    ? allowedItems.Contains(Canonical(entry))
                    : entry.isAllowed;

                if (allowed == wantAllowed && !result.Contains(entry)) result.Add(entry);
            }

            return result;
        }

        public bool IsAllowed(SweetEntry entry)
        {
            if (entry == null) return true;
            if (!hasGeneratedRules)
            {
                return DaySchedule.IsAllowed(Mathf.Max(1, GameState.dayNumber), entry.ItemId);
            }

            return allowedItems.Contains(Canonical(entry));
        }

        private SweetEntry Canonical(SweetEntry entry)
        {
            if (canonicalByEntry.Count == 0) BuildPool();
            return canonicalByEntry.TryGetValue(entry, out SweetEntry canonical) ? canonical : entry;
        }

        private void BuildPool()
        {
            pool.Clear();
            canonicalByEntry.Clear();

            List<SweetEntry> source = GetItemPool();
            if (source == null) return;

            for (int i = 0; i < source.Count; i++)
            {
                SweetEntry entry = source[i];
                if (entry == null) continue;

                SweetEntry canonical = null;
                for (int j = 0; j < pool.Count; j++)
                {
                    if (ReferenceEquals(pool[j].sprNormal, entry.sprNormal))
                    {
                        canonical = pool[j];
                        break;
                    }
                }

                if (canonical == null)
                {
                    canonical = entry;
                    pool.Add(entry);
                }

                canonicalByEntry[entry] = canonical;
            }
        }

        [ContextMenu("Перегенерировать правила")]
        public void GenerateRules()
        {
            DaySchedule.Initialize();
            BuildPool();

            if (pool.Count == 0)
            {
                Debug.LogWarning("InspectionRules: список предметов пуст.", this);
                return;
            }

            allowedItems.Clear();
            hasGeneratedRules = true;
            generatedDay = Mathf.Max(1, GameState.dayNumber);

            int allowed = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!DaySchedule.IsAllowed(generatedDay, pool[i].ItemId)) continue;
                allowedItems.Add(pool[i]);
                allowed++;
            }

            Debug.Log($"InspectionRules: день {generatedDay}, разрешено {allowed} из {pool.Count} предметов.", this);
        }

        private List<SweetEntry> GetItemPool()
        {
            DaySchedule.Initialize();

            List<SweetEntry> result = new List<SweetEntry>();
            IReadOnlyList<DaySchedule.ItemDef> catalog = DaySchedule.AllItems;

            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i]?.Entry != null) result.Add(catalog[i].Entry);
            }

            if (result.Count > 0) return result;

            if (useSpawnerList && GameServices.Current.Loot != null && GameServices.Current.Loot.Sweets.Count > 0)
            {
                return GameServices.Current.Loot.Sweets;
            }

            return itemList;
        }
    }
}
