using UnityEngine;
using Tutorial;

public enum GlobalState
{
    AWAITING,
    ANIMATION,
    WORK,
    TUTORIAL
}

public enum Tools
{
    HAND,
    KNIFE
}

public static class GameState
{
    public static Interaction.DeskState deskState = Interaction.DeskState.INTERACTING;
    public static GlobalState state = GlobalState.AWAITING;
    public static Tools selectedTool = Tools.KNIFE;
    public static int dayNumber = 0;

    public static void BeginAnimation()
    {
        state = GlobalState.ANIMATION;
    }

    public static void EndAnimation()
    {
        state = GlobalState.WORK;
    }

    public static void GuestCycle()
    {
        if (Tutorial.TutorialManager.IsTutorialActive) return;
        if (MoodSystem.IsFired) return;

        DayCycle dayCycle = GameServices.Current.DayCycle;
        if (dayCycle != null)
        {
            dayCycle.OnGuestServiced();
            return;
        }

        Bell.RequestNextGuest();
    }
}
