using UnityEngine;

public static class EconomySystem
{
    public const int DailyBaseReward = 40;
    public const int ErrorPenalty = 10;
    public const int MaxDailyPenalty = 40;

    private const string BalanceKey = "SweetsHere.CurrencyBalance";

    public static int Balance { get; private set; }
    public static int ErrorsToday { get; private set; }

    public static int LastDayErrors { get; private set; }
    public static int LastDayPayout { get; private set; }

    public static event System.Action<int> OnBalanceChanged;
    public static event System.Action<int> OnErrorsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        Load();
    }

    public static void Load()
    {
        Balance = Mathf.Max(0, PlayerPrefs.GetInt(BalanceKey, 0));
        ErrorsToday = 0;
        LastDayErrors = 0;
        LastDayPayout = 0;
    }

    public static void ResetDay()
    {
        ErrorsToday = 0;
        OnErrorsChanged?.Invoke(0);
    }

    public static void RegisterError(int count = 1)
    {
        if (count <= 0) return;
        if (Tutorial.TutorialManager.IsTutorialActive) return;

        ErrorsToday += count;
        OnErrorsChanged?.Invoke(ErrorsToday);
    }

    public static int CalculatePayout()
    {
        int payout = DailyBaseReward - ErrorsToday * ErrorPenalty;
        return Mathf.Clamp(payout, -MaxDailyPenalty, DailyBaseReward);
    }

    public static int CommitDay()
    {
        LastDayErrors = ErrorsToday;
        LastDayPayout = CalculatePayout();

        Balance = Mathf.Max(0, Balance + LastDayPayout);
        PlayerPrefs.SetInt(BalanceKey, Balance);
        PlayerPrefs.Save();

        ErrorsToday = 0;

        OnErrorsChanged?.Invoke(0);
        OnBalanceChanged?.Invoke(Balance);

        return LastDayPayout;
    }

    public static void ResetAll()
    {
        Balance = 0;
        ErrorsToday = 0;
        LastDayErrors = 0;
        LastDayPayout = 0;

        PlayerPrefs.DeleteKey(BalanceKey);
        PlayerPrefs.Save();

        OnErrorsChanged?.Invoke(0);
        OnBalanceChanged?.Invoke(Balance);
    }
}
