using UnityEngine;

public class GameServices : MonoBehaviour
{
    private static GameServices current;

    private DayCycle dayCycle;
    private Bell bell;
    private Guests.Handler guests;
    private Packages.Handler packages;
    private Interaction.Menu menu;
    private Tooling.ToolSystem tools;
    private Sweets.InspectionRules rules;
    private Sweets.LootSpawner loot;
    private Tutorial.TutorialManager tutorial;
    private Transform cuttingArea;
    private GameObject background;
    private GameObject deskObject;
    private Transform stickerArea;
    private bool subscribed;

    public static GameServices Current
    {
        get
        {
            if (current == null)
            {
                GameObject host = new GameObject("GameServices");
                current = host.AddComponent<GameServices>();
            }

            return current;
        }
    }

    public DayCycle DayCycle => Resolve(ref dayCycle);
    public Bell Bell => Resolve(ref bell);
    public Guests.Handler Guests => Resolve(ref guests);
    public Packages.Handler Packages => Resolve(ref packages);
    public Interaction.Menu Menu => Resolve(ref menu);
    public Tooling.ToolSystem Tools => Resolve(ref tools);
    public Sweets.InspectionRules Rules => Resolve(ref rules);
    public Sweets.LootSpawner Loot => Resolve(ref loot);
    public Tutorial.TutorialManager Tutorial => Resolve(ref tutorial);

    public Transform CuttingArea
    {
        get
        {
            if (cuttingArea == null)
            {
                GameObject area = GameObject.Find("CuttingMenu/CuttingArea");
                if (area != null) cuttingArea = area.transform;
            }

            return cuttingArea;
        }
    }

    public GameObject Background
    {
        get
        {
            if (background == null) background = GameObject.Find("BackGround");
            return background;
        }
    }

    public GameObject DeskObject
    {
        get
        {
            if (deskObject == null) deskObject = GameObject.Find("Desk/DeskObject/");
            return deskObject;
        }
    }

    public Transform StickerArea
    {
        get
        {
            if (stickerArea == null)
            {
                GameObject area = GameObject.Find("BackGround/StickerSpawningArea");
                if (area != null) stickerArea = area.transform;
            }

            return stickerArea;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        _ = Current;
    }

    private void Awake()
    {
        if (current != null && current != this)
        {
            Destroy(gameObject);
            return;
        }

        current = this;
        Subscribe();
    }

    private void OnDestroy()
    {
        GameEvents.PackageDelivered -= OnPackageDelivered;
        if (current == this) current = null;
    }

    private void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;
        GameEvents.PackageDelivered += OnPackageDelivered;
    }

    private static T Resolve<T>(ref T field) where T : Object
    {
        if (field == null) field = FindAnyObjectByType<T>();
        return field;
    }

    public DayCycle EnsureDayCycle()
    {
        if (DayCycle == null)
        {
            GameObject host = new GameObject("DayCycle");
            dayCycle = host.AddComponent<DayCycle>();
        }

        return dayCycle;
    }

    public Tooling.ToolSystem EnsureTools()
    {
        if (Tools == null)
        {
            GameObject host = new GameObject("ToolSystem");
            tools = host.AddComponent<Tooling.ToolSystem>();
        }

        return tools;
    }

    private void OnPackageDelivered(GameEvents.DeliveryInfo info)
    {
        if (global::Tutorial.TutorialManager.IsTutorialActive) return;

        if (info.FoundForbidden > 0) MoodSystem.AddFoundForbidden(info.FoundForbidden);
        MoodSystem.AddBoxResult(info.CorrectBox);

        if (!info.HasProblem) return;

        EconomySystem.RegisterError();
        global::Guests.Boss.QueueScolding(info.Scolding);
    }
}
