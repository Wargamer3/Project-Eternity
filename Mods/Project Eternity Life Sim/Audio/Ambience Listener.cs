using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the ambience is heard from. An editor that moves its own focus places the listener on every update. Otherwise the
    // first local player's controlled character hears, or the point that player's camera looks at.
    public static class AmbienceListener
    {
        static bool IsPlaced;
        static Vector3 PlacedPosition;

        // A world position, X and Z on the ground and Y the height. It holds for the next ambience update only.
        public static void Place(Vector3 WorldPosition)
        {
            PlacedPosition = WorldPosition;
            IsPlaced = true;
        }

        // Takes the placed position, or the first local player's character or camera focus. A player in a dungeon hears no world.
        public static bool GetListenerPosition(IList<PlayerOverseer> ListLocalPlayer, out Vector3 WorldPosition)
        {
            if (IsPlaced)
            {
                IsPlaced = false;
                WorldPosition = PlacedPosition;
                return true;
            }

            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer == null || LocalPlayer.Session == null || LocalPlayer.Session.InDungeon)
                {
                    continue;
                }

                PlayerCharacter ListeningCharacter = LocalPlayer.Session.Controlled;
                if (ListeningCharacter != null && ListeningCharacter.SharedMapContex != null && ListeningCharacter.SharedMapContex.CurrentMapInfo != null)
                {
                    WorldPosition = ChunkOrigin.ModelWorld(ListeningCharacter.Position, ChunkOrigin.Shift(ListeningCharacter.SharedMapContex.CurrentMapInfo));
                    return true;
                }

                if (LocalPlayer.Camera != null)
                {
                    WorldPosition = LocalPlayer.Camera.LookAtTarget;
                    return true;
                }
            }

            WorldPosition = Vector3.Zero;
            return false;
        }
    }
}
