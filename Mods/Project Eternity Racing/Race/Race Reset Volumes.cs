using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Puts back on the track the ships that enter the map's reset volumes, in every race mode, as the native FIResetVolume.Touch with m_bAutoReset.
    /// A bot's ship is reset as when the bot asks for it, so a ship that cannot be reset stays where it is.
    /// The player's ship is reset even when it tumbles, holds a spear or is hooked by one, as the native forced reset.
    /// </summary>
    public class RaceResetVolumes
    {
        private readonly RaceStandings Standings;
        private readonly ShipWorld World;
        private readonly RaceResets Resets;
        private readonly List<ResetVolume> ListResetVolume;

        public RaceResetVolumes(List<ResetVolume> ListResetVolume, RaceStandings Standings, ShipWorld World, RaceResets Resets)
        {
            this.ListResetVolume = ListResetVolume;
            this.Standings = Standings;
            this.World = World;
            this.Resets = Resets;
        }

        public void Update()
        {
            foreach (ResetVolume ActiveResetVolume in ListResetVolume)
            {
                foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
                {
                    Vehicule Ship = ShipProgress.Ship;
                    bool IsTouching = IsTouchingVolume(ActiveResetVolume, Ship);
                    bool WasTouching = ActiveResetVolume.ListShipTouching.Contains(Ship);

                    if (IsTouching && !WasTouching)
                    {
                        ActiveResetVolume.ListShipTouching.Add(Ship);
                        ResetEnteringShip(ShipProgress);
                    }
                    else if (!IsTouching && WasTouching)
                    {
                        ActiveResetVolume.ListShipTouching.Remove(Ship);
                    }
                }
            }
        }

        private void ResetEnteringShip(RaceProgress ShipProgress)
        {
            if (ShipProgress.IsBot)
            {
                Resets.ResetShip(ShipProgress.Ship);
            }
            else
            {
                Resets.ForceResetShip(ShipProgress.Ship);
            }
        }

        private bool IsTouchingVolume(ResetVolume ActiveResetVolume, Vehicule Ship)
        {
            foreach (TriggerHull ActiveHull in ActiveResetVolume.ListHull)
            {
                if (World.IsTriggerHullOverlappingBody(ActiveHull, Ship.Simulation.Body))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
