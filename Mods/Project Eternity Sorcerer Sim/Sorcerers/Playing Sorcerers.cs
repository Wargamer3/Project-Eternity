using System.Collections.Generic;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The sorcerers who stand in the open world. The logic of the world only knows the body that set off an event.
    /// </summary>
    public static class PlayingSorcerers
    {
        private static readonly List<Sorcerer> ListSorcerer = new List<Sorcerer>();

        public static void Add(Sorcerer EnteringSorcerer)
        {
            ListSorcerer.Add(EnteringSorcerer);
        }

        public static void Remove(Sorcerer LeavingSorcerer)
        {
            ListSorcerer.Remove(LeavingSorcerer);
        }

        public static IReadOnlyList<Sorcerer> GetSorcerers()
        {
            return ListSorcerer;
        }

        // Null for anyone who is not a sorcerer of a player.
        public static Sorcerer GetSorcerer(PlayerCharacter Body)
        {
            foreach (Sorcerer PlayingSorcerer in ListSorcerer)
            {
                if (PlayingSorcerer.Body == Body)
                {
                    return PlayingSorcerer;
                }
            }

            return null;
        }
    }
}
