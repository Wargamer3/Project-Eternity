using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A village the party builds (CEditMap and what CEditData keeps of it): the parts that can be made for it, the ones placed, its river. It outlives the
    /// map's floor, which shows it again each time the party comes back.
    /// </summary>
    public class VillageMap
    {
        /// <summary>
        /// EditMapJump's river_poly_margin for Sindain.
        /// </summary>
        private const float RiverWallMargin = 15f;
        private const string PlacedNameStart = "edit";

        /// <summary>
        /// The two trees the Firbits have in the village once they ask for the party's help (EditDataLoad), and the flag that they were placed.
        /// </summary>
        public const int TreeStoryFlag = 250;
        public const int TreePlacedFlag = 61;
        private const int StoryTree = 19;
        private static readonly Vector3[] ArrayStoryTreePosition = { new Vector3(54f, 0f, 454f), new Vector3(-103f, 0f, 397f) };
        private const string RiverNameStart = "river";

        public readonly List<VillagePart> ListPart;
        public readonly VillageLayout Layout;
        public readonly List<VillagePlacedPart> ListPlacedPart;
        public readonly VillagePlaceRules Rules;

        /// <summary>
        /// How the grounds of the village hold each other up, null where the ground does not move.
        /// </summary>
        public readonly VillageBalance Balance;

        /// <summary>
        /// The bed of each of the river's pieces, by the pieces' numbers. A village without EDIT_RIVER keeps an empty river.
        /// </summary>
        public readonly Dictionary<int, VillageArea> DicRiverBed;
        public VillageRiver River;

        /// <summary>
        /// The hole the pond makes in the ground, null in a village whose layout has none.
        /// </summary>
        private VillageArea PondMask;

        /// <summary>
        /// The map's floor while the party is in the village, and what draws the river, null where there is none.
        /// </summary>
        private GridFloor Floor;
        private VillageRiverView RiverView;
        private int PlacedCount;

        /// <summary>
        /// The river of a loaded game until the map's floor, which gives its cells, is built; null for a village that starts anew.
        /// </summary>
        private List<Point> ListLoadedRiverCell;

        public VillageMap(string PartText, string LayoutText, VillageBalance Balance)
        {
            this.Balance = Balance;
            ListPart = ReadParts(PartText);
            Layout = new VillageLayout(LayoutText);
            ListPlacedPart = new List<VillagePlacedPart>();
            DicRiverBed = new Dictionary<int, VillageArea>();
            River = null;
            PondMask = null;
            Floor = null;
            RiverView = null;
            PlacedCount = 0;
            ListLoadedRiverCell = null;
            Rules = new VillagePlaceRules(this);
        }

        private static List<VillagePart> ReadParts(string PartText)
        {
            List<VillagePart> ListReadPart = new List<VillagePart>();
            List<GridMapStatement> ListPartStatement = new List<GridMapStatement>();
            string PartName = string.Empty;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(PartText))
            {
                if (ActiveStatement.Tag == "EDIT_PARTS")
                {
                    PartName = ActiveStatement.GetText(0);
                    ListPartStatement.Clear();
                }
                else if (ActiveStatement.Tag == "EDIT_PARTS_END")
                {
                    ListReadPart.Add(new VillagePart(PartName, ListPartStatement));
                }
                else
                {
                    ListPartStatement.Add(ActiveStatement);
                }
            }

            return ListReadPart;
        }

        /// <summary>
        /// What the village's river is made of: the garden of the palace has a stream of its own.
        /// </summary>
        public VillagePart GetRiverPart()
        {
            foreach (VillagePart ActivePart in ListPart)
            {
                if (ActivePart.IsRiver)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        public void PlaceStoryTrees()
        {
            VillagePlaceCheck Check = new VillagePlaceCheck();
            foreach (Vector3 ActivePosition in ArrayStoryTreePosition)
            {
                Rules.CheckPart(GetPart(StoryTree), ActivePosition, 0, Check);
                if (Check.IsAllowed)
                {
                    PlacePart(GetPart(StoryTree), ActivePosition, 0, Check.ListBase);
                }
            }
        }

        public VillagePart GetPart(int PartNumber)
        {
            foreach (VillagePart ActivePart in ListPart)
            {
                if (ActivePart.Number == PartNumber)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// The map's floor is built: the first time the parts take their areas from its models and the village its first parts, then everything placed
        /// shows.
        /// </summary>
        public void SetFloor(GridFloor NewFloor, VillageRiverView NewView)
        {
            Floor = NewFloor;
            RiverView = NewView;
            Floor.RiverView = NewView;
            if (River == null)
            {
                ReadAreas();
            }

            if (ListLoadedRiverCell != null)
            {
                foreach (Point ActiveCell in ListLoadedRiverCell)
                {
                    River.SetRiver(ActiveCell.X, ActiveCell.Y, true);
                }

                ListLoadedRiverCell = null;
            }

            if (ListPlacedPart.Count == 0)
            {
                foreach (VillageStartPart ActivePart in Layout.ListFixedPart)
                {
                    PlacePart(GetPart(ActivePart.PartNumber), ActivePart.Position, ActivePart.Turn, new List<VillagePlacedPart>());
                }

                VillagePlaceCheck Check = new VillagePlaceCheck();
                foreach (VillageStartPart ActivePart in Layout.ListStartPart)
                {
                    VillagePart StartPart = GetPart(ActivePart.PartNumber);
                    Rules.CheckPart(StartPart, ActivePart.Position, ActivePart.Turn, Check);
                    if (Check.IsAllowed)
                    {
                        PlacePart(StartPart, ActivePart.Position, ActivePart.Turn, Check.ListBase);
                    }
                }

                UpdateBalance(false);
                return;
            }

            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                ShowPart(ActivePart);
            }

            UpdateBalance(false);
            if (RiverView == null)
            {
                return;
            }

            for (int R = 0; R < River.RowCount; ++R)
            {
                for (int C = 0; C < River.ColumnCount; ++C)
                {
                    ShowRiver(C, R);
                }
            }

            UpdateRiverView();
        }

        private void UpdateRiverView()
        {
            List<Matrix> ListPondWorld = new List<Matrix>();
            if (PondMask != null)
            {
                foreach (VillagePlacedPart ActivePond in GetPlacedParts(Layout.PondPartNumber))
                {
                    ListPondWorld.Add(Matrix.CreateRotationY(VillagePlacedPart.GetAngle(ActivePond.Turn)) * Matrix.CreateTranslation(ActivePond.Position));
                }
            }

            RiverView.SetRiver(River, DicRiverBed, Floor.GetMapModel(Layout.WaterModelName), PondMask, ListPondWorld);
            Floor.SetRiverSounds(RiverView.ListWaterPosition);
        }

        /// <summary>
        /// What the party placed: the parts, what each stands on by its place among them, then the river.
        /// </summary>
        public void Save(BinaryWriter BW)
        {
            BW.Write(ListPlacedPart.Count);
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                BW.Write(ActivePart.Part.Number);
                BrightSky2SaveData.WritePosition(BW, ActivePart.Position);
                BW.Write(ActivePart.Turn);
                BW.Write(ActivePart.Resident);
                BW.Write(ActivePart.ArrayPaint.Length);
                foreach (int ActivePaint in ActivePart.ArrayPaint)
                {
                    BW.Write(ActivePaint);
                }

                BW.Write(ActivePart.ListBase.Count);
                foreach (VillagePlacedPart ActiveBase in ActivePart.ListBase)
                {
                    BW.Write(ListPlacedPart.IndexOf(ActiveBase));
                }
            }

            List<Point> ListRiverCell = GetRiverCells();
            BW.Write(ListRiverCell.Count);
            foreach (Point ActiveCell in ListRiverCell)
            {
                BW.Write(ActiveCell.X);
                BW.Write(ActiveCell.Y);
            }
        }

        private List<Point> GetRiverCells()
        {
            if (River == null)
            {
                return ListLoadedRiverCell;
            }

            List<Point> ListRiverCell = new List<Point>();
            for (int R = 0; R < River.RowCount; ++R)
            {
                for (int C = 0; C < River.ColumnCount; ++C)
                {
                    if (River.IsRiver(C, R))
                    {
                        ListRiverCell.Add(new Point(C, R));
                    }
                }
            }

            return ListRiverCell;
        }

        /// <summary>
        /// The village of a save, before its map's floor is built.
        /// </summary>
        public void Load(BinaryReader BR)
        {
            List<List<int>> ListBaseIndex = new List<List<int>>();
            int PartCount = BR.ReadInt32();
            for (int P = 0; P < PartCount; ++P)
            {
                VillagePart Part = GetPart(BR.ReadInt32());
                Vector3 Position = BrightSky2SaveData.ReadPosition(BR);
                VillagePlacedPart LoadedPart = new VillagePlacedPart(Part, PlacedNameStart + PlacedCount, Position, BR.ReadInt32());
                ++PlacedCount;
                LoadedPart.Resident = BR.ReadInt32();
                int PaintCount = BR.ReadInt32();
                for (int C = 0; C < PaintCount; ++C)
                {
                    LoadedPart.ArrayPaint[C] = BR.ReadInt32();
                }

                List<int> ListIndex = new List<int>();
                BrightSky2SaveData.ReadNumbers(BR, ListIndex);
                ListBaseIndex.Add(ListIndex);
                ListPlacedPart.Add(LoadedPart);
            }

            for (int P = 0; P < PartCount; ++P)
            {
                foreach (int BaseIndex in ListBaseIndex[P])
                {
                    ListPlacedPart[P].ListBase.Add(ListPlacedPart[BaseIndex]);
                }
            }

            ListLoadedRiverCell = new List<Point>();
            int CellCount = BR.ReadInt32();
            for (int C = 0; C < CellCount; ++C)
            {
                ListLoadedRiverCell.Add(new Point(BR.ReadInt32(), BR.ReadInt32()));
            }
        }

        /// <summary>
        /// CEditMap::LoadEditInfo.
        /// </summary>
        private void ReadAreas()
        {
            foreach (VillagePart ActivePart in ListPart)
            {
                Matrix MeshLocal;
                DungeonCollisionMesh PlacingMesh = Floor.GetPlacingMesh(ActivePart.TemplateName, out MeshLocal);
                BoundingBox DrawnBounds = Floor.GetDrawnBounds(ActivePart.TemplateName);
                ActivePart.SetAreas(PlacingMesh, MeshLocal, DrawnBounds);
                if (ActivePart.IsGround)
                {
                    River = new VillageRiver(DrawnBounds);
                }
            }

            foreach (KeyValuePair<int, string> ActiveTemplate in Layout.DicRiverTemplate)
            {
                Matrix BedLocal;
                DungeonCollisionMesh BedMesh = Floor.GetPlacingMesh(ActiveTemplate.Value, out BedLocal);
                DicRiverBed.Add(ActiveTemplate.Key, new VillageArea(BedMesh, BedLocal));
            }

            if (Layout.PondMaskName != string.Empty)
            {
                PondMask = new VillageArea(Floor.GetMapMesh(Layout.PondMaskName), Matrix.Identity);
            }
        }

        private void ShowPart(VillagePlacedPart PlacedPart)
        {
            Floor.AddEditPart(PlacedPart.Name, PlacedPart.Part.TemplateName, PlacedPart.Position, VillagePlacedPart.GetAngle(PlacedPart.Turn));
            Floor.ShowVacancy(PlacedPart.Name, PlacedPart.Resident == VillagePlacedPart.NoResident);
            if (PlacedPart.IsPainted)
            {
                Floor.PaintEditPart(PlacedPart.Name, PlacedPart.ArrayPaint, Vector3.One);
            }

            if (PlacedPart.Part.IsGround && RiverView != null)
            {
                Floor.SetGroundTemplate(PlacedPart.Part.TemplateName);
            }
        }

        /// <summary>
        /// PlaceEditParts: the part stands there from now on.
        /// </summary>
        public VillagePlacedPart PlacePart(VillagePart Part, Vector3 Position, int Turn, List<VillagePlacedPart> ListBase)
        {
            VillagePlacedPart NewPart = new VillagePlacedPart(Part, PlacedNameStart + PlacedCount, Position, VillagePlacedPart.LimitTurn(Turn));
            ++PlacedCount;
            NewPart.ListBase.AddRange(ListBase);
            ListPlacedPart.Add(NewPart);
            ShowPart(NewPart);
            if (PondMask != null && Part.Number == Layout.PondPartNumber)
            {
                UpdateRiverView();
            }

            return NewPart;
        }

        /// <summary>
        /// CEditMap::RemoveEditParts: the part and all that stands on it, which come back in ListRemoved.
        /// </summary>
        public void RemovePart(VillagePlacedPart RemovedPart, List<VillagePlacedPart> ListRemoved)
        {
            if (!ListPlacedPart.Remove(RemovedPart))
            {
                return;
            }

            ListRemoved.Add(RemovedPart);
            Floor.RemoveEditPart(RemovedPart.Name);
            if (PondMask != null && RemovedPart.Part.Number == Layout.PondPartNumber)
            {
                UpdateRiverView();
            }

            for (int P = ListPlacedPart.Count - 1; P >= 0; --P)
            {
                if (P < ListPlacedPart.Count && ListPlacedPart[P].ListBase.Contains(RemovedPart))
                {
                    RemovePart(ListPlacedPart[P], ListRemoved);
                }
            }
        }

        /// <summary>
        /// PlaceBurnParts: something in the village can burn.
        /// </summary>
        public bool HasBurntPart()
        {
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.IsBurnt)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// CEditMap::BurnEditParts: the cinders of the last fire leave, then what burns does with all that stands on it, some of it for new cinders. What
        /// comes back in ListRemoved did not burn itself.
        /// </summary>
        public void BurnParts(List<VillagePlacedPart> ListRemoved)
        {
            List<VillagePlacedPart> ListTaken = new List<VillagePlacedPart>();
            int SmallCount = GetPlacedCount(VillagePart.SmallCinders);
            int LargeCount = GetPlacedCount(VillagePart.LargeCinders);
            foreach (VillagePlacedPart ActivePart in new List<VillagePlacedPart>(ListPlacedPart))
            {
                if (ActivePart.Part.Number == VillagePart.SmallCinders || ActivePart.Part.Number == VillagePart.LargeCinders)
                {
                    RemovePart(ActivePart, ListTaken);
                }
            }

            VillagePlaceCheck Check = new VillagePlaceCheck();
            foreach (VillagePlacedPart ActivePart in new List<VillagePlacedPart>(ListPlacedPart))
            {
                if (!ActivePart.Part.IsBurnt || !ListPlacedPart.Contains(ActivePart))
                {
                    continue;
                }

                RemovePart(ActivePart, ListTaken);
                if (!ActivePart.Part.HasCinders)
                {
                    continue;
                }

                VillagePart Cinders = GetPart(VillagePart.SmallCinders);
                int CindersCount = SmallCount;
                if (ActivePart.Part.IsHouse)
                {
                    Cinders = GetPart(VillagePart.LargeCinders);
                    CindersCount = LargeCount;
                }

                Rules.CheckPart(Cinders, ActivePart.Position, ActivePart.Turn, Check);
                if (CindersCount >= Cinders.MaximumCount || !Check.IsAllowed)
                {
                    continue;
                }

                PlacePart(Cinders, ActivePart.Position, ActivePart.Turn, Check.ListBase);
                if (ActivePart.Part.IsHouse)
                {
                    ++LargeCount;
                }
                else
                {
                    ++SmallCount;
                }
            }

            foreach (VillagePlacedPart ActivePart in ListTaken)
            {
                if (!ActivePart.Part.IsBurnt)
                {
                    ListRemoved.Add(ActivePart);
                }
            }
        }

        /// <summary>
        /// GroundBalance: the grounds take the heights their weights give them, with all that stands on them. While the party builds, they are drawn on
        /// their way there (StepBalance).
        /// </summary>
        public void UpdateBalance(bool IsShownMoving)
        {
            if (Balance == null)
            {
                return;
            }

            Balance.Weigh(ListPlacedPart);
            float[] ArrayMove = new float[VillageBalance.GroundCount];
            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                ArrayMove[G] = Balance.GetHeight(G) - ListPlacedPart[G].Position.Y;
                Balance.ArrayShownRise[G] -= ArrayMove[G];
                if (!IsShownMoving)
                {
                    Balance.ArrayShownRise[G] = 0f;
                }

                GridRoomPart GroundPart = Floor.GetRoomPart(VillageBalance.ArrayGroundName[G]);
                GroundPart.Position.Y = Balance.GetHeight(G);
                Floor.PlaceRoomPart(GroundPart);
            }

            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                int Ground = VillageBalance.GetGround(ListPlacedPart, ActivePart);
                if (Ground != VillageBalance.NoGround && ArrayMove[Ground] != 0f)
                {
                    ActivePart.Position.Y += ArrayMove[Ground];
                    Floor.RemoveEditPart(ActivePart.Name);
                    ShowPart(ActivePart);
                }
            }

            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                ShowRise(G);
            }
        }

        /// <summary>
        /// One tick of the grounds on their way to their places.
        /// </summary>
        public void StepBalance()
        {
            if (Balance == null)
            {
                return;
            }

            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                if (Balance.StepRise(G))
                {
                    ShowRise(G);
                }
            }
        }

        private void ShowRise(int Ground)
        {
            Floor.SetPartRise(VillageBalance.ArrayGroundName[Ground], Balance.ArrayShownRise[Ground]);
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (VillageBalance.GetGround(ListPlacedPart, ActivePart) == Ground)
                {
                    Floor.SetPartRise(ActivePart.Name, Balance.ArrayShownRise[Ground]);
                }
            }
        }

        /// <summary>
        /// The height of the ground under what stands on ListBase, 0 where the ground does not move.
        /// </summary>
        public float GetGroundHeight(List<VillagePlacedPart> ListBase)
        {
            if (Balance == null || ListBase.Count == 0)
            {
                return 0f;
            }

            int Ground = VillageBalance.GetGround(ListPlacedPart, ListBase[0]);
            if (Ground == VillageBalance.NoGround)
            {
                return 0f;
            }

            return ListPlacedPart[Ground].Position.Y;
        }

        /// <summary>
        /// PlaceRiver: the cell and the ones around it take the pieces they now need.
        /// </summary>
        public void PlaceRiver(int Column, int Row)
        {
            River.SetRiver(Column, Row, true);
            ShowRiverAround(Column, Row);
        }

        /// <summary>
        /// RemoveRiver, then the parts that needed it leave too.
        /// </summary>
        public void RemoveRiver(int Column, int Row, List<VillagePlacedPart> ListRemoved)
        {
            River.SetRiver(Column, Row, false);
            ShowRiverAround(Column, Row);
            for (int P = ListPlacedPart.Count - 1; P >= 0; --P)
            {
                if (P < ListPlacedPart.Count && ListPlacedPart[P].Part.IsRiverSide
                    && !Rules.CheckRiverUnder(ListPlacedPart[P].Part, ListPlacedPart[P].Position, ListPlacedPart[P].Turn))
                {
                    RemovePart(ListPlacedPart[P], ListRemoved);
                }
            }
        }

        private void ShowRiverAround(int Column, int Row)
        {
            for (int R = Row - 1; R <= Row + 1; ++R)
            {
                for (int C = Column - 1; C <= Column + 1; ++C)
                {
                    ShowRiver(C, R);
                }
            }

            UpdateRiverView();
        }

        private void ShowRiver(int Column, int Row)
        {
            string CellName = RiverNameStart + Column + "," + Row;
            Floor.SetEditWalls(CellName, null, Matrix.Identity);
            for (int C = 0; C < VillageRiver.CornerCount; ++C)
            {
                Floor.RemoveEditPart(CellName + "," + C);
            }

            if (!River.IsRiver(Column, Row))
            {
                return;
            }

            List<VillageRiverPiece> ListPiece = River.GetPieces(Column, Row);
            for (int C = 0; C < ListPiece.Count; ++C)
            {
                Floor.AddEditPart(CellName + "," + C, Layout.DicRiverTemplate[ListPiece[C].Shape], ListPiece[C].Position,
                    VillagePlacedPart.GetAngle(ListPiece[C].PartTurn));
            }

            Floor.SetEditWalls(CellName, River.GetWallMesh(Column, Row, RiverWallMargin), Matrix.Identity);
        }

        /// <summary>
        /// CEditParts::SetColor: one of the part's surfaces takes a paint.
        /// </summary>
        public void PaintPart(VillagePlacedPart PlacedPart, int PaintSlot, int PaintNumber)
        {
            PlacedPart.ArrayPaint[PaintSlot] = PaintNumber;
            Floor.PaintEditPart(PlacedPart.Name, PlacedPart.ArrayPaint, Vector3.One);
        }

        /// <summary>
        /// The part the party points at is lit; Vector3.One puts it back.
        /// </summary>
        public void LightPart(VillagePlacedPart PlacedPart, Vector3 Light)
        {
            Floor.PaintEditPart(PlacedPart.Name, PlacedPart.ArrayPaint, Light);
        }

        public void SetResident(VillagePlacedPart House, int Resident)
        {
            House.Resident = Resident;
            Floor.ShowVacancy(House.Name, Resident == VillagePlacedPart.NoResident);
        }

        /// <summary>
        /// The first placed part of a template, by which the scripts name the parts of the village (_GET_EDIT_PARTS_POS), or null.
        /// </summary>
        public VillagePlacedPart GetTemplatePart(string TemplateName)
        {
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.TemplateName == TemplateName)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// GetePlacePartsAtInfoID: how many of a part are placed; the river counts its cells.
        /// </summary>
        public int GetPlacedCount(int PartNumber)
        {
            if (PartNumber == VillagePart.River || PartNumber == VillagePart.PetalStream)
            {
                return GetRiverCells().Count;
            }

            return GetPlacedParts(PartNumber).Count;
        }

        public List<VillagePlacedPart> GetPlacedParts(int PartNumber)
        {
            List<VillagePlacedPart> ListFoundPart = new List<VillagePlacedPart>();
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.Number == PartNumber)
                {
                    ListFoundPart.Add(ActivePart);
                }
            }

            return ListFoundPart;
        }

        /// <summary>
        /// GetTerritoryParts: what stands in a part's surroundings, itself among them.
        /// </summary>
        public List<VillagePlacedPart> GetTerritoryParts(VillagePlacedPart Center)
        {
            List<VillagePlacedPart> ListFoundPart = new List<VillagePlacedPart>();
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (Center.IsInTerritory(ActivePart))
                {
                    ListFoundPart.Add(ActivePart);
                }
            }

            return ListFoundPart;
        }

        /// <summary>
        /// GetChildParts: what stands on a part.
        /// </summary>
        public List<VillagePlacedPart> GetChildParts(VillagePlacedPart Base)
        {
            List<VillagePlacedPart> ListFoundPart = new List<VillagePlacedPart>();
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.ListBase.Contains(Base))
                {
                    ListFoundPart.Add(ActivePart);
                }
            }

            return ListFoundPart;
        }

        /// <summary>
        /// The house a townsperson lives in, or null.
        /// </summary>
        public VillagePlacedPart GetResidentHouse(int Resident)
        {
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.IsHouse && ActivePart.Resident == Resident)
                {
                    return ActivePart;
                }
            }

            return null;
        }
    }
}
