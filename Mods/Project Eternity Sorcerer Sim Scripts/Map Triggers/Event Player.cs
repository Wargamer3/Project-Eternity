using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Who can read a screen that an event opens.
    public static class EventPlayer
    {
        // The player who controls the character who set off the event and has no menu open, or null.
        public static PlayerOverseer GetFreePlayer(WorldLogic Logic)
        {
            foreach (PlayerOverseer LocalPlayer in Logic.Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session.Controlled != null && LocalPlayer.Session.Controlled == Logic.EventCharacter && LocalPlayer.IsPlayingInWorld())
                {
                    return LocalPlayer;
                }
            }

            return null;
        }
    }
}
