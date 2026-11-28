using System;
using UnityEngine;

public static class MoodSystem
{
    public const int StartScore = 50;
    public const int MaxScore = 100;
    public const int DismissScore = 0;

    public const int FoundForbiddenReward = 3;
    public const int CutPenalty = 3;
    public const int CorrectBoxReward = 2;
    public const int WrongBoxPenalty = 8;

    public const int MinDayDelta = -40;
    public const int MaxDayDelta = 20;

    public static int Score { get; private set; } = StartScore;
    public static int PendingDelta { get; private set; }
    public static bool IsFired { get; private set; }

    public static int FoundForbiddenToday { get; private set; }
    public static int CutsToday { get; private set; }
    public static int CorrectBoxesToday { get; private set; }
    public static int WrongBoxesToday { get; private set; }

    public static int LastDayFoundForbidden { get; private set; }
    public static int LastDayCuts { get; private set; }
    public static int LastDayCorrectBoxes { get; private set; }
    public static int LastDayWrongBoxes { get; private set; }

    public static event Action<int> OnScoreChanged;
    public static event Action<int> OnPendingChanged;
    public static event Action OnFired;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        Reset();
    }

    public static void Reset()
    {
        Score = StartScore;
        PendingDelta = 0;
        IsFired = false;

        FoundForbiddenToday = 0;
        CutsToday = 0;
        CorrectBoxesToday = 0;
        WrongBoxesToday = 0;

        LastDayFoundForbidden = 0;
        LastDayCuts = 0;
        LastDayCorrectBoxes = 0;
        LastDayWrongBoxes = 0;
    }

    public static void AddFoundForbidden(int count = 1)
    {
        if (count <= 0 || Tutorial.TutorialManager.IsTutorialActive) return;

        FoundForbiddenToday += count;
        AddPending(FoundForbiddenReward * count);
    }

    public static void AddCut()
    {
        if (Tutorial.TutorialManager.IsTutorialActive) return;

        CutsToday++;
        AddPending(-CutPenalty);
    }

    public static void AddBoxResult(bool correct)
    {
        if (Tutorial.TutorialManager.IsTutorialActive) return;

        if (correct)
        {
            CorrectBoxesToday++;
            AddPending(CorrectBoxReward);
        }
        else
        {
            WrongBoxesToday++;
            AddPending(-WrongBoxPenalty);
        }
    }

    private static void AddPending(int delta)
    {
        if (IsFired || delta == 0) return;

        PendingDelta += delta;
        OnPendingChanged?.Invoke(delta);
    }

    public static int CommitDay()
    {
        if (IsFired) return 0;

        LastDayFoundForbidden = FoundForbiddenToday;
        LastDayCuts = CutsToday;
        LastDayCorrectBoxes = CorrectBoxesToday;
        LastDayWrongBoxes = WrongBoxesToday;

        int before = Score;
        int clampedDelta = Mathf.Clamp(PendingDelta, MinDayDelta, MaxDayDelta);
        Score = Mathf.Clamp(Score + clampedDelta, DismissScore, MaxScore);
        PendingDelta = 0;

        FoundForbiddenToday = 0;
        CutsToday = 0;
        CorrectBoxesToday = 0;
        WrongBoxesToday = 0;

        OnPendingChanged?.Invoke(0);

        if (Score != before)
        {
            OnScoreChanged?.Invoke(Score);
        }

        return clampedDelta;
    }

    public static void FireNow()
    {
        if (IsFired) return;

        IsFired = true;
        GameState.deskState = Interaction.DeskState.IDLE;
        GameState.state = GlobalState.ANIMATION;
        Bell.Cancel();

        Effects.Sfx.PlayError();
        ShakeCamera();

        OnFired?.Invoke();
    }

    private static void ShakeCamera()
    {
        Effects.MouseParallax parallax = UnityEngine.Object.FindAnyObjectByType<Effects.MouseParallax>();
        if (parallax != null) parallax.Shake(0.12f, 0.45f);
    }
}
