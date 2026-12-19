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
