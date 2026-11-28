using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MoodUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup moodGroup;
    [SerializeField] private TMP_Text counterLabel;
    [SerializeField] private Image[] pips = new Image[0];

    [SerializeField] private CanvasGroup fireGroup;
    [SerializeField] private TMP_Text fireLabel;

    private const float ScaleBarWidth = 130f;
    private const float ScaleBarHeight = 16f;
    private const float ScaleBarPadding = 2f;

    private static readonly Color LowColor = new Color(0.92f, 0.24f, 0.2f, 1f);
    private static readonly Color MidColor = new Color(0.98f, 0.64f, 0.22f, 1f);
    private static readonly Color HighColor = new Color(0.36f, 0.78f, 0.45f, 1f);
    private static readonly Color TrackColor = new Color(0.18f, 0.2f, 0.26f, 0.85f);
    private static readonly Color NormalTextColor = new Color(1f, 0.92f, 0.78f, 1f);
    private static readonly Color WarningTextColor = new Color(1f, 0.52f, 0.42f, 1f);

    private RectTransform moodRect;
    private RectTransform scaleFill;
    private Image scaleFillImage;
    private float showTime;
    private float shakeTimer;
    private bool wasFired;

    private void Awake()
    {
        if (moodGroup != null) moodRect = moodGroup.GetComponent<RectTransform>();

        if (fireGroup != null)
        {
            fireGroup.alpha = 0f;
            fireGroup.gameObject.SetActive(false);
        }

        MoodSystem.Reset();

        BuildScaleBar();
        ApplyMoodAlpha(0f);
        RefreshScore();

        MoodSystem.OnScoreChanged += HandleScoreChanged;
        MoodSystem.OnPendingChanged += HandlePendingChanged;
        MoodSystem.OnFired += HandleFired;
    }

    private void OnDestroy()
    {
        MoodSystem.OnScoreChanged -= HandleScoreChanged;
        MoodSystem.OnPendingChanged -= HandlePendingChanged;
        MoodSystem.OnFired -= HandleFired;
    }

    private void HandleScoreChanged(int score)
    {
        showTime = 2.5f;
        RefreshScore();
    }

    private void HandlePendingChanged(int delta)
    {
        if (delta == 0) return;

        showTime = 2.5f;

        if (delta < 0)
        {
            shakeTimer = 0.32f;
            Effects.Sfx.PlayMistake();
        }
    }

    private void HandleFired()
    {
        wasFired = true;
        showTime = 0f;

        if (fireGroup != null)
        {
            fireGroup.gameObject.SetActive(true);
            fireGroup.alpha = 0f;
        }

        Effects.Sfx.PlayError();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (moodGroup != null)
        {
            moodGroup.alpha = Mathf.MoveTowards(moodGroup.alpha, 1f, dt * 4f);

            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float amount = shakeTimer / 0.32f;

                if (moodRect != null)
                {
                    moodRect.anchoredPosition =
                        new Vector2(Mathf.Sin(Time.unscaledTime * 90f) * 10f * amount, 0f);
                }
            }
            else if (moodRect != null)
            {
                moodRect.anchoredPosition = Vector2.zero;
            }

            if (showTime > 0f)
            {
                showTime -= dt;
                moodGroup.alpha = 1f;
            }
        }

        if (fireGroup != null && fireGroup.gameObject.activeSelf)
        {
            fireGroup.alpha = Mathf.MoveTowards(fireGroup.alpha, 1f, dt * 3f);

            if (fireLabel != null)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.04f;
                fireLabel.transform.localScale = Vector3.one * pulse;
            }

            if (wasFired
                && fireGroup.alpha > 0.85f
                && Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame)
            {
                wasFired = false;

                Scene scene = SceneManager.GetActiveScene();
                if (scene.buildIndex >= 0)
                {
                    SceneManager.LoadScene(scene.buildIndex);
                }
                else
                {
                    SceneManager.LoadScene(scene.name);
                }
            }
        }
    }

    private void ApplyMoodAlpha(float alpha)
    {
        if (moodGroup != null) moodGroup.alpha = alpha;
    }

    private void BuildScaleBar()
    {
        if (moodGroup == null) return;

        if (pips != null)
        {
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] != null) pips[i].gameObject.SetActive(false);
            }
        }

        RectTransform root = moodGroup.GetComponent<RectTransform>();
        if (root == null) return;

        GameObject trackObject = new GameObject("ScaleTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackObject.transform.SetParent(root, false);

        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(1f, 0.5f);
        trackRect.anchorMax = new Vector2(1f, 0.5f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.anchoredPosition = new Vector2(-6f, 0f);
        trackRect.sizeDelta = new Vector2(ScaleBarWidth, ScaleBarHeight);

        Image trackImage = trackObject.GetComponent<Image>();
        trackImage.color = TrackColor;
        trackImage.raycastTarget = false;

        GameObject fillObject = new GameObject("ScaleFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillObject.transform.SetParent(trackObject.transform, false);

        scaleFill = fillObject.GetComponent<RectTransform>();
        scaleFill.anchorMin = new Vector2(0f, 0f);
        scaleFill.anchorMax = new Vector2(0f, 1f);
        scaleFill.pivot = new Vector2(0f, 0.5f);
        scaleFill.anchoredPosition = new Vector2(ScaleBarPadding, 0f);
        scaleFill.sizeDelta = new Vector2(0f, -ScaleBarPadding * 2f);

        scaleFillImage = fillObject.GetComponent<Image>();
        scaleFillImage.raycastTarget = false;
    }

    private void RefreshScore()
    {
        float fraction = Mathf.Clamp01(MoodSystem.Score / (float)MoodSystem.MaxScore);

        if (scaleFill != null)
        {
            float usable = Mathf.Max(0f, ScaleBarWidth - ScaleBarPadding * 2f);
            scaleFill.sizeDelta = new Vector2(usable * fraction, -ScaleBarPadding * 2f);
        }

        if (scaleFillImage != null)
        {
            scaleFillImage.color = ScaleColor(fraction);
        }

        if (counterLabel != null)
        {
            counterLabel.text = $"ШКАЛА {MoodSystem.Score}/{MoodSystem.MaxScore}";
            counterLabel.color = MoodSystem.Score <= 15 ? WarningTextColor : NormalTextColor;
        }
    }

    private static Color ScaleColor(float fraction)
    {
        if (fraction <= 0.2f) return LowColor;
        if (fraction <= 0.5f) return MidColor;
        return HighColor;
    }
}
