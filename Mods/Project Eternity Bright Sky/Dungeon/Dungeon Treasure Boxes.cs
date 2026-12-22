using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The treasure boxes of a floor (CDungeonMap's boxes, at most 24): put down by buildEventData, plus the mimics' disguises.
    /// </summary>
    public class DungeonTreasureBoxes
    {
        public const int MaximumBoxCount = 24;

        /// <summary>
        /// buildEventData puts down 3 boxes plus 1 to 4. From the third on, a box is large 12 times in 100 (a roll of 88 or more).
        /// </summary>
        private const int BaseBoxCount = 3;
        private const int ExtraBoxCount = 4;
        private const int SmallBoxesBeforeLarge = 2;
        private const int LargeBoxRoll = 88;
        private const int TrapCount = 6;

        /// <summary>
        /// DrawCandidate gives up after 65535 refused draws; buildEventData's own loop has no end, here it stops after as many points.
        /// </summary>
        private const int MaximumDrawCount = 0xFFFF;

        /// <summary>
        /// PresetSmallItemNo_Get: a weapon the party holds once is refused 10 less often, twice or more 20 less.
        /// </summary>
        private const int HeldOnceRefusalCut = 10;
        private const int HeldTwiceRefusalCut = 20;

        /// <summary>
        /// The models every map pack holds for its boxes (ibox_0 and ibox_t for a large box, iboxs_0 and iboxs_t for a small one). The lid
        /// sits on the body, 8 up and 5 back on a large box, 3 up and 3 back on a small one, and turns about X by the lid's angle.
        /// </summary>
        private const string LargeBodyModelName = "ibox_0.mds";
        private const string LargeLidModelName = "ibox_t.mds";
        private const string SmallBodyModelName = "iboxs_0.mds";
        private const string SmallLidModelName = "iboxs_t.mds";

        /// <summary>
        /// Every box, small or large, blocks with the large box's collision mesh, never turned (movechara and setCollisionData). The pack's
        /// iboxs_a is loaded by the game but never used.
        /// </summary>
        private const string CollisionMeshName = "ibox_a.mds";

        /// <summary>
        /// DrawItemBox draws the boxes within 160 times the map's draw distance scale (4) of Toan.
        /// </summary>
        private const float DrawDistance = 640f;

        private static readonly Vector3 LargeLidOffset;
        private static readonly Vector3 SmallLidOffset;

        public readonly List<DungeonTreasureBox> ListBox;

        private PlacedPartModel LargeBodyModel;
        private PlacedPartModel LargeLidModel;
        private PlacedPartModel SmallBodyModel;
        private PlacedPartModel SmallLidModel;
        private DungeonCollision FloorCollision;
        private string CollisionMeshPath;

        static DungeonTreasureBoxes()
        {
            LargeLidOffset = new Vector3(0f, 8f, -5f);
            SmallLidOffset = new Vector3(0f, 3f, -3f);
        }

        public DungeonTreasureBoxes()
        {
            ListBox = new List<DungeonTreasureBox>();
        }

        /// <summary>
        /// The box models and collision mesh of the floor's map pack. Returns the names of those that were not exported.
        /// </summary>
        public List<string> Load(DungeonFloor Floor, GraphicsDevice g, ContentManager Content, string PackPath)
        {
            List<string> ListMissingModelName = new List<string>();
            FloorCollision = Floor.Collision;
            CollisionMeshPath = BrightSkyContent.GetCollisionMeshPath(PackPath, CollisionMeshName);
            if (!File.Exists(CollisionMeshPath))
            {
                ListMissingModelName.Add(CollisionMeshPath);
                CollisionMeshPath = null;
            }

            LargeBodyModel = LoadModel(Floor, g, Content, PackPath, LargeBodyModelName);
            LargeLidModel = LoadModel(Floor, g, Content, PackPath, LargeLidModelName);
            SmallBodyModel = LoadModel(Floor, g, Content, PackPath, SmallBodyModelName);
            SmallLidModel = LoadModel(Floor, g, Content, PackPath, SmallLidModelName);

            if (LargeBodyModel == null || LargeLidModel == null || SmallBodyModel == null || SmallLidModel == null)
            {
                ListMissingModelName.Add(PackPath + " treasure box models");
            }

            return ListMissingModelName;
        }

        private static PlacedPartModel LoadModel(DungeonFloor Floor, GraphicsDevice g, ContentManager Content, string PackPath, string ModelName)
        {
            Animated3DModel BoxModel = Floor.GetPackedModel(g, Content, PackPath, ModelName);
            if (BoxModel == null)
            {
                return null;
            }

            return new PlacedPartModel(BoxModel, Matrix.Identity, Vector3.Zero);
        }

        /// <summary>
        /// DrawItemBox: each box in use near Toan, its lid turned by its angle, under the floor's lights. Nothing is drawn without the four models.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            Vector3 PlayerPosition)
        {
            if (LargeBodyModel == null || LargeLidModel == null || SmallBodyModel == null || SmallLidModel == null)
            {
                return;
            }

            foreach (DungeonTreasureBox ActiveBox in ListBox)
            {
                if (!ActiveBox.IsUsed || Vector3.Distance(ActiveBox.Position, PlayerPosition) > DrawDistance)
                {
                    continue;
                }

                PlacedPartModel BodyModel = SmallBodyModel;
                PlacedPartModel LidModel = SmallLidModel;
                Vector3 LidOffset = SmallLidOffset;
                if (ActiveBox.Kind == DungeonTreasureBox.BoxKinds.Large)
                {
                    BodyModel = LargeBodyModel;
                    LidModel = LargeLidModel;
                    LidOffset = LargeLidOffset;
                }

                BodyModel.World = Matrix.CreateTranslation(ActiveBox.Position);
                LidModel.World = Matrix.CreateRotationX(MathHelper.ToRadians(ActiveBox.LidAngle)) * Matrix.CreateTranslation(ActiveBox.Position + LidOffset);
                BodyModel.SetLighting(Lighting, Lighting.Ambient);
                LidModel.SetLighting(Lighting, Lighting.Ambient);
                BodyModel.Draw(g, gameTime, ModelEffect, View, Projection);
                LidModel.Draw(g, gameTime, ModelEffect, View, Projection);
            }
        }

        public void Clear()
        {
            ListBox.Clear();
            FloorCollision = null;
        }

        /// <summary>
        /// buildEventData for a front floor: 4 to 7 boxes at random points of the box areas, 20 or more apart. The first two are small and
        /// hold the dungeon's first small box items (the Map and the Magical Crystal), the others draw from the floor's list. A back floor's
        /// (place_atla 0) all draw from the back floor's list. A large box draws a
        /// weapon and a trap from 0 to 5; a box whose list has nothing of its kind is not put down. DicWeaponCountByPath counts the
        /// weapons the party holds. The boxes already there (the room gate's key, which the floor's build puts first) stay, uncounted, and
        /// the new ones keep 20 from them too.
        /// </summary>
        public void Place(DungeonFloor Floor, DungeonDefinition Dungeon, int FloorNumber, Random PlacementRandom, Dictionary<string, int> DicWeaponCountByPath)
        {
            if (Floor.ListPutRect.Count == 0)
            {
                return;
            }

            DungeonBoxItemSet FloorItemSet = Dungeon.GetBoxItemSet(FloorNumber);
            int FirstSmallItemCount = Dungeon.ListFirstSmallBoxItem.Count;
            if (Floor.IsBackFloor)
            {
                FloorItemSet = Dungeon.GetBackFloorBoxItemSet(FloorNumber);
                FirstSmallItemCount = 0;
            }

            int TargetCount = BaseBoxCount + (int)(ExtraBoxCount * PlacementRandom.NextDouble()) + 1;
            int PlacedCount = 0;

            for (int D = 0; D < MaximumDrawCount && PlacedCount < TargetCount && ListBox.Count < MaximumBoxCount; ++D)
            {
                Vector3 BoxPosition = Floor.GetPutPosition(PlacementRandom);
                if (DungeonFloor.IsNearBox(GetBoxPositions(), BoxPosition))
                {
                    continue;
                }

                if (100.0 * PlacementRandom.NextDouble() >= LargeBoxRoll && PlacedCount >= SmallBoxesBeforeLarge)
                {
                    DungeonBoxItem Weapon = DrawItem(FloorItemSet, true, PlacementRandom, DicWeaponCountByPath);
                    if (Weapon != null)
                    {
                        int TrapNumber = (int)(TrapCount * PlacementRandom.NextDouble());
                        AddBox(new DungeonTreasureBox(BoxPosition, DungeonTreasureBox.BoxKinds.Large, Weapon, TrapNumber, null));
                        ++PlacedCount;
                    }
                }
                else
                {
                    DungeonBoxItem SmallItem = DrawItem(FloorItemSet, false, PlacementRandom, DicWeaponCountByPath);
                    if (PlacedCount < FirstSmallItemCount)
                    {
                        SmallItem = Dungeon.ListFirstSmallBoxItem[PlacedCount];
                    }

                    if (SmallItem != null)
                    {
                        AddBox(new DungeonTreasureBox(BoxPosition, DungeonTreasureBox.BoxKinds.Small, SmallItem, DungeonTreasureBox.NoTrap, null));
                        ++PlacedCount;
                    }
                }
            }
        }

        /// <summary>
        /// SetMimicEvent: a mimic waits disguised as a box of its size where it was put down, in a free box slot. False when every slot is taken.
        /// </summary>
        public bool AddMimic(DungeonMonster Mimic, DungeonTreasureBox.BoxKinds Kind)
        {
            if (ListBox.Count >= MaximumBoxCount)
            {
                return false;
            }

            AddBox(new DungeonTreasureBox(Mimic.Position, Kind, null, DungeonTreasureBox.NoTrap, Mimic));
            return true;
        }

        /// <summary>
        /// SetTreasureBox for the event script (_SET_IBOX): a small box with the item at the place, in a free box slot. False when every slot
        /// is taken.
        /// </summary>
        public bool AddScriptBox(Vector3 Position, DungeonBoxItem Item)
        {
            if (ListBox.Count >= MaximumBoxCount)
            {
                return false;
            }

            AddBox(new DungeonTreasureBox(Position, DungeonTreasureBox.BoxKinds.Small, Item, DungeonTreasureBox.NoTrap, null));
            return true;
        }

        /// <summary>
        /// RsetMimicEvent, as the tram changes floors: the mimics' disguises go with their monsters.
        /// </summary>
        public void RemoveMimicBoxes()
        {
            for (int B = ListBox.Count - 1; B >= 0; --B)
            {
                if (ListBox[B].Mimic != null)
                {
                    RemoveBox(ListBox[B]);
                    ListBox.RemoveAt(B);
                }
            }
        }

        /// <summary>
        /// A box stops being used when its mimic shows itself: it is no longer drawn, opened or in the way.
        /// </summary>
        public void RemoveBox(DungeonTreasureBox RemovedBox)
        {
            RemovedBox.IsUsed = false;
            RemovedBox.HasEvent = false;
            if (FloorCollision != null)
            {
                FloorCollision.RemoveTriangles(RemovedBox.ListCollisionTriangle);
            }

            RemovedBox.ListCollisionTriangle.Clear();
        }

        private void AddBox(DungeonTreasureBox NewBox)
        {
            ListBox.Add(NewBox);
            if (FloorCollision != null && CollisionMeshPath != null)
            {
                NewBox.ListCollisionTriangle.AddRange(FloorCollision.AddRemovableMesh(CollisionMeshPath, Matrix.CreateTranslation(NewBox.Position)));
            }
        }

        /// <summary>
        /// GetActiveIvent for the boxes: the first box still to open whose event point is within 8 of Toan, in three dimensions and whatever way
        /// he faces. Null when there is none.
        /// </summary>
        public DungeonTreasureBox GetActiveBox(Vector3 PlayerPosition)
        {
            foreach (DungeonTreasureBox ActiveBox in ListBox)
            {
                if (ActiveBox.IsUsed && ActiveBox.HasEvent && Vector3.Distance(ActiveBox.EventPosition, PlayerPosition) <= DungeonTreasureBox.EventRadius)
                {
                    return ActiveBox;
                }
            }

            return null;
        }

        public List<Vector3> GetBoxPositions()
        {
            List<Vector3> ListBoxPosition = new List<Vector3>();
            foreach (DungeonTreasureBox ActiveBox in ListBox)
            {
                if (ActiveBox.IsUsed)
                {
                    ListBoxPosition.Add(ActiveBox.Position);
                }
            }

            return ListBoxPosition;
        }

        /// <summary>
        /// PresetSmallItemNo_Get then DrawCandidate: the list's weapons for a large box, its items and attachments for a small one. Each draw
        /// takes a random entry (the game's rounding up sends a whole last share to the first entry) and keeps it unless a roll from 0 to 99
        /// is at most its refusal chance. Null when the list has nothing of the kind or every draw was refused.
        /// </summary>
        private static DungeonBoxItem DrawItem(DungeonBoxItemSet FloorItemSet, bool IsLargeBox, Random DrawRandom, Dictionary<string, int> DicWeaponCountByPath)
        {
            if (FloorItemSet == null)
            {
                return null;
            }

            List<DungeonBoxItem> ListDrawnItem = new List<DungeonBoxItem>();
            foreach (DungeonBoxItem ListedItem in FloorItemSet.ListItem)
            {
                if ((ListedItem.Kind == DungeonBoxItem.BoxItemKinds.Weapon) == IsLargeBox)
                {
                    ListDrawnItem.Add(ListedItem);
                }
            }

            if (ListDrawnItem.Count == 0)
            {
                return null;
            }

            for (int D = 0; D < MaximumDrawCount; ++D)
            {
                double Roll = ListDrawnItem.Count * DrawRandom.NextDouble();
                int Pick = (int)Roll;
                if (Roll - Pick > 0.0)
                {
                    ++Pick;
                }

                if (Pick >= ListDrawnItem.Count)
                {
                    Pick = 0;
                }

                int Chance = (int)(100.0 * DrawRandom.NextDouble());
                DungeonBoxItem DrawnItem = ListDrawnItem[Pick];
                if (GetRefusalRate(DrawnItem, DicWeaponCountByPath) < Chance)
                {
                    return DrawnItem;
                }
            }

            return null;
        }

        private static int GetRefusalRate(DungeonBoxItem DrawnItem, Dictionary<string, int> DicWeaponCountByPath)
        {
            int HeldCount = 0;
            if (DrawnItem.Kind != DungeonBoxItem.BoxItemKinds.Weapon || !DicWeaponCountByPath.TryGetValue(DrawnItem.Path, out HeldCount))
            {
                return DrawnItem.RefusalRate;
            }

            if (HeldCount >= 2)
            {
                return Math.Max(0, DrawnItem.RefusalRate - HeldTwiceRefusalCut);
            }

            if (HeldCount == 1)
            {
                return Math.Max(0, DrawnItem.RefusalRate - HeldOnceRefusalCut);
            }

            return DrawnItem.RefusalRate;
        }
    }
}
