using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DayCycle : MonoBehaviour
{
    [SerializeField] private int firstDay = 1;
    [SerializeField, Min(1)] private int guestsPerDay = 3;

    [SerializeField] private float fadeDur = 0.6f;
    [SerializeField] private float textFadeDur = 0.35f;
    [SerializeField] private float workOverHold = 1.2f;
    [SerializeField] private float dayTitleHold = 1.2f;
    [SerializeField] private float summaryFadeDur = 1.4f;

    [SerializeField] private string workOverText = "Работа окончена.";
    [SerializeField] private string dayTextFormat = "День {0}";

    [SerializeField] private DaySummaryUI daySummary;

    private static DayCycle instance;

    public bool IsDayEnding => !isTransitioning && servedToday + 1 >= Mathf.Max(1, guestsPerDay);

    private Canvas overlayCanvas;
    private Image fadeImage;
    private TMP_Text label;
    private int servedToday;
    private bool isTransitioning;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        Guests.Boss.ResetState();
        BuildOverlay();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        StartCoroutine(BeginFirstDayWhenReady());
    }

    private IEnumerator BeginFirstDayWhenReady()
    {
        while (Tutorial.TutorialManager.IsTutorialActive)
        {
            yield return null;
        }

        yield return BeginDayRoutine(firstDay, showWorkOver: false);
    }

    public void OnGuestServiced()
    {
        if (isTransitioning || MoodSystem.IsFired) return;

        servedToday++;

        if (servedToday >= Mathf.Max(1, guestsPerDay))
        {
            StartCoroutine(EndDayRoutine());
        }
        else
        {
            Bell.RequestNextGuest();
        }
    }

    private IEnumerator EndDayRoutine()
    {
        isTransitioning = true;
        GameState.state = GlobalState.ANIMATION;
        GameState.deskState = Interaction.DeskState.IDLE;
        Cutting.Cutter.ClearCutRecords();
        Bell.Cancel();

        int completedDay = GameState.dayNumber;
        int scoreBefore = MoodSystem.Score;
        int dayDelta = MoodSystem.CommitDay();
        int scoreAfter = MoodSystem.Score;
        int payout = EconomySystem.CommitDay();
        string unlock = GetUnlockForDay(completedDay + 1);
        bool hasSummary = daySummary != null;

        if (hasSummary)
        {
            ShowOverlay();
            SetOverlayAlpha(0f);
            yield return FadeOverlayRoutine(0f, 1f, summaryFadeDur);

            bool continued = false;
            daySummary.Show(completedDay, servedToday, scoreBefore, scoreAfter, dayDelta, unlock, () => continued = true, payout);

            while (!continued)
            {
                yield return null;
            }

            daySummary.Hide();
        }

        if (MoodSystem.Score <= MoodSystem.DismissScore)
        {
            MoodSystem.FireNow();
            yield break;
        }

        yield return BeginDayRoutine(completedDay + 1, showWorkOver: false, overlayBlack: hasSummary);
    }

    private IEnumerator BeginDayRoutine(int dayNumber, bool showWorkOver, bool overlayBlack = false)
    {
        isTransitioning = true;
        GameState.state = GlobalState.ANIMATION;
        GameState.deskState = Interaction.DeskState.IDLE;
        Cutting.Cutter.ClearCutRecords();
        Bell.Cancel();

        ShowOverlay();

        if (showWorkOver)
        {
            SetOverlayAlpha(0f);
            yield return FadeOverlayRoutine(0f, 1f, fadeDur);
            yield return ShowTextRoutine(workOverText, workOverHold);
        }
        else if (!overlayBlack)
        {
            SetOverlayAlpha(1f);
        }

        GameState.dayNumber = dayNumber;

        Sweets.DaySchedule.DayConfig dayConfig = Sweets.DaySchedule.GetDay(dayNumber);
        if (dayConfig != null)
        {
            guestsPerDay = Mathf.Max(1, Random.Range(dayConfig.GuestsMin, dayConfig.GuestsMax + 1));
        }

        yield return ShowTextRoutine(string.Format(dayTextFormat, dayNumber), dayTitleHold);

        yield return FadeOverlayRoutine(1f, 0f, fadeDur);
        HideOverlay();

        servedToday = 0;
        EconomySystem.ResetDay();

        GameEvents.RaiseDayStarted(dayNumber);

        GameState.deskState = Interaction.DeskState.INTERACTING;
        GameState.state = GlobalState.WORK;
        isTransitioning = false;

        Bell.RequestNextGuest();
    }

    private static string GetUnlockForDay(int day)
    {
        if (day == Tooling.ToolSystem.KnifeUnlockDay) return "Ножницы";
        return null;
    }

    private IEnumerator ShowTextRoutine(string text, float holdDuration)
    {
        SetText(text);
        yield return FadeTextRoutine(0f, 1f, textFadeDur);
        yield return new WaitForSecondsRealtime(holdDuration);
        yield return FadeTextRoutine(1f, 0f, textFadeDur);
        SetText(string.Empty);
    }

    private IEnumerator FadeOverlayRoutine(float from, float to, float dur)
    {
        if (dur <= 0f)
        {
            SetOverlayAlpha(to);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            SetOverlayAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetOverlayAlpha(to);
    }

    private IEnumerator FadeTextRoutine(float from, float to, float dur)
    {
        if (dur <= 0f)
        {
            SetTextAlpha(to);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            SetTextAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetTextAlpha(to);
    }

    private void ShowOverlay()
    {
        if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(true);
    }

    private void HideOverlay()
    {
        if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(false);
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (fadeImage == null) return;

        Color color = fadeImage.color;
        color.a = alpha;
        fadeImage.color = color;
    }

    private void SetText(string text)
    {
        if (label != null) label.text = text;
    }

    private void SetTextAlpha(float alpha)
    {
        if (label != null) label.alpha = alpha;
    }

    private void BuildOverlay()
    {
        GameObject canvasObject = new GameObject("DayOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        overlayCanvas = canvasObject.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 2450;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject fadeObject = new GameObject("Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fadeObject.transform.SetParent(canvasObject.transform, false);

        fadeImage = fadeObject.GetComponent<Image>();
        fadeImage.raycastTarget = false;
        fadeImage.color = new Color(0f, 0f, 0f, 1f);
        Stretch(fadeImage.rectTransform);

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(canvasObject.transform, false);

        label = textObject.GetComponent<TMP_Text>();
        label.text = string.Empty;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 52f;
        label.color = Color.white;
        label.raycastTarget = false;
        label.alpha = 0f;
        Stretch(label.rectTransform);

        TMP_FontAsset pixelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/04b03-Cyrillic SDF");
        if (pixelFont != null)
        {
            label.font = pixelFont;
        }

        overlayCanvas.gameObject.SetActive(false);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
