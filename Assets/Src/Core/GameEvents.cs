using System;

public static class GameEvents
{
    public struct DeliveryInfo
    {
        public int FoundForbidden;
        public bool CorrectBox;
        public bool HasProblem;
        public string Scolding;
    }

    public static event Action<int> DayStarted;
    public static event Action PackagePrepared;
    public static event Action<DeliveryInfo> PackageDelivered;
    public static event Action<int> MoodChanged;
    public static event Action<int> BalanceChanged;

    public static void RaiseDayStarted(int day)
    {
        DayStarted?.Invoke(day);
    }

    public static void RaisePackagePrepared()
    {
        PackagePrepared?.Invoke();
    }

    public static void RaisePackageDelivered(DeliveryInfo info)
    {
        PackageDelivered?.Invoke(info);
    }

    public static void RaiseMoodChanged(int score)
    {
        MoodChanged?.Invoke(score);
    }

    public static void RaiseBalanceChanged(int balance)
    {
        BalanceChanged?.Invoke(balance);
    }
}
