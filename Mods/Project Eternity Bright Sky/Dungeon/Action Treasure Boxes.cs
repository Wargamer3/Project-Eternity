using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CTreasureBoxManager and AutoSetTreasureBox: the floor's treasure boxes (at most 24): eight with items, one for each mimic of the floor's
    /// monster table and the one with the door key. A box blocks the way (tbox_a.mds) until it is gone, opened or not.
    /// </summary>
    public class ActionTreasureBoxes
    {
        public const int BoxCount = 24;
        public const float DrawDistance = 1000f;

        /// <summary>
        /// MONSTER_ID_MIMIC_FIRST and MONSTER_ID_MIMIC_LAST: the monsters of the table that wait in a box.
        /// </summary>
        public const int FirstMimic = 245;
        public const int LastMimic = 268;

        private const int ItemBoxCount = 8;
        private const float WayInDistance = 320f;
        private const float BoxPutDistance = 60f;
        private const float ObjectPutDistance = 40f;

        /// <summary>
        /// The game searches until it finds a place; here a box is left out after this many.
        /// </summary>
        private const int PlaceTries = 2000;

        /// <summary>
        /// The rolls of 100 past which a box is locked, trapped, empty or the clown's, and the ranks asked of each kind's items.
        /// </summary>
        private const int LockedRoll = 92;
        private const int TrappedRoll = 96;
        private const int EmptyRoll = 94;
        private const int TwoItemsRoll = 96;
        private const int ClownFirstRank = 60;
        private const int ClownSecondRank = -50;
        private const int LockedRank = -30;

        /// <summary>
        /// ScanEyePoint: the clown's box turns by an eighth of a half turn until nothing stands between it and the place 80 before it.
        /// </summary>
        private const int EyeTries = 16;
        private const float EyeHeight = 20f;
        private const float EyeDistance = 80f;
        private const float EyeTurn = MathHelper.Pi / 8f;

        /// <summary>
        /// The lid's frame (tbox1): 45 degrees a unit of its opening round its hinge at the back of the box.
        /// </summary>
        private const string LidFrame = "tbox1";
        private const float LidTurn = -MathHelper.PiOver4;
        private static readonly Vector3 LidHinge = new Vector3(0f, 9f, -7.4f);

        public readonly ActionTreasureBox[] ArrayBox;
        public CharacterModel Model;
        private DungeonCollision Collision;
        private DungeonCollisionMesh CollisionMesh;

        public ActionTreasureBoxes()
        {
            ArrayBox = new ActionTreasureBox[BoxCount];
            for (int B = 0; B < BoxCount; ++B)
            {
                ArrayBox[B] = new ActionTreasureBox();
            }
        }

        /// <summary>
        /// A new floor without a box: the model of its boxes and the collision they are added to.
        /// </summary>
        public void SetFloor(CharacterModel Model, string CollisionPath, DungeonCollision Collision, List<string> ListLoadError)
        {
            this.Model = Model;
            this.Collision = Collision;
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                ActiveBox.State = ActionTreasureBox.States.None;
                ActiveBox.ListCollisionTriangle.Clear();
            }

            CollisionMesh = null;
            if (File.Exists(CollisionPath))
            {
                CollisionMesh = GridCollisionMesh.Read(CollisionPath);
            }
            else if (!ListLoadError.Contains("Missing " + CollisionPath))
            {
                ListLoadError.Add("Missing " + CollisionPath);
            }
        }

        /// <summary>
        /// MimicCount: the mimics still waiting in their boxes.
        /// </summary>
        public int GetMimicCount()
        {
            int Count = 0;
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                if (ActiveBox.State == ActionTreasureBox.States.Unopened && (ActiveBox.Flags & ActionTreasureBox.FlagMimic) != 0)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// PutTreasureBox: the first free box at Position, or null when all are on the floor.
        /// </summary>
        public ActionTreasureBox Put(Vector3 Position, float Facing, int Flags, int FirstItem, int FirstCount, int SecondItem, int SecondCount)
        {
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                if (ActiveBox.State == ActionTreasureBox.States.None)
                {
                    ActiveBox.State = ActionTreasureBox.States.Unopened;
                    ActiveBox.Position = Position;
                    ActiveBox.Facing = Facing;
                    ActiveBox.Flags = Flags;
                    ActiveBox.FirstItem = FirstItem;
                    ActiveBox.FirstCount = FirstCount;
                    ActiveBox.SecondItem = SecondItem;
                    ActiveBox.SecondCount = SecondCount;
                    ActiveBox.LidOpen = 0f;
                    if (CollisionMesh != null)
                    {
                        ActiveBox.ListCollisionTriangle.AddRange(Collision.AddRemovableMesh(CollisionMesh, ActiveBox.World));
                    }

                    return ActiveBox;
                }
            }

            return null;
        }

        /// <summary>
        /// _SET_TB_STATUS(0): the box leaves the floor (it exploded, or was a mimic).
        /// </summary>
        public void Remove(ActionTreasureBox Box)
        {
            Box.State = ActionTreasureBox.States.None;
            Collision.RemoveTriangles(Box.ListCollisionTriangle);
            Box.ListCollisionTriangle.Clear();
        }

        /// <summary>
        /// CheckArea: false when a box is closer than Radius.
        /// </summary>
        public bool CheckArea(Vector3 Position, float Radius)
        {
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                if (ActiveBox.State != ActionTreasureBox.States.None && Vector3.Distance(ActiveBox.Position, Position) < Radius)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// _GET_NEAR_TBOX_POS: the nearest box on the floor, opened or not, closer than Distance, or null.
        /// </summary>
        public ActionTreasureBox GetPlacedBox(Vector3 Position, float Distance)
        {
            ActionTreasureBox NearBox = null;
            float Nearest = Distance;
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                float BoxDistance = Vector3.Distance(ActiveBox.Position, Position);
                if (ActiveBox.State != ActionTreasureBox.States.None && BoxDistance < Nearest)
                {
                    Nearest = BoxDistance;
                    NearBox = ActiveBox;
                }
            }

            return NearBox;
        }

        /// <summary>
        /// CheckEvent: the nearest unopened box closer than Distance, or null.
        /// </summary>
        public ActionTreasureBox GetNearBox(Vector3 Position, float Distance)
        {
            ActionTreasureBox NearBox = null;
            float Nearest = Distance;
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                float BoxDistance = Vector3.Distance(ActiveBox.Position, Position);
                if (ActiveBox.State == ActionTreasureBox.States.Unopened && BoxDistance < Nearest)
                {
                    Nearest = BoxDistance;
                    NearBox = ActiveBox;
                }
            }

            return NearBox;
        }

        /// <summary>
        /// The unopened boxes, for the mini map's symbols.
        /// </summary>
        public void GetUnopenedPositions(List<Vector3> ListPosition)
        {
            ListPosition.Clear();
            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                if (ActiveBox.State == ActionTreasureBox.States.Unopened)
                {
                    ListPosition.Add(ActiveBox.Position);
                }
            }
        }

        /// <summary>
        /// The eight boxes with items: the Magic Crystal, the Map, then six by chance: locked, trapped or neither, with one item, two (the clown)
        /// or none. A floor the table does not list keeps only the first two.
        /// </summary>
        public void PlaceItemBoxes(ActionMonsters Monsters, GridFloor Floor, int FloorNumber, DarkCloud2TreasureTable Table, Random TreasureRandom)
        {
            for (int B = 0; B < ItemBoxCount; ++B)
            {
                Vector3 PlacePosition;
                if (!SearchBoxPlace(Monsters, Floor, out PlacePosition))
                {
                    return;
                }

                float Facing = GetRandomFacing(TreasureRandom);
                if (B == 0)
                {
                    Put(PlacePosition, Facing, ActionTreasureBox.FlagPlain | ActionTreasureBox.FlagOneItem, DarkCloud2ItemTable.ItemMagicCrystal, 1, -1, 1);
                }
                else if (B == 1)
                {
                    Put(PlacePosition, Facing, ActionTreasureBox.FlagPlain | ActionTreasureBox.FlagOneItem, DarkCloud2ItemTable.ItemMap, 1, -1, 1);
                }
                else
                {
                    PlaceRandomBox(PlacePosition, Facing, FloorNumber, Table, TreasureRandom);
                }
            }
        }

        private void PlaceRandomBox(Vector3 PlacePosition, float Facing, int FloorNumber, DarkCloud2TreasureTable Table, Random TreasureRandom)
        {
            int Roll = TreasureRandom.Next(100);
            int Flags = ActionTreasureBox.FlagPlain;
            if (Roll > TrappedRoll)
            {
                Flags = ActionTreasureBox.FlagTrapped;
            }
            else if (Roll > LockedRoll)
            {
                Flags = ActionTreasureBox.FlagLocked;
            }

            Flags |= ActionTreasureBox.FlagPoison << TreasureRandom.Next(3);

            Roll = TreasureRandom.Next(100);
            if (Roll > TwoItemsRoll)
            {
                Flags |= ActionTreasureBox.FlagTwoItems;
            }
            else if (Roll > EmptyRoll)
            {
                Flags |= ActionTreasureBox.FlagEmpty;
            }
            else
            {
                Flags |= ActionTreasureBox.FlagOneItem;
            }

            if ((Flags & ActionTreasureBox.FlagTwoItems) != 0)
            {
                DarkCloud2TreasureItem First = Table.GetRandomItem(FloorNumber, ClownFirstRank, TreasureRandom);
                DarkCloud2TreasureItem Second = Table.GetRandomItem(FloorNumber, ClownSecondRank, TreasureRandom);
                if (First != null && Second != null)
                {
                    Put(PlacePosition, GetOpenFacing(PlacePosition), Flags, First.ItemNumber, GetRandomCount(First.Count, TreasureRandom), Second.ItemNumber,
                        GetRandomCount(Second.Count, TreasureRandom));
                }

                return;
            }

            int Rank = LockedRank;
            if ((Flags & ActionTreasureBox.FlagLocked) == 0)
            {
                Rank = (TreasureRandom.Next(100) + TreasureRandom.Next(100)) / 2;
            }

            DarkCloud2TreasureItem Picked = Table.GetRandomItem(FloorNumber, Rank, TreasureRandom);
            if (Picked != null)
            {
                Put(PlacePosition, Facing, Flags, Picked.ItemNumber, GetRandomCount(Picked.Count, TreasureRandom), -1, 1);
            }
        }

        /// <summary>
        /// The count of an item: one more or less from 3, within a fifth of it from 10.
        /// </summary>
        private static int GetRandomCount(int Count, Random TreasureRandom)
        {
            if (Count >= 3 && Count < 10)
            {
                Count += TreasureRandom.Next(3) - 1;
            }

            if (Count >= 10)
            {
                Count = (int)(0.8f * Count + (float)TreasureRandom.NextDouble() * 0.4f * Count + 0.5f);
            }

            return Count;
        }

        private static float GetRandomFacing(Random TreasureRandom)
        {
            return (float)TreasureRandom.NextDouble() * MathHelper.TwoPi - MathHelper.Pi;
        }

        /// <summary>
        /// ScanEyePoint: the turn from 0 that leaves the clown's camera free, or the last one tried.
        /// </summary>
        private float GetOpenFacing(Vector3 PlacePosition)
        {
            Vector3 Eye = PlacePosition + new Vector3(0f, EyeHeight, 0f);
            float Facing = 0f;
            for (int T = 0; T < EyeTries; ++T)
            {
                Vector3 Before = Eye + new Vector3((float)Math.Sin(Facing) * EyeDistance, 0f, (float)Math.Cos(Facing) * EyeDistance);
                Vector3 HitPoint;
                CollisionTriangle HitTriangle;
                if (!Collision.GetSegmentHit(Eye, Before, 0, out HitPoint, out HitTriangle))
                {
                    return Facing;
                }

                Facing = MathHelper.WrapAngle(Facing + EyeTurn);
            }

            return Facing;
        }

        /// <summary>
        /// A mimic's box for each mimic of the floor's monster table.
        /// </summary>
        public void PlaceMimics(ActionMonsters Monsters, GridFloor Floor, List<int> ListFloorMonster, List<int> ListFloorMonsterParam, Random TreasureRandom)
        {
            for (int M = 0; M < ListFloorMonster.Count; ++M)
            {
                if (!IsMimic(ListFloorMonster[M]))
                {
                    continue;
                }

                Vector3 PlacePosition;
                if (SearchObjectPlace(Monsters, Floor, null, false, out PlacePosition))
                {
                    Put(PlacePosition, GetRandomFacing(TreasureRandom), ActionTreasureBox.FlagMimic | ActionTreasureBox.FlagPlain, ListFloorMonster[M],
                        ListFloorMonsterParam[M], -1, 0);
                }
            }
        }

        public static bool IsMimic(int MonsterNumber)
        {
            return MonsterNumber >= FirstMimic && MonsterNumber <= LastMimic;
        }

        /// <summary>
        /// The box with the door key of a floor with a locked room, outside that room.
        /// </summary>
        public void PlaceKeyBox(ActionMonsters Monsters, GridFloor Floor, ActionRandomCircles RandomCircles, ActionGeoStone GeoStone, int KeyItem)
        {
            Vector3 PlacePosition;
            if (Floor.Generator.LockedRoom < 0)
            {
                return;
            }

            bool IsPlaceFound = SearchObjectPlace(Monsters, Floor, RandomCircles, true, out PlacePosition);
            for (int T = 0; T < PlaceTries && IsPlaceFound && !GeoStone.CheckArea(PlacePosition, ObjectPutDistance); ++T)
            {
                IsPlaceFound = SearchObjectPlace(Monsters, Floor, RandomCircles, true, out PlacePosition);
            }

            if (IsPlaceFound)
            {
                Put(PlacePosition, 0f, ActionTreasureBox.FlagPlain, KeyItem, 1, -1, 0);
            }
        }

        private bool SearchBoxPlace(ActionMonsters Monsters, GridFloor Floor, out Vector3 PlacePosition)
        {
            for (int T = 0; T < PlaceTries; ++T)
            {
                if (Monsters.SearchFlatPosition(Floor, out PlacePosition) && Vector3.Distance(Floor.StartPosition, PlacePosition) > WayInDistance
                    && CheckArea(PlacePosition, BoxPutDistance))
                {
                    return true;
                }
            }

            PlacePosition = Vector3.Zero;
            return false;
        }

        /// <summary>
        /// A flat place away from the way in, the boxes, the circles and the stones (CheckObjectPutArea). The mimics' boxes come before the circles
        /// and the stones of the floor: RandomCircles is null for them.
        /// </summary>
        private bool SearchObjectPlace(ActionMonsters Monsters, GridFloor Floor, ActionRandomCircles RandomCircles, bool IsOutsideLockedRoom, out Vector3 PlacePosition)
        {
            for (int T = 0; T < PlaceTries; ++T)
            {
                if (!Monsters.SearchFlatPosition(Floor, out PlacePosition) || Vector3.Distance(Floor.StartPosition, PlacePosition) <= WayInDistance
                    || !CheckArea(PlacePosition, ObjectPutDistance))
                {
                    continue;
                }

                if (RandomCircles != null
                    && (!RandomCircles.CheckArea(PlacePosition, ObjectPutDistance) || Monsters.RandomStones.Search(PlacePosition, ObjectPutDistance) != null))
                {
                    continue;
                }

                if (!IsOutsideLockedRoom || !Floor.IsInLockedRoom(PlacePosition))
                {
                    return true;
                }
            }

            PlacePosition = Vector3.Zero;
            return false;
        }

        /// <summary>
        /// The boxes within 1000 of the view, lit as the characters, each with its lid as far open as it is.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 ViewCenter, DungeonLighting Lighting)
        {
            if (Model == null)
            {
                return;
            }

            foreach (ActionTreasureBox ActiveBox in ArrayBox)
            {
                if (ActiveBox.State == ActionTreasureBox.States.None || Vector3.Distance(ActiveBox.Position, ViewCenter) >= DrawDistance)
                {
                    continue;
                }

                Matrix BoxWorld = ActiveBox.World;
                Model.SetNodeTransform(LidFrame, Matrix.CreateRotationX(LidTurn * ActiveBox.LidOpen) * Matrix.CreateTranslation(LidHinge));
                Model.ApplyNodeTransforms();
                Model.SetLighting(Lighting, Lighting.Ambient, BoxWorld);
                Model.SetColor(new Vector3(CharacterModel.FullIntensity));
                Model.Draw(g, gameTime, ModelEffect, View, Projection, BoxWorld, 1f);
            }
        }
    }
}
