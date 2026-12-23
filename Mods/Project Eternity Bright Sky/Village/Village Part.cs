using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part the party can make and place in the village (EDIT_PARTS of the .gpi, CEditPartsInfo): what it is made from, what it is worth, where it may
    /// stand and the areas it is placed by, which come from its placing mesh (the piece with PIECE_COL_TYPE 1) by the kind of each triangle.
    /// </summary>
    public class VillagePart
    {
        /// <summary>
        /// CPOINT's first number: whose the part's culture points are.
        /// </summary>
        public enum CultureKinds { None = 0, House = 1, Garden = 2, OnHouse = 3, OnRoof = 4, Stand = 5, Alone = 6 }

        /// <summary>
        /// The numbers of the parts the rules name.
        /// </summary>
        public const int StrawHouse = 1;
        public const int PotTorch = 4;
        public const int WoodenGate = 6;
        public const int FruitTree = 7;
        public const int Cart = 17;
        public const int Mailbox = 18;
        public const int BrickHouse = 22;
        public const int IronHouse = 31;
        public const int FirstEyeTree = 40;
        public const int SecondEyeTree = 41;
        public const int NoseTree = 42;
        public const int Hill = 43;
        public const int River = 45;
        public const int FirbitsHouse = 47;
        public const int Ground = 48;
        public const int Pier = 53;
        public const int Rock = 70;
        public const int Grass = 72;
        public const int ChineseStand = 73;
        public const int StarLamp = 74;
        public const int Church = 75;
        public const int LunaStoneLight = 77;
        public const int ShopBoat = 78;
        public const int Windmill = 79;
        public const int Pot = 5;
        public const int Geyser = 76;
        public const int Generator = 80;
        public const int Crane = 81;
        public const int PowerArm = 82;
        public const int MudPile = 85;
        public const int SmallCinders = 86;
        public const int LargeCinders = 87;

        /// <summary>
        /// The parts of the Moon Flower Palace's garden.
        /// </summary>
        public const int PalaceFountain = 57;
        public const int SorrowHall = 59;
        public const int StardustPond = 60;
        public const int StarlightStairs = 61;
        public const int FlowerBed = 62;
        public const int PalaceStairs = 63;
        public const int MoonColumn = 64;
        public const int SilverBench = 65;
        public const int PalaceRoad = 66;
        public const int GardenRoad = 67;
        public const int CamelliaTree = 68;
        public const int PetalStream = 69;

        /// <summary>
        /// PARTS_TYPE.
        /// </summary>
        public const int TypeTree = 2;
        public const int TypeChimney = 3;
        public const int TypeTorch = 6;
        public const int TypeGate = 7;
        public const int TypeFence = 8;

        /// <summary>
        /// PARTS_ATR.
        /// </summary>
        private const int AttributeKept = 0x1;
        private const int AttributeGround = 0x7;
        private const int AttributeQuarterTurn = 0x8;
        private const int AttributeSnapTarget = 0x10;
        private const int AttributeSnap = 0x20;
        private const int AttributeHouse = 0x40;
        private const int AttributeRiver = 0x80;
        private const int AttributeLine = 0x100;
        private const int AttributeFence = 0x130;
        private const int AttributeWall = 0x200;
        private const int AttributeBurnt = 0x1000;
        private const int AttributeCinders = 0x4000;
        private const int AttributeRoof = 0x10000;
        private const int AttributeRoofBase = 0x20000;
        private const int AttributeNoRefund = 0x8000;
        private const int AttributeUnbreakable = 0x40000;
        private const int AttributeRiverSide = 0x80000;
        private const int AttributeNoTerritory = 0xAC2;

        /// <summary>
        /// The gpi's own names for some attributes.
        /// </summary>
        private const int GroundPartsAttribute = 0x7;
        private const int BlockPartsAttribute = 0x30;

        /// <summary>
        /// The kinds of areas of a placing mesh.
        /// </summary>
        private const int AreaFootprint = 1;
        private const int AreaFloor = 2;
        private const int AreaVolume = 3;
        private const int AreaRiver = 5;

        /// <summary>
        /// The game measures the part with this margin and 1 from its place on every axis.
        /// </summary>
        private const float BoundMargin = 10f;
        private const float MeasureOffset = 1f;
        private const float BuriedBottom = -2f;

        /// <summary>
        /// PLACE_EPS when the gpi gives none: how much of the footprint has to stand on something.
        /// </summary>
        private const float DefaultPlacedShare = 0.98f;
        private const float NoShare = 0.00001f;

        public readonly int Number;
        public readonly string Name;
        public readonly string TemplateName;
        public readonly string Comment;
        public readonly int Attributes;
        public readonly List<VillageMaterial> ListMaterial;
        public readonly CultureKinds CultureKind;
        public readonly int CulturePoint;

        /// <summary>
        /// GEO_STONE: the dungeon's floor whose geostone teaches the part (dungeon times 100, plus the floor), 0 for none.
        /// </summary>
        public readonly int Geostone;
        public readonly int MaximumCount;
        public readonly int PaintCount;
        public readonly int PaintUsed;
        public readonly int Type;

        /// <summary>
        /// POLYN: what the part takes of the village's budget (GetMaxPolyn), for each cell of the river too.
        /// </summary>
        public readonly int PolygonCount;

        /// <summary>
        /// WEIGHT: how much it pulls down the ground it stands on (VillageBalance).
        /// </summary>
        public readonly int Weight;

        /// <summary>
        /// MAP_NO -1: every village has the part, so more of it can be made than one village holds.
        /// </summary>
        public readonly bool IsInEveryVillage;
        public readonly float PlacedShare;

        public VillageArea Footprint;
        public VillageArea RiverArea;
        public VillageArea Volume;
        public VillageArea Floors;
        public VillageArea Walls;

        /// <summary>
        /// CEditPartsInfo::box: everything the areas reach.
        /// </summary>
        public Vector3 Minimum;
        public Vector3 Maximum;

        /// <summary>
        /// The box parts snap together by; a fence's is only its middle line.
        /// </summary>
        public Vector3 SnapMinimum;
        public Vector3 SnapMaximum;

        /// <summary>
        /// How much a roof part goes into the slope under it.
        /// </summary>
        public float BuriedDepth;
        public float TerritoryRadius;
        public float TerritoryHeight;
        public Vector3 TerritoryCenter;

        /// <summary>
        /// The statements between EDIT_PARTS and EDIT_PARTS_END.
        /// </summary>
        public VillagePart(string Name, List<GridMapStatement> ListStatement)
        {
            this.Name = Name;
            TemplateName = string.Empty;
            Comment = string.Empty;
            ListMaterial = new List<VillageMaterial>();
            PlacedShare = DefaultPlacedShare;
            foreach (GridMapStatement ActiveStatement in ListStatement)
            {
                switch (ActiveStatement.Tag)
                {
                    case "ID":
                        Number = ActiveStatement.GetInteger(0);
                        break;

                    case "PARTS_NAME":
                        TemplateName = ActiveStatement.GetText(0);
                        break;

                    case "PARTS_ATR":
                        Attributes |= ActiveStatement.GetInteger(0);
                        break;

                    case "GROUND_PARTS":
                        Attributes |= GroundPartsAttribute;
                        break;

                    case "BLOCK_PARTS":
                        Attributes |= BlockPartsAttribute;
                        break;

                    case "RIVER_PARTS":
                        Attributes |= AttributeRiver;
                        break;

                    case "FENCE_PARTS":
                        Attributes |= AttributeFence;
                        break;

                    case "PARTS_MATERIAL":
                        ListMaterial.Add(new VillageMaterial(ActiveStatement.GetInteger(0), ActiveStatement.GetInteger(1)));
                        break;

                    case "PARTS_COMMENT":
                        Comment = GetComment(ActiveStatement.GetText(0));
                        break;

                    case "CPOINT":
                        CultureKind = (CultureKinds)ActiveStatement.GetInteger(0);
                        CulturePoint = ActiveStatement.GetInteger(1);
                        break;

                    case "GEO_STONE":
                        Geostone = ActiveStatement.GetInteger(0);
                        break;

                    case "MAX_NUM":
                        MaximumCount = ActiveStatement.GetInteger(0);
                        break;

                    case "PAINT_NUM":
                        PaintCount = ActiveStatement.GetInteger(0);
                        break;

                    case "PAINT_USED":
                        PaintUsed = ActiveStatement.GetInteger(0);
                        break;

                    case "PARTS_TYPE":
                        Type = ActiveStatement.GetInteger(0);
                        break;

                    case "POLYN":
                        PolygonCount = ActiveStatement.GetInteger(0);
                        break;

                    case "WEIGHT":
                        Weight = ActiveStatement.GetInteger(0);
                        break;

                    case "MAP_NO":
                        IsInEveryVillage = ActiveStatement.GetInteger(0) < 0;
                        break;

                    case "PLACE_EPS":
                        if (ActiveStatement.GetNumber(0) > NoShare)
                        {
                            PlacedShare = ActiveStatement.GetNumber(0);
                        }

                        break;
                }
            }

            Footprint = new VillageArea();
            RiverArea = new VillageArea();
            Volume = new VillageArea();
            Floors = new VillageArea();
            Walls = new VillageArea();
        }

        /// <summary>
        /// The comment without its title line, which repeats the part's name; the text marks a line's end with a backslash and an n.
        /// </summary>
        private static string GetComment(string Text)
        {
            int TitleEnd = Text.IndexOf("\\n", StringComparison.Ordinal);
            if (TitleEnd < 0)
            {
                return Text;
            }

            return Text.Substring(TitleEnd + 2).Replace("\\n", " ").Trim();
        }

        /// <summary>
        /// CEditMap::LoadEditInfo: the areas of the part's placing mesh, and the bounds of its drawn models.
        /// </summary>
        public void SetAreas(DungeonCollisionMesh Mesh, Matrix Local, BoundingBox DrawnBounds)
        {
            if (Mesh != null)
            {
                Footprint = new VillageArea(Mesh, Local, AreaFootprint);
                RiverArea = new VillageArea(Mesh, Local, AreaRiver);
                Volume = new VillageArea(Mesh, Local, AreaVolume);
                Floors = new VillageArea(Mesh, Local, AreaFloor);
                Floors.KeepFloors();
                Walls = new VillageArea(Mesh, Local, AreaFloor);
                Walls.KeepWalls();
            }

            Volume.Minimum.Y = 0f;
            Minimum = Vector3.Zero;
            Maximum = Vector3.Zero;
            AddBounds(Footprint);
            AddBounds(RiverArea);
            AddBounds(Floors);
            AddBounds(Walls);
            AddBounds(Volume);
            SetSnapBox();
            if (IsGround)
            {
                Volume = new VillageArea();
            }

            Vector3 BoundMinimum = DrawnBounds.Min + new Vector3(MeasureOffset);
            Vector3 BoundMaximum = DrawnBounds.Max + new Vector3(MeasureOffset);
            BuriedDepth = 0f;
            if (BoundMinimum.Y < BuriedBottom && IsRoof)
            {
                BuriedDepth = -BoundMinimum.Y;
            }

            Vector3 Span = BoundMaximum - BoundMinimum + new Vector3(BoundMargin * 2f);
            TerritoryRadius = Math.Max(Span.X, Span.Z);
            TerritoryHeight = Span.Y / 2f;
            TerritoryCenter = (BoundMinimum + BoundMaximum) / 2f;
        }

        private void AddBounds(VillageArea Area)
        {
            Minimum = Vector3.Min(Minimum, Area.Minimum);
            Maximum = Vector3.Max(Maximum, Area.Maximum);
        }

        private void SetSnapBox()
        {
            SnapMinimum = Volume.Minimum;
            SnapMaximum = Volume.Maximum;
            if (!IsLine)
            {
                return;
            }

            float Width = SnapMaximum.X - SnapMinimum.X;
            float Depth = SnapMaximum.Z - SnapMinimum.Z;
            if (Width > Depth)
            {
                SnapMinimum.Z += Depth / 2f;
                SnapMaximum.Z = SnapMinimum.Z;
            }
            else
            {
                SnapMinimum.X += Width / 2f;
                SnapMaximum.X = SnapMinimum.X;
            }

            SnapMinimum.Y = 0f;
            SnapMaximum.Y = 0f;
        }

        public float Height
        {
            get
            {
                return Maximum.Y - Minimum.Y;
            }
        }

        /// <summary>
        /// GetPartsMaxWidth.
        /// </summary>
        public float MaximumWidth
        {
            get
            {
                Vector3 Span = Maximum - Minimum;
                return Math.Max(Span.X, Math.Max(Span.Y, Span.Z));
            }
        }

        public bool IsGround
        {
            get
            {
                return (Attributes & AttributeGround) == AttributeGround;
            }
        }

        /// <summary>
        /// The party cannot take it away.
        /// </summary>
        public bool IsKept
        {
            get
            {
                return (Attributes & AttributeKept) != 0;
            }
        }

        /// <summary>
        /// EDIT_PARTS_ATR_NO_STOCK_DESTROY: the made ones cannot be broken up.
        /// </summary>
        public bool IsUnbreakable
        {
            get
            {
                return IsKept || (Attributes & AttributeUnbreakable) != 0;
            }
        }

        /// <summary>
        /// It only turns by quarters.
        /// </summary>
        public bool IsQuarterTurned
        {
            get
            {
                return (Attributes & AttributeQuarterTurn) != 0;
            }
        }

        public bool IsSnapped
        {
            get
            {
                return (Attributes & AttributeSnap) != 0;
            }
        }

        public bool IsSnapTarget
        {
            get
            {
                return (Attributes & AttributeSnapTarget) != 0;
            }
        }

        public bool IsHouse
        {
            get
            {
                return (Attributes & AttributeHouse) != 0;
            }
        }

        public bool IsRiver
        {
            get
            {
                return (Attributes & AttributeRiver) != 0;
            }
        }

        public bool IsLine
        {
            get
            {
                return (Attributes & AttributeLine) != 0;
            }
        }

        public bool IsFence
        {
            get
            {
                return (Attributes & AttributeFence) == AttributeFence;
            }
        }

        /// <summary>
        /// It hangs on a wall of a house.
        /// </summary>
        public bool IsWall
        {
            get
            {
                return (Attributes & AttributeWall) != 0;
            }
        }

        public bool IsRoof
        {
            get
            {
                return (Attributes & AttributeRoof) != 0;
            }
        }

        /// <summary>
        /// Its roof can carry a roof part.
        /// </summary>
        public bool IsRoofBase
        {
            get
            {
                return (Attributes & AttributeRoofBase) != 0;
            }
        }

        /// <summary>
        /// Taken away, it is lost.
        /// </summary>
        public bool IsLost
        {
            get
            {
                return (Attributes & AttributeNoRefund) != 0;
            }
        }

        /// <summary>
        /// EDIT_PARTS_ATR_BURN: it burns while Mount Gundor's fire falls on the village.
        /// </summary>
        public bool IsBurnt
        {
            get
            {
                return (Attributes & AttributeBurnt) != 0;
            }
        }

        /// <summary>
        /// It leaves cinders once burnt.
        /// </summary>
        public bool HasCinders
        {
            get
            {
                return (Attributes & AttributeCinders) != 0;
            }
        }

        /// <summary>
        /// It leaves with the river under it.
        /// </summary>
        public bool IsRiverSide
        {
            get
            {
                return (Attributes & AttributeRiverSide) != 0;
            }
        }

        /// <summary>
        /// It counts among what stands in a house's territory.
        /// </summary>
        public bool IsInTerritory
        {
            get
            {
                return (Attributes & AttributeNoTerritory) == 0;
            }
        }
    }
}
