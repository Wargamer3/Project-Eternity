using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's 32 hit numbers (NowHitValue). A new number takes the first one that is not showing; with all 32 showing, it is not shown.
    /// </summary>
    public class DungeonHitValues
    {
        public const int SlotCount = 32;

        public readonly DungeonHitValue[] ArrayHitValue;

        public DungeonHitValues()
        {
            ArrayHitValue = new DungeonHitValue[SlotCount];
            for (int H = 0; H < SlotCount; ++H)
            {
                ArrayHitValue[H] = new DungeonHitValue();
            }
        }

        /// <summary>
        /// HitValueEntry.
        /// </summary>
        public void Add(Vector3 Position, int Amount, DungeonHitValue.HitValueKinds Kind, bool FollowsPlayer)
        {
            foreach (DungeonHitValue ActiveValue in ArrayHitValue)
            {
                if (!ActiveValue.IsActive)
                {
                    ActiveValue.Set(Position, Amount, Kind, FollowsPlayer);
                    return;
                }
            }
        }

        /// <summary>
        /// A number that stays on the character hit.
        /// </summary>
        public void AddOnPlayer(DungeonPlayer HitPlayer, Vector3 Offset, int Amount)
        {
            foreach (DungeonHitValue ActiveValue in ArrayHitValue)
            {
                if (!ActiveValue.IsActive)
                {
                    ActiveValue.Set(Offset, Amount, DungeonHitValue.HitValueKinds.Player, true);
                    ActiveValue.FollowedPlayer = HitPlayer;
                    return;
                }
            }
        }

        /// <summary>
        /// The numbers on a character go on with the one that takes its place.
        /// </summary>
        public void FollowPlayer(DungeonPlayer OldPlayer, DungeonPlayer NewPlayer)
        {
            foreach (DungeonHitValue ActiveValue in ArrayHitValue)
            {
                if (ActiveValue.FollowedPlayer == OldPlayer)
                {
                    ActiveValue.FollowedPlayer = NewPlayer;
                }
            }
        }

        public void Update()
        {
            foreach (DungeonHitValue ActiveValue in ArrayHitValue)
            {
                ActiveValue.Update();
            }
        }

        public void Clear()
        {
            foreach (DungeonHitValue ActiveValue in ArrayHitValue)
            {
                ActiveValue.IsActive = false;
            }
        }
    }
}
