using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one town treasure box opening (EdSetOpenItemBox, EdStepOpenItemBox and EdDrawOpenItemBox): for 40 ticks its lid (the node "top" of
    /// ibox_1.mds) swings back over the first 20, then stays open while the box fades away.
    /// </summary>
    public class DungeonTownBoxOpening
    {
        public const string LidNodeName = "top";
        private const int OpeningTicks = 40;
        private const int OpenTicks = 20;

        private Matrix World;
        private int TicksLeft;

        public DungeonTownBoxOpening()
        {
            World = Matrix.Identity;
            TicksLeft = 0;
        }

        public bool IsOpening
        {
            get
            {
                return TicksLeft > 0;
            }
        }

        public void Start(DungeonTownBox OpenedBox)
        {
            World = OpenedBox.GetWorld();
            TicksLeft = OpeningTicks;
        }

        public void Clear()
        {
            TicksLeft = 0;
        }

        public void Step()
        {
            if (TicksLeft > 0)
            {
                --TicksLeft;
            }
        }

        public Matrix GetWorld()
        {
            return World;
        }

        /// <summary>
        /// The lid's turn about X: a quarter turn back once open.
        /// </summary>
        public float GetLidTurn()
        {
            int ClosedTicks = Math.Max(0, TicksLeft - OpenTicks);
            return -(MathHelper.PiOver2 - MathHelper.PiOver2 * ClosedTicks / OpenTicks);
        }

        public float GetOpacity()
        {
            return Math.Min(1f, TicksLeft / (float)OpenTicks);
        }
    }
}
