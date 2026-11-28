using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DaySummaryUI : MonoBehaviour
{
    [SerializeField] private GameObject panelGo;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private TMP_Text statsLabel;
    [SerializeField] private GameObject unlockGroup;
    [SerializeField] private TMP_Text unlockLabel;
    [SerializeField] private RectTransform continueBtn;
    [SerializeField] private TMP_Text btnLabel;
    [SerializeField] private Color hoverColor = new Color(1f, 0.78f, 0.42f, 1f);
    [SerializeField] private float revealDur = 1.2f;
    [SerializeField] private float revealCps = 45f;
    [SerializeField] private float charSpawnDur = 0.14f;
    [SerializeField] private float charLift = 8f;

    private static readonly Color NormalBtnColor = new Color(0.92f, 0.9f, 0.84f, 1f);

    private Action onDone;
    private Vector3 btnBaseScale = Vector3.one;
    private Coroutine revealRoutine;
    private bool isShown;
    private bool canClick;

    private void Awake()
    {
        if (panelGo != null) panelGo.SetActive(false);
        if (continueBtn != null) btnBaseScale = continueBtn.localScale;
    }

    private void OnDisable()
    {
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        isShown = false;
        canClick = false;
        onDone = null;
    }

    private void Update()
    {
        if (!isShown || Mouse.current == null) return;

        if (!canClick)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                SkipReveal();
            }

            return;
        }

        if (continueBtn == null) return;

        bool overBtn = RectTransformUtility.RectangleContainsScreenPoint(
            continueBtn,
            Mouse.current.position.ReadValue(),
            null);

        SetHovered(overBtn);

        if (overBtn && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Continue();
        }
    }

    public void Show(int day, int served, int scoreBefore, int scoreAfter, int dayDelta, string unlock, Action onContinue, int payout = 0)
    {
        onDone = onContinue;
        isShown = true;
        canClick = false;

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        if (panelGo != null) panelGo.SetActive(true);

        if (titleLabel != null)
        {
            titleLabel.text = $"ИТОГИ ДНЯ {day}";
        }

        if (statsLabel != null)
        {
            string deltaColor = dayDelta >= 0 ? "#9fe3a1" : "#ff9a62";
            string deltaText = dayDelta > 0 ? $"+{dayDelta}" : dayDelta.ToString();
            string scoreColor = scoreAfter <= 0 ? "#ff6b6b" : (scoreAfter <= 15 ? "#ff9a62" : "#9fe3a1");

            string verdict = scoreAfter <= 0
                ? "УВОЛЬНЕНИЕ"
                : $"До увольнения: {scoreAfter}";

            string payColor = payout > 0 ? "#9fe3a1" : (payout < 0 ? "#ff6b6b" : "#d8d2c4");
            string payText = payout > 0 ? $"+{payout}" : payout.ToString();
            string payLabel = payout > 0
                ? "Премия за смену"
                : (payout < 0 ? "Штраф за ошибки" : "Оплата за смену");

            statsLabel.text =
                $"Обслужено посылок: {served}\n" +
                $"Найдено запрещёнки: +{MoodSystem.LastDayFoundForbidden * MoodSystem.FoundForbiddenReward}\n" +
                $"Разрезов: -{MoodSystem.LastDayCuts * MoodSystem.CutPenalty}\n" +
                $"Верных коробок: +{MoodSystem.LastDayCorrectBoxes * MoodSystem.CorrectBoxReward}\n" +
                $"Ошибок в коробках: -{MoodSystem.LastDayWrongBoxes * MoodSystem.WrongBoxPenalty}\n" +
                $"{payLabel}: <color={payColor}>{payText}</color> • Баланс: {EconomySystem.Balance} монет\n" +
                $"Шкала: <color={scoreColor}>{scoreBefore} → {scoreAfter}</color> / {MoodSystem.MaxScore} (<color={deltaColor}>{deltaText}</color>)\n" +
                verdict;
        }

        bool hasUnlock = !string.IsNullOrWhiteSpace(unlock);

        if (unlockGroup != null)
        {
            unlockGroup.SetActive(hasUnlock);
        }

        if (unlockLabel != null)
        {
            unlockLabel.text = hasUnlock
                ? $"НОВЫЙ ИНСТРУМЕНТ\n{unlock}"
                : string.Empty;
        }

        SetHovered(false);
        SetAlpha(titleLabel, 0f);
        SetAlpha(statsLabel, 1f);
        SetAlpha(unlockLabel, 0f);
        SetAlpha(btnLabel, 0f);

        if (statsLabel != null)
        {
            statsLabel.maxVisibleCharacters = 99999;
            statsLabel.ForceMeshUpdate();
        }

        revealRoutine = StartCoroutine(RevealRoutine());
    }

    public void Hide()
    {
        isShown = false;
        canClick = false;
        onDone = null;

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        if (panelGo != null) panelGo.SetActive(false);
    }

    private IEnumerator RevealRoutine()
    {
        float charInterval = revealCps > 0f ? 1f / revealCps : 0f;

        TMP_TextInfo textInfo = null;
        int totalCharacters = 0;
        Color32 baseColor = Color.white;
        Vector3[][] baseVertices = null;
        Color32[][] baseColors = null;

        if (statsLabel != null)
        {
            statsLabel.alpha = 1f;
            statsLabel.ForceMeshUpdate();

            textInfo = statsLabel.textInfo;
            totalCharacters = textInfo.characterCount;
            baseColor = statsLabel.color;

            baseVertices = new Vector3[textInfo.meshInfo.Length][];
            baseColors = new Color32[textInfo.meshInfo.Length][];

            Color32 hiddenColor = new Color32(baseColor.r, baseColor.g, baseColor.b, 0);

            for (int m = 0; m < textInfo.meshInfo.Length; m++)
            {
                baseVertices[m] = (Vector3[])textInfo.meshInfo[m].vertices.Clone();
                baseColors[m] = (Color32[])textInfo.meshInfo[m].colors32.Clone();

                Color32[] colors = textInfo.meshInfo[m].colors32;
                for (int c = 0; c < colors.Length; c++)
                {
                    colors[c] = new Color32(baseColors[m][c].r, baseColors[m][c].g, baseColors[m][c].b, hiddenColor.a);
                }
            }

            statsLabel.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        float typeDuration = totalCharacters > 0
            ? (totalCharacters - 1) * charInterval + Mathf.Max(0f, charSpawnDur)
            : 0f;

        float dur = Mathf.Max(Mathf.Max(0.05f, revealDur), typeDuration + 0.15f);
        float elapsed = 0f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);

            SetAlpha(titleLabel, Stage(t, 0f, 0.18f));
            SetAlpha(unlockLabel, Stage(t, 0.45f, 0.7f));
            SetAlpha(btnLabel, Stage(t, 0.62f, 0.86f));

            if (textInfo != null && baseVertices != null && baseColors != null && totalCharacters > 0)
            {
                AnimateCharacters(textInfo, baseVertices, baseColors, elapsed, charInterval);
                statsLabel.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            }

            yield return null;
        }

        FinishReveal();
        revealRoutine = null;
        canClick = true;
    }

    private void AnimateCharacters(
        TMP_TextInfo textInfo,
        Vector3[][] baseVertices,
        Color32[][] baseColors,
        float elapsed,
        float charInterval)
    {
        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible) continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;

            Vector3[] verts = textInfo.meshInfo[matIndex].vertices;
            Color32[] colors = textInfo.meshInfo[matIndex].colors32;
            Vector3[] origVerts = baseVertices[matIndex];
            Color32[] origColors = baseColors[matIndex];

            float charStartTime = i * charInterval;
            float k = charSpawnDur > 0f
                ? Mathf.Clamp01((elapsed - charStartTime) / charSpawnDur)
                : (elapsed >= charStartTime ? 1f : 0f);

            float ease = 1f - Mathf.Pow(1f - k, 3f);
            Vector3 offset = new Vector3(0f, -charLift * (1f - ease), 0f);

            for (int v = 0; v < 4; v++)
            {
                int index = vertIndex + v;
                Color32 baseColor = origColors[index];
                byte alpha = (byte)Mathf.RoundToInt(baseColor.a * ease);

                verts[index] = origVerts[index] + offset;
                colors[index] = new Color32(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
        }
    }

    private void FinishReveal()
    {
        SetAlpha(titleLabel, 1f);
        SetAlpha(statsLabel, 1f);
        SetAlpha(unlockLabel, 1f);
        SetAlpha(btnLabel, 1f);

        if (statsLabel != null)
        {
            statsLabel.ForceMeshUpdate();
        }
    }

    private void SkipReveal()
    {
        if (!isShown || canClick) return;

        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        FinishReveal();
        canClick = true;
    }

    private static float Stage(float t, float from, float to)
    {
        if (to <= from) return t >= to ? 1f : 0f;

        float k = Mathf.Clamp01((t - from) / (to - from));
        return k * k * (3f - 2f * k);
    }

    private static void SetAlpha(TMP_Text label, float alpha)
    {
        if (label != null) label.alpha = alpha;
    }

    private void Continue()
    {
        if (!isShown || !canClick) return;

        Action callback = onDone;
        Hide();
        callback?.Invoke();
    }

    private void SetHovered(bool state)
    {
        if (continueBtn != null)
        {
            continueBtn.localScale = state ? btnBaseScale * 1.04f : btnBaseScale;
        }

        if (btnLabel != null)
        {
            btnLabel.color = state ? hoverColor : NormalBtnColor;
        }
    }
}
