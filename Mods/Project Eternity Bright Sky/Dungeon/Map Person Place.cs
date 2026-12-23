using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place of place.cfg (NPC_PLACE) someone of a map can be given: its map, where they stand or sit, and the way they walk from there.
    /// </summary>
    public class MapPersonPlace
    {
        /// <summary>
        /// CVillagerMngr::Step's speed for a place without its own.
        /// </summary>
        private const float DefaultWalkSpeed = 0.8f;

        public readonly int MapNumber;
        public Vector3 Position;
        public float Facing;
        public bool IsSitting;
        public bool IsRunning;
        public bool HasShadow;
        public float WalkSpeed;

        /// <summary>
        /// TALK_OFFSET: how far in front of them the party talks to them, over a counter.
        /// </summary>
        public float TalkReach;

        /// <summary>
        /// The stops of their way, empty for those who stay.
        /// </summary>
        public readonly List<MapPersonStop> ListStop;

        public MapPersonPlace(int MapNumber)
        {
            this.MapNumber = MapNumber;
            Position = Vector3.Zero;
            Facing = 0f;
            IsSitting = false;
            IsRunning = false;
            HasShadow = true;
            WalkSpeed = DefaultWalkSpeed;
            TalkReach = 0f;
            ListStop = new List<MapPersonStop>();
        }

        /// <summary>
        /// One statement between the place's NPC_PLACE and NPC_PLACE_END.
        /// </summary>
        public void Read(GridMapStatement ActiveStatement)
        {
            switch (ActiveStatement.Tag)
            {
                case "PLACE_POS":
                    Position = new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2));
                    Facing = ActiveStatement.GetNumber(3);
                    break;

                case "MOVE_TO":
                    ListStop.Add(new MapPersonStop(new Vector3(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1), ActiveStatement.GetNumber(2))));
                    break;

                case "WAIT":
                    if (ListStop.Count > 0)
                    {
                        ListStop[ListStop.Count - 1].WaitTicks = ActiveStatement.GetInteger(1);
                    }

                    break;

                case "MOTION":
                    IsSitting = ActiveStatement.GetText(0) == "sit";
                    break;

                case "MOVE_MOTION":
                    IsRunning = ActiveStatement.GetText(0) == "run";
                    break;

                case "MOVE_SPEED":
                    WalkSpeed = ActiveStatement.GetNumber(0);
                    break;

                case "TALK_OFFSET":
                    TalkReach = ActiveStatement.GetNumber(2);
                    break;

                case "SHADOW":
                    HasShadow = ActiveStatement.GetInteger(0) != 0;
                    break;
            }
        }
    }
}
