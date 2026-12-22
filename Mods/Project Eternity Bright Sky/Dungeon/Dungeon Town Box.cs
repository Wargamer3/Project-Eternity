using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A treasure box of a town map or of one of its houses (EdInitEventPoint's EPARTS_FUNC_ITEM_BOX, kind 17): the item its Values.X names,
    /// Values.Y of them, there while its map flag is clear, the frame it stands by is drawn and the town's dungeon was gone down to floor
    /// Values.Z. OK in front of it gives the item and sets the flag.
    /// </summary>
    public class DungeonTownBox
    {
        /// <summary>
        /// EdInitEventPoint's trigger_range of a box; its height goes from 1 below the player to 20 above (EdGetEvent).
        /// </summary>
        public const float TriggerDistance = 15f;
        private const float LowestHeight = -1f;
        private const float HighestHeight = 20f;

        /// <summary>
        /// EdEventPointCpPoly: the box blocks as a character 3 wide, by walls 30 up and down.
        /// </summary>
        private const float BodyWidth = 3f;
        private const float WallHeight = 30f;
        private const int WallCount = 8;
        private const int NoFootSound = 0;

        /// <summary>
        /// A box on no georama plot: one of the town's own ground or of a house.
        /// </summary>
        public const int NoPlot = -1;

        public readonly Vector3 Position;
        public readonly float Turn;
        public readonly int ItemNumber;
        public readonly int Count;
        public readonly int Flag;

        /// <summary>
        /// The floor, counted from 1, the town's dungeon must have been gone down to; 0 for none.
        /// </summary>
        public readonly int NeededFloor;
        public readonly string FrameName;
        public readonly int Plot;

        public DungeonTownBox(Vector3 Position, float Turn, int ItemNumber, int Count, int Flag, int NeededFloor, string FrameName, int Plot)
        {
            this.Position = Position;
            this.Turn = Turn;
            this.ItemNumber = ItemNumber;
            this.Count = Count;
            this.Flag = Flag;
            this.NeededFloor = NeededFloor;
            this.FrameName = FrameName;
            this.Plot = Plot;
        }

        /// <summary>
        /// The boxes of a part's records (the part named PartName in its scene.scn), placed by World, which turns them by WorldTurn.
        /// </summary>
        public static void AddBoxes(List<DungeonTownBox> ListBox, List<DungeonSceneFunction> ListFunction, string PartName, Matrix World, float WorldTurn, int Plot)
        {
            foreach (DungeonSceneFunction ActiveFunction in ListFunction)
            {
                if (ActiveFunction.Kind != DungeonSceneFunction.ItemBoxKind || ActiveFunction.PartName != PartName || (int)ActiveFunction.Values.X <= 0)
                {
                    continue;
                }

                ListBox.Add(new DungeonTownBox(Vector3.Transform(ActiveFunction.Position, World), MathHelper.WrapAngle(ActiveFunction.Rotation.Y + WorldTurn),
                    (int)ActiveFunction.Values.X, Math.Max(1, (int)ActiveFunction.Values.Y), ActiveFunction.CompletionFlag, (int)ActiveFunction.Values.Z,
                    DungeonCollisionMesh.GetBaseName(ActiveFunction.FrameName), Plot));
            }
        }

        /// <summary>
        /// EdGetEvent: the first box the player stands in front of, or null.
        /// </summary>
        public static DungeonTownBox Find(List<DungeonTownBox> ListBox, Vector3 PlayerPosition)
        {
            foreach (DungeonTownBox ActiveBox in ListBox)
            {
                if (ActiveBox.IsReached(PlayerPosition))
                {
                    return ActiveBox;
                }
            }

            return null;
        }

        public bool IsReached(Vector3 PlayerPosition)
        {
            float Height = Position.Y - PlayerPosition.Y;
            if (Height < LowestHeight || Height > HighestHeight)
            {
                return false;
            }

            Vector2 Flat = new Vector2(Position.X - PlayerPosition.X, Position.Z - PlayerPosition.Z);
            return Flat.Length() < TriggerDistance;
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateRotationY(Turn) * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// The walls around the box, two triangles each.
        /// </summary>
        public DungeonCollisionMesh CreateWalls()
        {
            List<Vector3> ListPosition = new List<Vector3>();
            List<int> ListIgnoreMask = new List<int>();
            List<int> ListFootSound = new List<int>();
            for (int W = 0; W < WallCount; ++W)
            {
                float Angle = MathHelper.TwoPi * W / WallCount;
                float NextAngle = MathHelper.TwoPi * (W + 1) / WallCount;
                Vector3 Side = new Vector3((float)Math.Sin(Angle) * BodyWidth, 0f, (float)Math.Cos(Angle) * BodyWidth);
                Vector3 NextSide = new Vector3((float)Math.Sin(NextAngle) * BodyWidth, 0f, (float)Math.Cos(NextAngle) * BodyWidth);
                Vector3 Height = new Vector3(0f, WallHeight, 0f);
                ListPosition.Add(Side - Height);
                ListPosition.Add(NextSide - Height);
                ListPosition.Add(NextSide + Height);
                ListPosition.Add(Side - Height);
                ListPosition.Add(NextSide + Height);
                ListPosition.Add(Side + Height);
                for (int T = 0; T < 2; ++T)
                {
                    ListIgnoreMask.Add(0);
                    ListFootSound.Add(NoFootSound);
                }
            }

            return new DungeonCollisionMesh(ListPosition, ListIgnoreMask, ListFootSound);
        }
    }
}
