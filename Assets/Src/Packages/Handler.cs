using System.Collections.Generic;
using UnityEngine;

namespace Packages
{
    public class Handler : MonoBehaviour
    {
        private static Handler instance;

        [SerializeField] private GameObject pkgPrefab;
        [SerializeField] private Vector2 entryPos = new Vector2(0f, 3f);
        [SerializeField] private Vector2 exitPos = new Vector2(0f, -2f);

        private GameObject currentPackageObject;

        private static readonly List<Sweets.DraggableSweet> contents = new List<Sweets.DraggableSweet>();

        private static readonly List<RemovedContent> removedContents = new List<RemovedContent>();
        private static readonly Dictionary<string, int> initialCounts = new Dictionary<string, int>();

        public static IReadOnlyList<Sweets.DraggableSweet> CurrentContents => contents;
        public static IReadOnlyList<RemovedContent> RemovedContents => removedContents;
        public static IReadOnlyDictionary<string, int> InitialCounts => initialCounts;

        public readonly struct RemovedContent
        {
            public RemovedContent(string name, string itemId, bool isAllowed)
            {
                Name = name;
                ItemId = itemId;
                IsAllowed = isAllowed;
            }

            public string Name { get; }
            public string ItemId { get; }
            public bool IsAllowed { get; }
        }

        private void Awake()
        {
            instance = this;
            contents.Clear();
            removedContents.Clear();
            initialCounts.Clear();
        }

        public static void NewPackage()
        {
            if (instance == null)
            {
                Debug.LogWarning("Packages.Handler: обработчик посылок не найден в сцене.");
                return;
            }

            instance.SpawnPackage();
        }

        public static void DestroyLeftovers()
        {
            if (instance == null) return;
            instance.DestroyLatestPackage();
        }

        public static void RegisterContent(Sweets.DraggableSweet sweet)
        {
            if (sweet == null) return;
            if (!contents.Contains(sweet)) contents.Add(sweet);
        }

        public static void RegisterRemovedContent(Sweets.DraggableSweet sweet)
        {
            if (sweet == null) return;

            removedContents.Add(new RemovedContent(sweet.ItemName, sweet.ItemId, sweet.IsAllowed));
            contents.Remove(sweet);
        }

        public static void SetInitialCounts(Dictionary<string, int> counts)
        {
            initialCounts.Clear();
            if (counts == null) return;

            foreach (KeyValuePair<string, int> pair in counts)
            {
                if (string.IsNullOrWhiteSpace(pair.Key)) continue;
                initialCounts[pair.Key] = pair.Value;
            }
        }

        public static void ClearInitialCounts()
        {
            initialCounts.Clear();
        }

        private void DestroyLatestPackage()
        {
            if (currentPackageObject != null)
            {
                Destroy(currentPackageObject);
            }
        }

        private void SpawnPackage()
        {
            if (pkgPrefab == null)
            {
                Debug.LogWarning("Packages.Handler: префаб посылки не назначен.");
                return;
            }

            DestroyLatestPackage();
            contents.Clear();
            removedContents.Clear();
            initialCounts.Clear();
            Interaction.Menu.ResetForNewPackage();

            GameObject deskObject = GameServices.Current.DeskObject;
            Transform parent = deskObject != null ? deskObject.transform : null;

            if (parent == null)
            {
                Debug.LogWarning("Packages.Handler: объект Desk/DeskObject не найден, посылка создана в корне сцены.");
            }

            currentPackageObject = Instantiate(pkgPrefab, entryPos, Quaternion.identity, parent);

            if (!currentPackageObject.TryGetComponent(out Package packageComponent))
            {
                packageComponent = currentPackageObject.AddComponent<Package>();
            }

            packageComponent.DropTo(exitPos);
        }
    }
}
