using UnityEngine;

namespace Guests
{
    public struct GuestEntry
    {
        public Sprite sprMain;
        public Sprite sprOutline;
        public bool specialGuest;
        public string phrase;
    }

    [System.Serializable]
    public struct GuestSkin
    {
        public Sprite sprNormal;
        public Sprite sprOutline;
    }

    public class Handler : MonoBehaviour
    {
        private static Handler instance;

        public static bool HasInstance => instance != null;

        [SerializeField] private GameObject guestPrefab;
        [SerializeField] private Vector2 guestSpawnPos = new Vector2(-6f, 0.014f);
        [SerializeField] private Vector2 middlePos = new Vector2(0f, 0.014f);
        [SerializeField] private Vector2 exitPos = new Vector2(9f, 0.014f);

        [SerializeField] private GuestSkin[] guestSkins;

        [SerializeField, TextArea(2, 4)] private string[] guestPhrases;

        private GameObject currentGuestObject;
        private int lastSpriteIndex = -1;
        private int lastPhraseIndex = -1;

        private static readonly string[] DefaultGuestPhrases = { };

        private void Awake()
        {
            instance = this;
            GameServices.Current.EnsureDayCycle();
        }

        public static GameObject GuestPrefab => instance != null ? instance.guestPrefab : null;

        public static Vector2 SpawnPosition => instance != null ? instance.guestSpawnPos : new Vector2(-6f, 0.014f);
        public static Vector2 MiddlePosition => instance != null ? instance.middlePos : new Vector2(0f, 0.014f);
        public static Vector2 EndPosition => instance != null ? instance.exitPos : new Vector2(9f, 0.014f);

        public static bool IsCurrentGuestWalking
        {
            get
            {
                if (instance == null || instance.currentGuestObject == null) return false;
                return instance.currentGuestObject.TryGetComponent(out Guest guest) && guest.IsWalking;
            }
        }

        public static void NewGuest(GuestEntry? guest = default)
        {
            if (instance == null)
            {
                Debug.LogWarning("Guests.Handler: обработчик гостей не найден в сцене.");
                return;
            }

            Packages.Handler.DestroyLeftovers();
            instance.SpawnGuest(instance.middlePos, guest);
        }

        public static void GuestLeave()
        {
            if (instance == null) return;

            if (instance.currentGuestObject != null && instance.currentGuestObject.TryGetComponent(out Guest guestComponent))
            {
                guestComponent.LeaveBooth(instance.exitPos);
            }
        }

        private void SpawnGuest(Vector2 position, GuestEntry? guest = null)
        {
            if (currentGuestObject != null)
            {
                Destroy(currentGuestObject);
            }

            GameObject background = GameServices.Current.Background;
            Transform parent = background != null ? background.transform : null;

            if (parent == null)
            {
                Debug.LogWarning("Guests.Handler: объект BackGround не найден, гость создан в корне сцены.");
            }

            if (guestPrefab != null)
            {
                currentGuestObject = Instantiate(guestPrefab, guestSpawnPos, Quaternion.identity, parent);
            }
            else
            {
                Debug.LogWarning("Guests.Handler: префаб гостя не назначен — гость появится без настроенного вида.", this);
                currentGuestObject = new GameObject("Guest", typeof(SpriteRenderer));
                currentGuestObject.transform.SetParent(parent, false);
                currentGuestObject.transform.position = guestSpawnPos;
            }

            if (currentGuestObject == null)
            {
                Debug.LogError("Guests.Handler: не удалось создать гостя.", this);
                return;
            }

            if (!currentGuestObject.TryGetComponent(out Guest guestComponent))
            {
                guestComponent = currentGuestObject.AddComponent<Guest>();
            }

            guestComponent.enabled = true;

            GuestEntry entry = guest ?? CreateRandomGuest();
            guestComponent.guest = entry;
            guestComponent.ApplySkin(entry.sprMain, entry.sprOutline);

            guestComponent.EnterBooth(position);
        }

        private GuestEntry CreateRandomGuest()
        {
            GuestEntry entry = new GuestEntry
            {
                specialGuest = false,
                phrase = PickPhrase()
            };

            if (guestSkins != null && guestSkins.Length > 0)
            {
                int index = PickRandomIndex(guestSkins.Length, lastSpriteIndex);
                lastSpriteIndex = index;

                entry.sprMain = guestSkins[index].sprNormal;
                entry.sprOutline = guestSkins[index].sprOutline;
            }

            return entry;
        }

        private string PickPhrase()
        {
            string[] phrases = guestPhrases != null && guestPhrases.Length > 0 ? guestPhrases : DefaultGuestPhrases;
            int index = PickRandomIndex(phrases.Length, lastPhraseIndex);
            lastPhraseIndex = index;
            return phrases[index];
        }

        private static int PickRandomIndex(int count, int previous)
        {
            if (count <= 1) return 0;
            if (previous < 0 || previous >= count) return Random.Range(0, count);

            int index = Random.Range(0, count - 1);
            return index >= previous ? index + 1 : index;
        }
    }
}
