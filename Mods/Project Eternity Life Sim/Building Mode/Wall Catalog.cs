using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum SurfacePage { Walls, Floors, Doors, Windows, Stairs, Roofs, }

    public enum SurfaceUse { Wall, Floor, Door, Window, Stairs, Roof, DoorLeaf, Deck, Railing, Beam, WallSection, }

    internal enum RailingBends { None, Small, Medium, Large, }

    internal enum StairTrims { None, Panel, Sloped, Flat, Backing, }

    internal sealed class FloorTrimEnd
    {
        internal readonly Vector2 Position;
        internal readonly float Heading;

        internal FloorTrimEnd(Vector2 Position, float Heading)
        {
            this.Position = Position;
            this.Heading = Heading;
        }
    }

    public class SurfaceItem
    {
        public string Name;
        public SurfacePage Page;
        public SurfaceUse Use;
        public string Description;
        public int Price;
        public Vector3 Swatch;
        public float Footstep;
        public string Model;
        // The editor's folders for this item: tags split by ", ", each a path of folders split by "/".
        public string Tags = "";
        public float Span;
        public float Rise;
        public Vector3 ModelShift;
        internal Vector3 ModelSize;
        // The low corner of what the model draws, in its own meters. Known for the models that carry their own shape.
        internal Vector3 ModelStart;
        internal string DoorFrame = BuiltDoor.FrameName;
        internal string[] ArrayAlternateDoorFrame;
        internal int DoorSide;
        internal bool FixedDoorway;
        internal Vector3 DoorOpeningStart;
        internal Vector3 DoorOpeningEnd;
        // Grip points in the source mesh, before fitting the leaf to its frame.
        internal Vector3 FrontGrip;
        internal Vector3 BackGrip;
        internal float StoryHeightMeters = 3f;
        internal int WallGridDivisions = 1;
        internal bool FixedUpright;
        internal Vector2 WallPlacementOrigin;
        internal bool JoinsOverheadEnds;
        internal bool BarBeam;
        internal BoundingBox[] CollisionBounds;
        internal float CollisionYaw;
        internal float[] ArrayCollisionYaw;
        internal Vector2 RailingCorner;
        internal RailingBends RailingBend;
        internal Vector2 RailingMount;
        internal Vector2 RailingStart;
        internal Vector2 RailingEnd;
        internal bool ExtendsBentRailing;
        internal BoundingBox[] WalkSurfaceBounds;
        internal PieceTriangle[] WalkMesh;
        internal PieceTriangle[] ArrayWallFaces;
        internal PieceTriangle[] SolidMesh;
        internal StairTrims StairTrim;
        internal Vector3 StairTrimFoot;
        internal Vector3 StairTrimTop;
        internal Vector3[] ArrayFlightOrigins;
        internal Vector3 StairLandingEdge;
        internal Vector3 StairBaseEdge;
        internal bool NativeStairRise;
        internal FloorTrimEnd TrimStart;
        internal FloorTrimEnd TrimEnd;
        internal bool FloorEdgeStrip;
        internal string SmokeAnimation;
        internal bool HasGlazing;
        // Falling water, mist or a glow: nothing of it is walked on or bumped into.
        internal bool IsVeil;
        internal bool GroundConnectedWalkSurface;
        internal bool ModelOriginAtFloorTop;
        internal float FloorModelTop;
        private ModelGround Ground;

        // The parts of the box around the model that it stands over, when its shape leaves enough of that box free. Only a change to a building asks for them.
        internal List<LotRect> GetGroundAreas()
        {
            if (Ground == null)
            {
                List<PieceTriangle> ListTriangle = new List<PieceTriangle>();
                if (CollisionBounds == null && WalkMesh != null)
                {
                    ListTriangle.AddRange(WalkMesh);
                }

                if (CollisionBounds == null && SolidMesh != null)
                {
                    ListTriangle.AddRange(SolidMesh);
                }

                Ground = new ModelGround(ListTriangle, new Vector2(ModelSize.X, ModelSize.Z));
            }

            return Ground.ListArea;
        }

        internal bool FitsDoorFrame(string Frame)
        {
            if (Frame == null)
            {
                return false;
            }

            return Frame == DoorFrame || (ArrayAlternateDoorFrame != null && Array.IndexOf(ArrayAlternateDoorFrame, Frame) >= 0);
        }

        internal Vector3 ModelScale(BoxVolume Box, bool Overhead = false)
        {
            if (Overhead)
            {
                return new Vector3(Box.Width / ModelSize.X, Box.Length / ModelSize.Y, Box.Height / ModelSize.Z);
            }

            return new Vector3(Box.Width / ModelSize.X, Box.Height / ModelSize.Y, Box.Length / ModelSize.Z);
        }
    }

    public static class WallCatalog
    {
        public const float KitRise = 4.198f;
        internal const string WindmillModel = "Content/Life Sim/Assets/Models/Village Landmarks/Windmill.glb";
        internal static readonly BoundingBox WindmillBounds;
        const string BuildingModels = "Content/Life Sim/Assets/Models/Building Mode/";
        public static readonly SurfacePage[] Pages;

        static readonly SurfaceItem[] Items;
        static readonly Dictionary<string, SurfaceItem> DicFittedModels;

        static WallCatalog()
        {
            Pages = new SurfacePage[]
            {
                SurfacePage.Walls,
                SurfacePage.Floors,
                SurfacePage.Doors,
                SurfacePage.Windows,
                SurfacePage.Stairs,
                SurfacePage.Roofs,
            };
            Items = new SurfaceItem[]
            {
                Module(SurfacePage.Walls, SurfaceUse.Wall, "Medieval Tavern Wall", "A plaster and timber wall.", "Wall.glb", new Vector3(3.026826f, 3.037430f, 0.310260f)),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Wall, "Hearthvale Wall", "A Hearthvale plaster and timber wall.",
                    "Hearthvale/Wall.glb", new Vector3(3.009093f, 2.999775f, 0.438856f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, "Hearthvale Stone Brick Wall", "A full-height section of Hearthvale stone masonry.",
                    "Hearthvale/Stone Brick Wall.glb", new Vector3(3.00000000f, 3.00000000f, 0.40000007f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, "Hearthvale Stone Brick Half Wall", "A half-height section of Hearthvale stone masonry.",
                    "Hearthvale/Stone Brick Half Wall.glb", new Vector3(3.00000000f, 1.50000000f, 0.40000007f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, "Hearthvale Ruined Stone Wall A", "A tall ruin with an unbroken rubble base.",
                    "Hearthvale/Ruined Stone Wall A.glb", new Vector3(3.00000000f, 2.43539048f, 0.57453319f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, "Hearthvale Ruined Stone Wall B", "A broken wall section with an open end.",
                    "Hearthvale/Ruined Stone Wall B.glb", new Vector3(3.00000000f, 1.87788268f, 0.54343014f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, "Hearthvale Ruined Stone Wall C", "A low broken wall section with an open end.",
                    "Hearthvale/Ruined Stone Wall C.glb", new Vector3(3.00000000f, 1.13821914f, 0.55101103f), null, false),
                FixedColumn("Hearthvale Stone Wall Column Tall", "A tall stone column for a wall end or corner.",
                    "Hearthvale/Stone Wall Column Tall.glb", new Vector3(0.621849388f, 3.510405798f, 0.637130916f)),
                FixedColumn("Hearthvale Stone Wall Column Short", "A short stone column for a wall end or corner.",
                    "Hearthvale/Stone Wall Column Short.glb", new Vector3(0.620312065f, 1.756515063f, 0.633317292f)),
                FixedColumn("Hearthvale Damaged Stone Column A", "A damaged stone column with a sloped top.",
                    "Hearthvale/Damaged Stone Column A.glb", new Vector3(0.633317560f, 1.449228048f, 0.620312512f)),
                FixedColumn("Hearthvale Damaged Stone Column B", "A broken stone column with one taller side.",
                    "Hearthvale/Damaged Stone Column B.glb", new Vector3(0.633317560f, 1.751149654f, 0.620312184f)),
                FixedColumn("Hearthvale Damaged Stone Column C", "A low remnant of a stone column.",
                    "Hearthvale/Damaged Stone Column C.glb", new Vector3(0.633317560f, 0.925599098f, 0.619570911f)),
                PivotWallSection("Hearthvale House Wall", "A three-metre Hearthvale house wall with brick infill and timber framing.",
                    "Hearthvale/House Wall.glb", new Vector3(3.000000000f, 2.970511051f, 0.539568953f)),
                FixedColumn("Hearthvale House Wall Column A", "A broad Hearthvale timber column for a house wall end.",
                    "Hearthvale/House Wall Column A.glb", new Vector3(0.597498059f, 3.049999956f, 0.252409816f)),
                FixedColumn("Hearthvale House Wall Column B", "A square Hearthvale timber column for house wall corners.",
                    "Hearthvale/House Wall Column B.glb", new Vector3(0.400000006f, 3.000000002f, 0.399999991f)),
                FixedColumn("Hearthvale House Wall Column C", "A slim Hearthvale timber column for house wall joins.",
                    "Hearthvale/House Wall Column C.glb", new Vector3(0.249999955f, 3.000000002f, 0.250000000f)),
                PivotWallSection("Hearthvale Tavern Wall A 1.5m", "A 1.5m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 1.5m.glb", new Vector3(1.500000000f, 3.000012639f, 0.475686636f)),
                PivotWallSection("Hearthvale Tavern Wall A 1.5m Variant 1", "A 1.5m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 1.5m Variant 1.glb", new Vector3(1.500000000f, 3.000012639f, 0.475686636f)),
                PivotWallSection("Hearthvale Tavern Wall A 1.5m Variant 2", "A 1.5m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 1.5m Variant 2.glb", new Vector3(1.500000000f, 3.000012639f, 0.475686636f)),
                PivotWallSection("Hearthvale Tavern Wall A 3m", "A 3m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 3m.glb", new Vector3(3.000000000f, 3.002162598f, 0.476659071f)),
                PivotWallSection("Hearthvale Tavern Wall A 4.5m", "A 4.5m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 4.5m.glb", new Vector3(4.500000000f, 3.000007052f, 0.475511752f)),
                PivotWallSection("Hearthvale Tavern Wall A 6m", "A 6m Hearthvale tavern wall with plaster and timber framing.",
                    "Hearthvale/Tavern Wall A 6m.glb", new Vector3(6.000000000f, 3.000355732f, 0.475777425f)),
                PivotWallSection("Hearthvale Tavern Wall B 1.5m", "A 1.5m Hearthvale tavern wall with plaster, timber and stone brick.",
                    "Hearthvale/Tavern Wall B 1.5m.glb", new Vector3(1.500000000f, 3.000196323f, 0.438019659f)),
                PivotWallSection("Hearthvale Tavern Wall B 3m", "A 3m Hearthvale tavern wall with plaster, timber and stone brick.",
                    "Hearthvale/Tavern Wall B 3m.glb", new Vector3(3.000000000f, 3.001575443f, 0.438938957f)),
                PivotWallSection("Hearthvale Tavern Wall B 4.5m", "A 4.5m Hearthvale tavern wall with plaster, timber and stone brick.",
                    "Hearthvale/Tavern Wall B 4.5m.glb", new Vector3(4.500000000f, 3.000001977f, 0.437754851f)),
                PivotWallSection("Hearthvale Tavern Wall B 6m", "A 6m Hearthvale tavern wall with plaster, timber and stone brick.",
                    "Hearthvale/Tavern Wall B 6m.glb", new Vector3(6.000000000f, 3.000148850f, 0.438040111f)),
                PivotWallSection("Hearthvale Tavern Wall D 1.5m Left", "A Hearthvale tavern wall with a stone-brick base.",
                    "Hearthvale/Tavern Wall D 1.5m Left.glb", new Vector3(1.500000000f, 3.000000000f, 0.438856345f)),
                PivotWallSection("Hearthvale Tavern Wall D 1.5m Right", "A Hearthvale tavern wall with a stone-brick base.",
                    "Hearthvale/Tavern Wall D 1.5m Right.glb", new Vector3(1.500000000f, 3.000000000f, 0.438856326f)),
                PivotWallSection("Hearthvale Tavern Wall D 4.5m", "A Hearthvale tavern wall with a stone-brick base.",
                    "Hearthvale/Tavern Wall D 4.5m.glb", new Vector3(4.500000000f, 3.000000000f, 0.438856378f)),
                PivotWallSection("Hearthvale Tavern Wall D 1.5m Left Plaster", "A Hearthvale tavern wall with a plaster base.",
                    "Hearthvale/Tavern Wall D 1.5m Left Plaster.glb", new Vector3(1.500000000f, 3.000000000f, 0.438856345f)),
                PivotWallSection("Hearthvale Tavern Wall D 3m Plaster", "A Hearthvale tavern wall with a plaster base.",
                    "Hearthvale/Tavern Wall D 3m Plaster.glb", new Vector3(3.000000000f, 3.000000000f, 0.438856423f)),
                PivotWallSection("Hearthvale Plank Wall 1.5m", "A short section of low Hearthvale plank wall.",
                    "Hearthvale/Plank Wall 1.5m.glb", new Vector3(1.50000000f, 1.60028067f, 0.47550106f)),
                PivotWallSection("Hearthvale Plank Wall 3m", "A long section of low Hearthvale plank wall.",
                    "Hearthvale/Plank Wall 3m.glb", new Vector3(3.00000000f, 1.60047805f, 0.47690170f)),
                PivotWallSection("Hearthvale Plank Wall Inside Corner", "An inside corner for the low Hearthvale plank walls.",
                    "Hearthvale/Plank Wall Inside Corner.glb", new Vector3(1.94110143f, 1.60042144f, 1.94106409f)),
                PivotWallSection("Hearthvale Plank Wall Outside Corner", "An outside corner for the low Hearthvale plank walls.",
                    "Hearthvale/Plank Wall Outside Corner.glb", new Vector3(1.54128557f, 1.60064557f, 1.54128573f)),
                PivotWallSection("Hearthvale Plaster Wall 1.5m", "A narrow Hearthvale plaster and timber wall.",
                    "Hearthvale/Plaster Wall 1.5m.glb", new Vector3(1.50000000f, 4.00000076f, 0.49306153f)),
                PivotWallSection("Hearthvale Plaster Wall 3m", "A full-width Hearthvale plaster and timber wall.",
                    "Hearthvale/Plaster Wall 3m.glb", new Vector3(3.00000000f, 4.00000114f, 0.49306158f)),
                PivotWallSection("Hearthvale Plaster Wall 4.5m", "A 4.5m Hearthvale plaster and timber wall.",
                    "Hearthvale/Plaster Wall 4.5m.glb", new Vector3(4.500000000f, 4.000198179f, 0.493073042f)),
                PivotWallSection("Hearthvale Plaster Wall 6m", "A 6m Hearthvale plaster and timber wall.",
                    "Hearthvale/Plaster Wall 6m.glb", new Vector3(6.000000000f, 4.000198099f, 0.493061379f)),
                PivotWallSection("Hearthvale Plaster Wall Inside Corner", "An inside corner for Hearthvale plaster and timber walls.",
                    "Hearthvale/Plaster Wall Inside Corner.glb", new Vector3(1.94110142f, 4.00014082f, 1.94106424f)),
                PivotWallSection("Hearthvale Plaster Wall Outside Corner", "An outside corner for Hearthvale plaster and timber walls.",
                    "Hearthvale/Plaster Wall Outside Corner.glb", new Vector3(1.55862419f, 4.00040670f, 1.55862401f)),
                PivotWallSection("Hearthvale Plaster Wall Cut Corner", "A compact Hearthvale inside corner with a shortened return.",
                    "Hearthvale/Plaster Wall Cut Corner.glb", new Vector3(0.93775077f, 4.00000344f, 0.94102895f)),
                Module(SurfacePage.Walls, SurfaceUse.Wall, "Medieval Tavern Low Wall", "A half-height timber and plaster wall.", "Wall 2.glb", new Vector3(3.088076115f, 1.543880582f, 0.319806218f)),
                Module(SurfacePage.Walls, SurfaceUse.Wall, "Medieval Tavern Panel Wall", "A full-height timber and plaster wall.", "Wall 3.glb", new Vector3(3.026815891f, 3.024333715f, 0.310260296f)),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Twin Timber Post", "A Hearthvale timber support post.",
                    "Hearthvale/Twin Timber Post.glb", new Vector3(1.98196715f, 3.40279534f, 0.56150514f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Column 4m", "A Hearthvale timber support post.",
                    "Hearthvale/Timber Column 4m.glb", new Vector3(0.98308417f, 4.33822352f, 0.98275936f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Column 6m", "A Hearthvale timber support post.",
                    "Hearthvale/Timber Column 6m.glb", new Vector3(0.97325572f, 6.56829147f, 0.97297409f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Rail Post A", "A Hearthvale timber support post.",
                    "Hearthvale/Timber Rail Post A.glb", new Vector3(0.53633583f, 1.20192261f, 0.53664520f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Rail Post B", "A Hearthvale timber support post.",
                    "Hearthvale/Timber Rail Post B.glb", new Vector3(0.24843689f, 1.24562636f, 0.24846689f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Rail Post B Dark", "A dark timber end post for Hearthvale railings.",
                    "Hearthvale/Timber Rail Post B Dark.glb", new Vector3(0.24843689f, 1.24562636f, 0.24846689f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Beam A", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Timber Beam A.glb", new Vector3(0.15058728f, 3.00105003f, 0.15092569f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Beam B", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Timber Beam B.glb", new Vector3(0.15058728f, 3.00105002f, 0.15105486f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Timber Beam 2m", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Timber Beam 2m.glb", new Vector3(0.08131905f, 2.00007784f, 0.03023442f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Rope Beam A", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Rope Beam A.glb", new Vector3(0.20962947f, 3.00004685f, 0.20986235f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Rope Beam B", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Rope Beam B.glb", new Vector3(0.20963155f, 3.00004685f, 0.20986219f), null, false),
                HearthvaleBarBeam("Bar Beam A", "A slim timber for an upright or overhead bar frame.", new Vector3(0.102325372f, 2.199892419f, 0.102674000f)),
                HearthvaleBarBeam("Bar Beam B", "A metal-bound timber for the bar frame.", new Vector3(0.114291046f, 2.319349120f, 0.125183478f)),
                HearthvaleBarBeam("Bar Beam C", "A flat timber for the bar frame.", new Vector3(0.150000036f, 3.000000001f, 0.059999999f)),
                HearthvaleBarBeam("Bar Beam C Half", "A flat timber for the bar frame.", new Vector3(0.151198521f, 1.500938663f, 0.060317049f)),
                HearthvaleBarBeam("Bar Beam C Short", "A flat timber for the bar frame.", new Vector3(0.150181204f, 0.750089811f, 0.060165370f)),
                HearthvaleBarBeam("Bar Beam D", "A metal-bound timber for the bar frame.", new Vector3(0.139637917f, 0.680565193f, 0.125404235f)),
                HearthvaleBarBeam("Bar Beam E", "A metal-bound timber for the bar frame.", new Vector3(0.138902523f, 0.596305122f, 0.138914563f)),
                HearthvaleBarBeam("Bar Beam F", "A metal-bound timber for the bar frame.", new Vector3(0.088115871f, 0.672257269f, 0.088145446f)),
                EndJoiningBeam("Hearthvale Wide Beam 3m", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Wide Beam 3m.glb", new Vector3(0.80273616f, 3.00508267f, 0.20307815f)),
                EndJoiningBeam("Hearthvale Wide Beam 3m Light", "A wide Hearthvale timber with the light wood finish.",
                    "Hearthvale/Wide Beam 3m Light.glb", new Vector3(0.80273616f, 3.00508267f, 0.20307815f)),
                EndJoiningBeam("Hearthvale Wide Beam 6m", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Wide Beam 6m.glb", new Vector3(0.80474004f, 6.00175674f, 0.20330694f)),
                EndJoiningBeam("Hearthvale Wide Beam 6m Light", "A wide Hearthvale timber with the light wood finish.",
                    "Hearthvale/Wide Beam 6m Light.glb", new Vector3(0.80474004f, 6.00175674f, 0.20330694f)),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Wide Beam Corner", "A curved Hearthvale timber for overhead corners.",
                    "Hearthvale/Wide Beam Corner.glb", new Vector3(0.80301291f, 1.64666623f, 1.26353002f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Wide Beam Corner Dark", "A curved Hearthvale timber with the dark wood finish.",
                    "Hearthvale/Wide Beam Corner Dark.glb", new Vector3(0.80301291f, 1.64666623f, 1.26353002f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Wood Beam A", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Wood Beam A.glb", new Vector3(0.05354579f, 3.00266980f, 0.20439144f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Wood Beam B", "A Hearthvale timber for upright or overhead placement.",
                    "Hearthvale/Wood Beam B.glb", new Vector3(0.20371750f, 3.00051983f, 0.20452774f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Curved Beam 30", "A curved Hearthvale timber for overhead corners.",
                    "Hearthvale/Curved Beam 30.glb", new Vector3(0.20559147f, 2.90177716f, 0.95413014f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Curved Beam 45", "A curved Hearthvale timber for overhead corners.",
                    "Hearthvale/Curved Beam 45.glb", new Vector3(0.20554075f, 2.75587234f, 1.28907901f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, "Hearthvale Curved Beam 90", "A curved Hearthvale timber for overhead corners.",
                    "Hearthvale/Curved Beam 90.glb", new Vector3(0.20554078f, 1.88748547f, 1.87884647f), null, false),
                Module(SurfacePage.Walls, SurfaceUse.Beam, "Medieval Tavern Beam 1", "A timber that can stand upright or span overhead.", "Beam 1.glb", new Vector3(0.281121165f, 4.885053635f, 0.281120360f)),
                Module(SurfacePage.Walls, SurfaceUse.Beam, "Medieval Tavern Beam 2", "A timber that can stand upright or span overhead.", "Beam 2.glb", new Vector3(0.323628843f, 2.328068256f, 0.212145135f)),
                Module(SurfacePage.Walls, SurfaceUse.Beam, "Medieval Tavern Beam 3", "A timber that can stand upright or span overhead.", "Beam 3.glb", new Vector3(0.323629230f, 4.500287056f, 0.323628873f)),
                Module(SurfacePage.Walls, SurfaceUse.Beam, "Medieval Tavern Beam 4", "A timber that can stand upright or span overhead.", "Beam 4.glb", new Vector3(0.323628843f, 2.328068256f, 0.323628724f)),
                Module(SurfacePage.Walls, SurfaceUse.Beam, "Medieval Tavern Beam 5", "A timber that can stand upright or span overhead.", "Beam 5.glb", new Vector3(0.323629171f, 4.500287056f, 0.248094723f)),
                Module(SurfacePage.Doors, SurfaceUse.Door, "Medieval Tavern Doorway", "An open passage in a timber wall.", "Doorway.glb", new Vector3(3.035892f, 3.036081f, 0.323449f)),
                BuildingModule(SurfacePage.Doors, SurfaceUse.Door, "Hearthvale Single Doorway", "A single opening in a Hearthvale three-meter timber wall.",
                    "Hearthvale/Single Doorway.glb", new Vector3(3.00849387f, 2.99975627f, 0.47093909f), null, false),
                BuildingModule(SurfacePage.Doors, SurfaceUse.Door, "Hearthvale Single Doorway Plaster", "A single opening in a Hearthvale timber wall with a plaster base.",
                    "Hearthvale/Single Doorway Plaster.glb", new Vector3(3.00849387f, 2.99975627f, 0.47093909f), null, false),
                BuildingModule(SurfacePage.Doors, SurfaceUse.Door, "Hearthvale Wide Single Doorway", "A single opening in a Hearthvale wider timber wall.",
                    "Hearthvale/Wide Single Doorway.glb", new Vector3(4.51024991f, 2.99982361f, 0.47093910f), null, false),
                HearthvaleSingleLeaf("Hearthvale Single Door B", "Single Door B.glb", new Vector3(1.20832261f, 2.46606958f, 0.19846415f),
                    new Vector3(-0.58724554f, 0.00000000f, -0.08225352f), new Vector3(0.98800000f, 1.17772396f, 0.17900000f), new Vector3(0.99100000f, 1.16672396f, 0.00500000f)),
                HearthvaleSingleLeaf("Hearthvale Single Door C", "Single Door C.glb", new Vector3(1.20832261f, 2.46606958f, 0.19846415f),
                    new Vector3(-0.58724554f, 0.00000000f, -0.08225352f), new Vector3(0.98800000f, 1.17772396f, 0.17900000f), new Vector3(0.99100000f, 1.16672396f, 0.00500000f)),
                BuildingModule(SurfacePage.Doors, SurfaceUse.Door, "Hearthvale Double Doorway", "An open double doorway in a Hearthvale wall.",
                    "Hearthvale/Double Doorway.glb", new Vector3(4.51025f, 3.000768f, 0.495118f), null, false),
                PivotDoorway("Hearthvale Tall Double Doorway", "A stone-and-timber doorway for the four-meter Hearthvale walls.",
                    "Hearthvale/Tall Double Doorway.glb", new Vector3(1.750000000f, 4.001159668f, 0.476332441f)),
                HearthvaleLeaf("Hearthvale Left Double Door", "Left Double Door.glb", -1, new Vector3(.8513710f, 2.5161140f, .2505875f),
                    new Vector3(-.4128258f, 0f, .0667868f), new Vector3(.424f, .82f, .045f), new Vector3(.434f, .838f, -.177f)),
                HearthvaleLeaf("Hearthvale Right Double Door", "Right Double Door.glb", 1, new Vector3(.8465463f, 2.5058287f, .2542197f),
                    new Vector3(.4104135f, 0f, .0672949f), new Vector3(-.432f, .895f, .047f), new Vector3(-.432f, .895f, -.181f)),
                TavernLeaf("Medieval Tavern Door 1", "Door 1.glb", new Vector3(1.165774f, 2.299348f, .154727f), new Vector3(-.553387f, 0f, .059592f), new Vector3(1.0064f, .8494f, .0551f), new Vector3(1.0064f, .8494f, -.1742f)),
                TavernLeaf("Medieval Tavern Door 2", "Door 2.glb", new Vector3(.933677f, 2.359729f, .121945f), new Vector3(-.436948f, 0f, .056856f), new Vector3(.7882f, 1.1239f, .023f), new Vector3(.7903f, 1.1222f, -.1373f)),
                Module(SurfacePage.Floors, SurfaceUse.Floor, "Medieval Tavern Floor", "A section of wooden planks.", "Floor.glb", new Vector3(3f, 0.0579862f, 3f)),
                HearthvaleFloorTile("Stone Tile Floor", "A floor of patterned Hearthvale stone tiles.", 0.00100000f),
                HearthvaleFloorTile("Stone Floor", "A Hearthvale floor of worn stone.", 0.00100000f),
                HearthvaleFloorTile("Brick Floor", "A Hearthvale floor laid with stone bricks.", 0.00100000f),
                HearthvaleFloorTile("Dirt Floor", "A Hearthvale floor of packed earth.", 0.00100000f),
                HearthvaleFloorTile("Damaged Stone Floor", "A stone tile floor with damaged tiles and exposed dirt.", 0.17756867f),
                HearthvaleFloorTile("Stone Tile Relief", "A Hearthvale tile floor with raised stone details.", 0.03335241f),
                HearthvaleFloorEdgeStrip(),
                HearthvaleFloorTile("Plank Floor", "A section of Hearthvale planks.", 0.005000221f, 0.005000221f),
                Module(SurfacePage.Floors, SurfaceUse.Floor, "Medieval Tavern Half Floor", "A half-tile of wooden planks.", "Floor 2.glb", new Vector3(3.000000000f, 0.057986096f, 1.500000000f)),
                Module(SurfacePage.Floors, SurfaceUse.Floor, "Medieval Tavern Quarter Floor", "A quarter-tile of wooden planks.", "Floor 3.glb", new Vector3(1.500000000f, 0.057985831f, 1.500000000f)),
                Balcony(),
                Module(SurfacePage.Floors, SurfaceUse.Deck, "Medieval Tavern Catwalk", "A narrow wooden deck.", "Catwalk.glb", new Vector3(1.2517524f, 0.17462128f, 2.5050356f)),
                Module(SurfacePage.Walls, SurfaceUse.Railing, "Medieval Tavern Railing", "A wooden guard for the edge of a deck.", "Railing.glb", new Vector3(1.1739776f, 0.626327f, 0.09718636f)),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Stair Landing", "A full-width Hearthvale stair landing.",
                    "Hearthvale/Stair Landing.glb", new Vector3(3.00000031f, 0.00500022f, 1.63636371f), null, false),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Short Landing", "A narrow Hearthvale landing panel.",
                    "Hearthvale/Short Landing.glb", new Vector3(1.50000031f, 0.00500022f, 3.00000017f), null, false),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Small Landing", "A compact Hearthvale landing panel.",
                    "Hearthvale/Small Landing.glb", new Vector3(1.50000031f, 0.00500022f, 1.63636370f), null, false),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Rounded Landing A", "A Hearthvale landing with a gently rounded edge.",
                    "Hearthvale/Rounded Landing A.glb", new Vector3(2.94428008f, 0.00500003f, 2.93765754f), null, false, true, RailingBends.Small),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Rounded Landing B", "A Hearthvale landing with a medium rounded edge.",
                    "Hearthvale/Rounded Landing B.glb", new Vector3(2.94428008f, 0.00500003f, 2.93765754f), null, false, true, RailingBends.Medium),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Rounded Landing C", "A Hearthvale landing with a broad rounded edge.",
                    "Hearthvale/Rounded Landing C.glb", new Vector3(2.94428008f, 0.00500003f, 2.93765752f), null, false, true, RailingBends.Large),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Stepped Landing Corner", "A Hearthvale outer landing corner with stepped trim.",
                    "Hearthvale/Stepped Landing Corner.glb", new Vector3(3.05000537f, 0.20312741f, 3.04539607f), null, false, true, RailingBends.Large),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Inside Step Corner", "A Hearthvale inside landing corner with stepped trim.",
                    "Hearthvale/Inside Step Corner.glb", new Vector3(3.13155019f, 0.20185413f, 3.13151783f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Front", "A full-width landing with stepped front trim.",
                    "Hearthvale/Step Border Front.glb", new Vector3(3.05007904f, 0.20432517f, 2.99648628f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Front Half", "A half-width landing with stepped front trim.",
                    "Hearthvale/Step Border Front Half.glb", new Vector3(1.55156395f, 0.20314547f, 2.99064985f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Front Short", "A shallow landing with stepped front trim.",
                    "Hearthvale/Step Border Front Short.glb", new Vector3(3.04999989f, 0.20173263f, 1.62846083f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Side", "A full-width landing with stepped side trim.",
                    "Hearthvale/Step Border Side.glb", new Vector3(3.00000017f, 0.20281041f, 3.04653316f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Side Half", "A shallow landing with stepped side trim.",
                    "Hearthvale/Step Border Side Half.glb", new Vector3(3.00125418f, 0.20575409f, 1.68332331f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Side Short", "A short landing with stepped side trim.",
                    "Hearthvale/Step Border Side Short.glb", new Vector3(1.50000029f, 0.20215659f, 3.04599674f), null, false, true),
                BuildingModule(SurfacePage.Floors, SurfaceUse.Deck, "Hearthvale Step Border Side Half Short", "A short, shallow landing with stepped side trim.",
                    "Hearthvale/Step Border Side Half Short.glb", new Vector3(1.50000029f, 0.20168045f, 1.68162252f), null, false, true),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Short Railing", "A short Hearthvale timber guard.",
                    "Hearthvale/Short Railing.glb", new Vector3(1.54214935f, 0.65486359f, 0.15000003f), null, false),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Long Railing", "A long Hearthvale timber guard.",
                    "Hearthvale/Long Railing.glb", new Vector3(3.04917770f, 0.65486351f, 0.15000005f), null, false),
                BalusterRailing("Hearthvale Short Baluster Railing", "A short Hearthvale guard with tall balusters.",
                    "Hearthvale/Short Baluster Railing.glb", new Vector3(1.50019638f, 1.11384365f, 0.15000003f)),
                BalusterRailing("Hearthvale Short Baluster Railing Dark", "A short Hearthvale guard with dark wood balusters.",
                    "Hearthvale/Short Baluster Railing Dark.glb", new Vector3(1.50019638f, 1.11384365f, 0.15000003f)),
                BalusterRailing("Hearthvale Long Baluster Railing", "A long Hearthvale guard with tall balusters.",
                    "Hearthvale/Long Baluster Railing.glb", new Vector3(3.00022251f, 1.11387413f, 0.15000005f)),
                BalusterRailing("Hearthvale Long Baluster Railing Dark", "A long Hearthvale guard with dark wood balusters.",
                    "Hearthvale/Long Baluster Railing Dark.glb", new Vector3(3.00022251f, 1.11387413f, 0.15000005f)),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Bent Railing 1.5m", "A tall Hearthvale railing for a rounded landing.",
                    "Hearthvale/Bent Railing 1.5m.glb", new Vector3(1.50003358f, 1.11594178f, 1.49999996f), null, false, false, RailingBends.Small),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Bent Railing 1.5m Dark", "A tall Hearthvale railing with the dark wood finish.",
                    "Hearthvale/Bent Railing 1.5m Dark.glb", new Vector3(1.50003358f, 1.11594178f, 1.49999996f), null, false, false, RailingBends.Small),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Bent Railing 2m", "A tall Hearthvale railing for a rounded landing.",
                    "Hearthvale/Bent Railing 2m.glb", new Vector3(2.00000076f, 1.11620548f, 2.00000089f), null, false, false, RailingBends.Medium),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Bent Railing 3m", "A tall Hearthvale railing for a rounded landing.",
                    "Hearthvale/Bent Railing 3m.glb", new Vector3(2.99999985f, 1.11558514f, 2.00003362f), null, false, false, RailingBends.Large),
                BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, "Hearthvale Corner Railing", "A Hearthvale timber guard for two adjoining landing edges.",
                    "Hearthvale/Corner Railing.glb", new Vector3(1.61988098f, 0.65486359f, 1.59614380f), null, false),
                GlazedWindow("Medieval Tavern Window 1", "A timber wall with a paired leaded window.", "Window 1.glb", new Vector3(3.027136f, 3.020891f, 0.310260f)),
                BuildingModule(SurfacePage.Windows, SurfaceUse.Window, "Hearthvale Narrow Window", "A narrow arched window with amber glass.",
                    "Hearthvale/Narrow Window.glb", new Vector3(3.01189483f, 3.00142813f, 0.48817274f), null, true),
                BuildingModule(SurfacePage.Windows, SurfaceUse.Window, "Hearthvale Lit Window", "A timber wall with a lit window.",
                    "Hearthvale/Window.glb", new Vector3(3.014742f, 3.000326f, 0.47287f), null, false),
                GlazedWindow("Medieval Tavern Window 2", "A timber wall with two leaded windows.", "Window 2.glb", new Vector3(3.025997f, 3.028297f, 0.310260f)),
                GlazedWindow("Medieval Tavern Window 3", "A tall timber wall with three leaded windows.", "Window 3.glb", new Vector3(3.000270844f, 4.502541542f, 0.310866058f)),
                GlazedWindow("Medieval Tavern Window 4", "A narrow timber wall with a leaded window.", "Window 4.glb", new Vector3(1.500001073f, 4.502320766f, 0.310259938f)),
                Module(SurfacePage.Stairs, SurfaceUse.Stairs, "Medieval Tavern Stairs", "A timber stair flight to the next level.", "Stairs.glb", new Vector3(1.002499f, 3.2679f, 2.344734f)),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Stairs", "Two timber flights that reach the next floor.",
                    "Hearthvale/Stairs.glb", new Vector3(2.999681f, 3.000467f, 4.136338f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Stairs with Runner", "Broad Hearthvale entry steps with a fitted woven runner.",
                    "Hearthvale/Stairs with Runner.glb", new Vector3(3.01384f, 0.58174f, 5.83636351f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Short Stairs", "A standalone Hearthvale timber flight with its authored height.",
                    "Hearthvale/Short Stairs.glb", new Vector3(1.50642756f, 0.97435547f, 1.26727658f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Wide Short Stairs", "A standalone Hearthvale timber flight with its authored height.",
                    "Hearthvale/Wide Short Stairs.glb", new Vector3(3.00121953f, 0.99101858f, 1.32302505f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Timber Stair Flight", "A standalone Hearthvale timber flight with its authored height.",
                    "Hearthvale/Timber Stair Flight.glb", new Vector3(1.50616794f, 1.53115127f, 2.02169351f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Wide Stair Flight", "A standalone Hearthvale timber flight with its authored height.",
                    "Hearthvale/Wide Stair Flight.glb", new Vector3(2.99968121f, 1.55046739f, 2.08633805f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Stairs, "Hearthvale Stone-Tread Wide Stair Flight", "A wide Hearthvale flight with stone treads.",
                    "Hearthvale/Stone-Tread Wide Stair Flight.glb", new Vector3(2.99968121f, 1.55046739f, 2.08633805f), null, false),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Backing Panel 2m", "A timber wall for the side or underside of a stair flight.",
                    "Hearthvale/Wall-Backed Stairs 2m.glb", new Vector3(0.07352833f, 1.99999976f, 2.00000000f), null, false, false, RailingBends.None, StairTrims.Backing),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Backing Panel 3m Short", "A timber wall for the side or underside of a stair flight.",
                    "Hearthvale/Wall-Backed Stairs 3m Short.glb", new Vector3(0.07352834f, 3.00000000f, 2.00000002f), null, false, false, RailingBends.None, StairTrims.Backing),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Backing Panel 3m", "A timber wall for the side or underside of a stair flight.",
                    "Hearthvale/Wall-Backed Stairs 3m.glb", new Vector3(0.07352836f, 3.00000000f, 3.00000000f), null, false, false, RailingBends.None, StairTrims.Backing),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Backing Panel 4m", "A timber wall for the side or underside of a stair flight.",
                    "Hearthvale/Wall-Backed Stairs 4m.glb", new Vector3(0.07352837f, 3.00000000f, 4.00000000f), null, false, false, RailingBends.None, StairTrims.Backing),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Side Panel 1m", "A stepped timber side panel for a Hearthvale staircase.",
                    "Hearthvale/Stair Side Panel 1m.glb", new Vector3(0.07367799f, 0.98485196f, 1.24589026f), null, false, false, RailingBends.None, StairTrims.Panel),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Side Panel 1.5m", "A stepped timber side panel for a Hearthvale staircase.",
                    "Hearthvale/Stair Side Panel 1.5m.glb", new Vector3(0.07352800f, 1.51200867f, 2.01398254f), null, false, false, RailingBends.None, StairTrims.Panel),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Stair Side Panel 3m", "A stepped timber side panel for a Hearthvale staircase.",
                    "Hearthvale/Stair Side Panel 3m.glb", new Vector3(0.07352833f, 3.01694035f, 4.01229096f), null, false, false, RailingBends.None, StairTrims.Panel),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Sloped Stair Border 1m", "A sloped timber border for a Hearthvale stair flight.",
                    "Hearthvale/Sloped Stair Border 1m.glb", new Vector3(0.15000000f, 1.13922107f, 1.36458756f), null, false, false, RailingBends.None, StairTrims.Sloped),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Sloped Stair Border 2m", "A sloped timber border for a Hearthvale stair flight.",
                    "Hearthvale/Sloped Stair Border 2m.glb", new Vector3(0.15000001f, 1.70681119f, 2.10864355f), null, false, false, RailingBends.None, StairTrims.Sloped),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Sloped Stair Border 4m", "A sloped timber border for a Hearthvale stair flight.",
                    "Hearthvale/Sloped Stair Border 4m.glb", new Vector3(0.15000001f, 3.24999952f, 4.10864355f), null, false, false, RailingBends.None, StairTrims.Sloped),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Sloped Stair Border 6m", "A sloped timber border for a Hearthvale stair flight.",
                    "Hearthvale/Sloped Stair Border 6m.glb", new Vector3(0.15000010f, 4.75000000f, 6.10864307f), null, false, false, RailingBends.None, StairTrims.Sloped),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Flat Stair Border 1.5m", "A flat timber border that continues the stair trim along a landing.",
                    "Hearthvale/Flat Stair Border 1.5m.glb", new Vector3(1.49999991f, 0.49999985f, 0.15000006f), null, false, false, RailingBends.None, StairTrims.Flat),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Flat Stair Border 2m", "A flat timber border that continues the stair trim along a landing.",
                    "Hearthvale/Flat Stair Border 2m.glb", new Vector3(1.99999991f, 0.49999985f, 0.15000005f), null, false, false, RailingBends.None, StairTrims.Flat),
                BuildingModule(SurfacePage.Stairs, SurfaceUse.Railing, "Hearthvale Flat Stair Border 3m", "A flat timber border that continues the stair trim along a landing.",
                    "Hearthvale/Flat Stair Border 3m.glb", new Vector3(3.01000014f, 0.49999985f, 0.15000004f), null, false, false, RailingBends.None, StairTrims.Flat),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Roof", "A tiled roof section. Place it at roof level.", "Roof.glb", new Vector3(10.712866f, 6.894860f, 5.362652f)),
                BuildingModule(SurfacePage.Roofs, SurfaceUse.Roof, "Hearthvale Flat Roof", "A flat plank roof with exposed beams.",
                    "Hearthvale/Flat Roof.glb", new Vector3(3.000000f, 0.155926f, 3.001050f), null, false),
                BuildingModule(SurfacePage.Roofs, SurfaceUse.Roof, "Hearthvale Flat Roof with Chimney", "A Hearthvale flat roof with a smoking masonry chimney.",
                    "Hearthvale/Flat Roof with Chimney.glb", new Vector3(3f, 1.386926f, 3.001050f), "Hearthvale Chimney Smoke", false),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Roof with Chimney", "A tiled roof with a vented chimney.", "Roof with Chimney.glb", new Vector3(10.712866f, 11.336942f, 5.362652f), "Tavern Chimney Smoke"),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Gable", "A timber and plaster gable end.", "Gable 1.glb", new Vector3(8.455050468f, 5.623841286f, 0.559976459f)),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Window Gable", "A gable end with a leaded window.", "Gable 2.glb", new Vector3(8.455050468f, 5.623841286f, 0.559976459f), null, true),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Cut Roof", "A cut-back section of tiled roof.", "Roof Cut.glb", new Vector3(10.712865829f, 6.822378159f, 4.637818336f)),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Damaged Roof", "A broken section of tiled roof.", "Roof Damaged.glb", new Vector3(10.712865829f, 6.894053936f, 5.368206024f)),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Roof End", "A tiled roof end section.", "Roof End.glb", new Vector3(10.712865829f, 6.889914513f, 4.683794022f)),
                Module(SurfacePage.Roofs, SurfaceUse.Roof, "Medieval Tavern Dormer Roof", "A tiled roof section with a dormer window.", "Roof Window.glb", new Vector3(10.712865829f, 6.890044212f, 4.612776756f)),
                Item(SurfacePage.Walls, SurfaceUse.Wall, "Plaster", 15, "A flat coat. The default wall.", new Vector3(0.78f, 0.76f, 0.7f), 1f),
                Item(SurfacePage.Walls, SurfaceUse.Wall, "Brick", 25, "A red brick face.", new Vector3(0.55f, 0.22f, 0.16f), 1f),
                Item(SurfacePage.Walls, SurfaceUse.Wall, "Wood Panel", 40, "Vertical boards.", new Vector3(0.45f, 0.3f, 0.16f), 1f),
                Item(SurfacePage.Walls, SurfaceUse.Wall, "Stone", 30, "Rough grey blocks.", new Vector3(0.5f, 0.5f, 0.48f), 1f),
                Item(SurfacePage.Walls, SurfaceUse.Wall, "Wallpaper", 20, "A printed paper cover.", new Vector3(0.35f, 0.45f, 0.62f), 1f),
                Item(SurfacePage.Doors, SurfaceUse.Door, "Door", 50, "Cuts a doorway into a wall.", new Vector3(0.55f, 0.36f, 0.18f), 1f),
                Opening(SurfaceUse.Door, "Door 1", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_1.glb", 1.736f, 4.188f, new Vector3(0.868f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 2", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_2.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 3", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_3.glb", 1.736f, 4.188f, new Vector3(0.868f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 4", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_4.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 5", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_5.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 6", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_6.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 7", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_7.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 8", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_8.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Door 9", 50, "A single door. It cuts into a wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_9.glb", 1.740f, 4.198f, new Vector3(0.870f, 0f, 0f)),
                Opening(SurfaceUse.Door, "Double Door", 90, "A double door. It needs a longer wall.", new Vector3(0.55f, 0.36f, 0.18f), "Door_Double.glb", 3.472f, 4.188f, Vector3.Zero),
                Item(SurfacePage.Windows, SurfaceUse.Window, "Window", 40, "Cuts a window into a wall.", new Vector3(0.45f, 0.75f, 0.9f), 1f),
                Opening(SurfaceUse.Window, "Large Window 1", 40, "A wide window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Large1.glb", 1.832f, 1.698f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Large Window 2", 40, "A wide window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Large2.glb", 1.832f, 1.698f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Round Window 1", 40, "A round window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Round1.glb", 0.906f, 1.550f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Round Window 2", 40, "A round window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Round2.glb", 0.906f, 1.550f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Round Window 3", 40, "A round window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Round3.glb", 0.906f, 1.550f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Small Window 1", 40, "A small window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Small1.glb", 0.928f, 1.238f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Small Window 2", 40, "A small window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Small2.glb", 0.928f, 1.238f, Vector3.Zero),
                Opening(SurfaceUse.Window, "Small Window 3", 40, "A small window. It cuts into a wall.", new Vector3(0.45f, 0.75f, 0.9f), "Window_Small3.glb", 0.928f, 1.238f, Vector3.Zero),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Hardwood", 20, "A wood plank floor.", new Vector3(0.55f, 0.38f, 0.2f), 1f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Tile", 25, "Square ceramic tiles.", new Vector3(0.75f, 0.78f, 0.8f), 1.25f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Carpet", 30, "A soft covering.", new Vector3(0.4f, 0.22f, 0.28f), 0.5f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Concrete", 10, "A bare poured floor.", new Vector3(0.55f, 0.55f, 0.52f), 1.05f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Dark Gravel", 25, "A coarse dark surface.", new Vector3(0.22f, 0.22f, 0.24f), 1.35f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Metal", 35, "A ringing plate.", new Vector3(0.72f, 0.74f, 0.78f), 1.75f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Snow", 15, "A packed white layer.", new Vector3(0.92f, 0.94f, 0.96f), 0.35f),
                Item(SurfacePage.Floors, SurfaceUse.Floor, "Broken Glass", 20, "Shards underfoot.", new Vector3(0.55f, 0.82f, 0.72f), 2.2f),
                Item(SurfacePage.Stairs, SurfaceUse.Stairs, "Stairs", 80, "A flight up one story.", new Vector3(0.62f, 0.62f, 0.66f), 1f),
            };
            DicFittedModels = new Dictionary<string, SurfaceItem>(StringComparer.OrdinalIgnoreCase);
            DicFittedModels.Add(ChurchLayout.Doorway, ChurchDoorway());
            DemonicChapelLayout.RegisterSurfaces(DicFittedModels);
            AbandonedHouseLayout.RegisterSurfaces(DicFittedModels);
            DicFittedModels.Add(SlateHouseLayout.Model, SlateHouseLayout.Surface());
            DicFittedModels.Add(VillageHallLayout.Model, VillageHallLayout.Surface());
            DicFittedModels.Add(SlateHouseLayout.FloorModel, SlateHouseLayout.FloorSurface());
            DemonicCottageLayout.RegisterSurfaces(DicFittedModels);
            CoveredMarketLayout.RegisterSurfaces(DicFittedModels);
            DicFittedModels.Add(FarmsteadLayout.BarnFloor, new SurfaceItem { ModelSize = VillageDock.DeckBounds.Max - VillageDock.DeckBounds.Min });
            DicFittedModels.Add(FarmsteadLayout.StockFence, new SurfaceItem { ModelSize = FarmsteadLayout.StockFenceBounds.Max - FarmsteadLayout.StockFenceBounds.Min });
            DicFittedModels.Add(BellTowerLayout.StoneWall, BellTowerLayout.Surface());
            DicFittedModels.Add(FarmsteadLayout.Doorway, FarmsteadDoorway());
            DicFittedModels.Add(FarmsteadLayout.YardGate, new SurfaceItem
            {
                ModelSize = FarmsteadLayout.YardGateBounds.Max - FarmsteadLayout.YardGateBounds.Min,
                FrontGrip = new Vector3(1.0608f, 1.0569f, .0936f),
                BackGrip = new Vector3(1.0608f, 1.0569f, -.0309f),
            });
            DicFittedModels.Add(FarmsteadLayout.PlankFloor, new SurfaceItem { ModelSize = FarmsteadLayout.PlankFloorBounds.Max - FarmsteadLayout.PlankFloorBounds.Min });
            DicFittedModels.Add(FarmsteadLayout.WoodRoof, new SurfaceItem { ModelSize = FarmsteadLayout.WoodRoofBounds.Max - FarmsteadLayout.WoodRoofBounds.Min });
            WindmillBounds = new BoundingBox(new Vector3(-2.45635f, 0f, -2.78486f), new Vector3(3.64083f, 11.4653f, 2.84673f));
            DicFittedModels.Add(WindmillModel, Windmill());
            StoneGatehouseLayout.RegisterSurfaces(DicFittedModels);
            DungeonKit.RegisterSurfaces(DicFittedModels);
            DicFittedModels.Add(VillageDock.Deck, new SurfaceItem
            {
                ModelSize = VillageDock.DeckBounds.Max - VillageDock.DeckBounds.Min,
                WalkSurfaceBounds = new BoundingBox[] { VillageDock.WalkBounds },
                GroundConnectedWalkSurface = true,
            });
            DicFittedModels.Add(VillageDock.Support, new SurfaceItem { ModelSize = VillageDock.SupportBounds.Max - VillageDock.SupportBounds.Min });
            DicFittedModels.Add(FarmsteadLayout.WattleFence, new SurfaceItem { ModelSize = new Vector3(0.21988f, 1.0862f, 2.56642f) });
            DicFittedModels.Add(ChurchLayout.LargeWindow, new SurfaceItem
            {
                ModelSize = new Vector3(0.2352f, 4.8739f, 1.9792f),
                HasGlazing = true,
            });
            DicFittedModels.Add(ChurchLayout.GableWindow, new SurfaceItem
            {
                ModelSize = new Vector3(0.5654f, 8.7797f, 14f),
                HasGlazing = true,
            });
            foreach (SurfaceItem SurfaceDefinition in Items)
            {
                if (SurfaceDefinition.ModelSize.X > 0f)
                {
                    DicFittedModels.Add(SurfaceDefinition.Model, SurfaceDefinition);
                }
            }
            TagItems();
        }

        // The folders each item is listed in on the editor's Assets page.
        static void TagItems()
        {
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Stone Wall Column Tall", "Hearthvale Stone Wall Column Short", "Hearthvale Damaged Stone Column A");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Damaged Stone Column B", "Hearthvale Damaged Stone Column C", "Hearthvale House Wall Column A");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale House Wall Column B", "Hearthvale House Wall Column C", "Hearthvale Twin Timber Post", "Hearthvale Timber Column 4m");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Timber Column 6m", "Hearthvale Timber Rail Post A", "Hearthvale Timber Rail Post B");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Timber Rail Post B Dark", "Hearthvale Timber Beam A", "Hearthvale Timber Beam B", "Hearthvale Timber Beam 2m");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Rope Beam A", "Hearthvale Rope Beam B", "Hearthvale Bar Beam A", "Hearthvale Bar Beam B", "Hearthvale Bar Beam C");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Bar Beam C Half", "Hearthvale Bar Beam C Short", "Hearthvale Bar Beam D", "Hearthvale Bar Beam E");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Bar Beam F", "Hearthvale Wide Beam 3m", "Hearthvale Wide Beam 3m Light", "Hearthvale Wide Beam 6m");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Wide Beam 6m Light", "Hearthvale Wide Beam Corner", "Hearthvale Wide Beam Corner Dark", "Hearthvale Wood Beam A");
            Tag("Building/Beams and columns, Sets/Hearthvale", "Hearthvale Wood Beam B", "Hearthvale Curved Beam 30", "Hearthvale Curved Beam 45", "Hearthvale Curved Beam 90");
            Tag("Building/Beams and columns, Sets/Medieval Tavern", "Medieval Tavern Beam 1", "Medieval Tavern Beam 2", "Medieval Tavern Beam 3", "Medieval Tavern Beam 4");
            Tag("Building/Beams and columns, Sets/Medieval Tavern", "Medieval Tavern Beam 5");
            Tag("Building/Decks, Sets/Hearthvale", "Hearthvale Stair Landing", "Hearthvale Short Landing", "Hearthvale Small Landing", "Hearthvale Rounded Landing A");
            Tag("Building/Decks, Sets/Hearthvale", "Hearthvale Rounded Landing B", "Hearthvale Rounded Landing C", "Hearthvale Stepped Landing Corner", "Hearthvale Inside Step Corner");
            Tag("Building/Decks, Sets/Hearthvale", "Hearthvale Step Border Front", "Hearthvale Step Border Front Half", "Hearthvale Step Border Front Short", "Hearthvale Step Border Side");
            Tag("Building/Decks, Sets/Hearthvale", "Hearthvale Step Border Side Half", "Hearthvale Step Border Side Short", "Hearthvale Step Border Side Half Short");
            Tag("Building/Decks, Sets/Medieval Tavern", "Medieval Tavern Balcony", "Medieval Tavern Catwalk");
            Tag("Building/Doors, Sets/Hearthvale", "Hearthvale Single Doorway", "Hearthvale Single Doorway Plaster", "Hearthvale Wide Single Doorway", "Hearthvale Single Door B");
            Tag("Building/Doors, Sets/Hearthvale", "Hearthvale Single Door C", "Hearthvale Double Doorway", "Hearthvale Tall Double Doorway", "Hearthvale Left Double Door");
            Tag("Building/Doors, Sets/Hearthvale", "Hearthvale Right Double Door");
            Tag("Building/Doors, Sets/Medieval Tavern", "Medieval Tavern Doorway", "Medieval Tavern Door 1", "Medieval Tavern Door 2");
            Tag("Building/Doors, Sets/Modern", "Door", "Door 1", "Door 2", "Door 3", "Door 4", "Door 5", "Door 6", "Door 7", "Door 8", "Door 9", "Double Door");
            Tag("Building/Floors, Sets/Hearthvale", "Hearthvale Stone Tile Floor", "Hearthvale Stone Floor", "Hearthvale Brick Floor", "Hearthvale Dirt Floor", "Hearthvale Damaged Stone Floor");
            Tag("Building/Floors, Sets/Hearthvale", "Hearthvale Stone Tile Relief", "Hearthvale Plank B 2.5m", "Hearthvale Plank Floor");
            Tag("Building/Floors, Sets/Medieval Tavern", "Medieval Tavern Floor", "Medieval Tavern Half Floor", "Medieval Tavern Quarter Floor");
            Tag("Building/Floors, Sets/Modern", "Hardwood", "Tile", "Carpet", "Concrete", "Dark Gravel", "Metal", "Snow", "Broken Glass");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Short Railing", "Hearthvale Long Railing", "Hearthvale Short Baluster Railing", "Hearthvale Short Baluster Railing Dark");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Long Baluster Railing", "Hearthvale Long Baluster Railing Dark", "Hearthvale Bent Railing 1.5m");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Bent Railing 1.5m Dark", "Hearthvale Bent Railing 2m", "Hearthvale Bent Railing 3m", "Hearthvale Corner Railing");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Stair Backing Panel 2m", "Hearthvale Stair Backing Panel 3m Short", "Hearthvale Stair Backing Panel 3m");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Stair Backing Panel 4m", "Hearthvale Stair Side Panel 1m", "Hearthvale Stair Side Panel 1.5m", "Hearthvale Stair Side Panel 3m");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Sloped Stair Border 1m", "Hearthvale Sloped Stair Border 2m", "Hearthvale Sloped Stair Border 4m");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Sloped Stair Border 6m", "Hearthvale Flat Stair Border 1.5m", "Hearthvale Flat Stair Border 2m");
            Tag("Building/Railings, Sets/Hearthvale", "Hearthvale Flat Stair Border 3m");
            Tag("Building/Railings, Sets/Medieval Tavern", "Medieval Tavern Railing");
            Tag("Building/Roofs, Sets/Hearthvale", "Hearthvale Flat Roof", "Hearthvale Flat Roof with Chimney");
            Tag("Building/Roofs, Sets/Medieval Tavern", "Medieval Tavern Roof", "Medieval Tavern Roof with Chimney", "Medieval Tavern Gable", "Medieval Tavern Window Gable");
            Tag("Building/Roofs, Sets/Medieval Tavern", "Medieval Tavern Cut Roof", "Medieval Tavern Damaged Roof", "Medieval Tavern Roof End", "Medieval Tavern Dormer Roof");
            Tag("Building/Stairs, Sets/Hearthvale", "Hearthvale Stairs", "Hearthvale Stairs with Runner", "Hearthvale Short Stairs", "Hearthvale Wide Short Stairs");
            Tag("Building/Stairs, Sets/Hearthvale", "Hearthvale Timber Stair Flight", "Hearthvale Wide Stair Flight", "Hearthvale Stone-Tread Wide Stair Flight");
            Tag("Building/Stairs, Sets/Medieval Tavern", "Medieval Tavern Stairs");
            Tag("Building/Stairs, Sets/Modern", "Stairs");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Stone Brick Wall", "Hearthvale Stone Brick Half Wall", "Hearthvale Ruined Stone Wall A", "Hearthvale Ruined Stone Wall B");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Ruined Stone Wall C", "Hearthvale House Wall", "Hearthvale Tavern Wall A 1.5m", "Hearthvale Tavern Wall A 1.5m Variant 1");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Tavern Wall A 1.5m Variant 2", "Hearthvale Tavern Wall A 3m", "Hearthvale Tavern Wall A 4.5m");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Tavern Wall A 6m", "Hearthvale Tavern Wall B 1.5m", "Hearthvale Tavern Wall B 3m", "Hearthvale Tavern Wall B 4.5m");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Tavern Wall B 6m", "Hearthvale Tavern Wall D 1.5m Left", "Hearthvale Tavern Wall D 1.5m Right");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Tavern Wall D 4.5m", "Hearthvale Tavern Wall D 1.5m Left Plaster", "Hearthvale Tavern Wall D 3m Plaster");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Plank Wall 1.5m", "Hearthvale Plank Wall 3m", "Hearthvale Plank Wall Inside Corner");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Plank Wall Outside Corner", "Hearthvale Plaster Wall 1.5m", "Hearthvale Plaster Wall 3m", "Hearthvale Plaster Wall 4.5m");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Plaster Wall 6m", "Hearthvale Plaster Wall Inside Corner", "Hearthvale Plaster Wall Outside Corner");
            Tag("Building/Wall sections, Sets/Hearthvale", "Hearthvale Plaster Wall Cut Corner");
            Tag("Building/Wall surfaces, Sets/Hearthvale", "Hearthvale Wall");
            Tag("Building/Wall surfaces, Sets/Medieval Tavern", "Medieval Tavern Wall", "Medieval Tavern Low Wall", "Medieval Tavern Panel Wall");
            Tag("Building/Wall surfaces, Sets/Modern", "Plaster", "Brick", "Wood Panel", "Stone", "Wallpaper");
            Tag("Building/Windows, Sets/Hearthvale", "Hearthvale Narrow Window", "Hearthvale Lit Window");
            Tag("Building/Windows, Sets/Medieval Tavern", "Medieval Tavern Window 1", "Medieval Tavern Window 2", "Medieval Tavern Window 3", "Medieval Tavern Window 4");
            Tag("Building/Windows, Sets/Modern", "Window", "Large Window 1", "Large Window 2", "Round Window 1", "Round Window 2", "Round Window 3", "Small Window 1", "Small Window 2");
            Tag("Building/Windows, Sets/Modern", "Small Window 3");
        }

        static void Tag(string Tags, params string[] ArrayName)
        {
            foreach (string ItemName in ArrayName)
            {
                Find(ItemName).Tags = Tags;
            }
        }

        static SurfaceItem ChurchDoorway()
        {
            // The two jambs leave the source arch open at ground level.
            SurfaceItem Doorway = new SurfaceItem();
            Doorway.ModelSize = new Vector3(0.5f, 9f, 12f);
            Doorway.CollisionBounds = new BoundingBox[]
            {
                new BoundingBox(new Vector3(0f, 0f, -6f), new Vector3(0.5f, 9f, -1.8f)),
                new BoundingBox(new Vector3(0f, 0f, 1.8f), new Vector3(0.5f, 9f, 6f)),
            };
            return Doorway;
        }

        static SurfaceItem FarmsteadDoorway()
        {
            // The timber module has two posts and a header around its open passage.
            SurfaceItem Doorway = new SurfaceItem();
            Doorway.ModelSize = new Vector3(0.20562f, 3.01144f, 4.98844f);
            Doorway.CollisionBounds = new BoundingBox[]
            {
                new BoundingBox(new Vector3(-0.06464f, 0.00018f, -2.49299f), new Vector3(0.14098f, 3.01162f, -1.5f)),
                new BoundingBox(new Vector3(-0.06464f, 0.00018f, 1.5f), new Vector3(0.14098f, 3.01162f, 2.49545f)),
                new BoundingBox(new Vector3(-0.06464f, 2.6f, -1.5f), new Vector3(0.14098f, 3.01162f, 1.5f)),
            };
            return Doorway;
        }

        static SurfaceItem Windmill()
        {
            SurfaceItem Mill = new SurfaceItem();
            Mill.ModelSize = WindmillBounds.Max - WindmillBounds.Min;
            // Keep the footprint tied to the four posts and the crossed braces beneath the platform.
            Mill.CollisionBounds = new BoundingBox[]
            {
                new BoundingBox(new Vector3(-1.919f, 0f, 0.929f), new Vector3(-1.312f, 2.2f, 1.374f)),
                new BoundingBox(new Vector3(-1.919f, 0f, -1.646f), new Vector3(-1.312f, 2.2f, -1.115f)),
                new BoundingBox(new Vector3(1.221f, 0f, 0.929f), new Vector3(1.953f, 2.2f, 1.374f)),
                new BoundingBox(new Vector3(1.220f, 0f, -1.646f), new Vector3(1.953f, 2.2f, -1.115f)),
                new BoundingBox(new Vector3(-1.839f, 0f, 0.965f), new Vector3(1.684f, 2.66f, 1.28f)),
                new BoundingBox(new Vector3(-1.793f, 0f, -1.588f), new Vector3(1.816f, 2.66f, -1.14f)),
                new BoundingBox(new Vector3(-1.867f, 0f, -1.564f), new Vector3(-1.382f, 2.66f, 1.319f)),
                new BoundingBox(new Vector3(1.279f, 0f, -1.482f), new Vector3(1.804f, 2.697f, 1.235f)),
            };
            return Mill;
        }

        // Buildings can use this model from now on, at the size of its surface.
        internal static void AddFittedModel(string Model, SurfaceItem Surface)
        {
            DicFittedModels.Add(Model, Surface);
        }

        internal static SurfaceItem FittedModel(string Model)
        {
            if (!string.IsNullOrEmpty(Model) && DicFittedModels.TryGetValue(Model, out SurfaceItem Card))
            {
                return Card;
            }

            return null;
        }


        public static string Title(SurfacePage Page)
        {
            if (Page == SurfacePage.Walls)
            {
                return "Walls";
            }

            if (Page == SurfacePage.Doors)
            {
                return "Doors";
            }

            if (Page == SurfacePage.Windows)
            {
                return "Windows";
            }

            if (Page == SurfacePage.Stairs)
            {
                return "Stairs";
            }

            if (Page == SurfacePage.Roofs)
            {
                return "Roofs";
            }

            return "Floors";
        }

        public static List<SurfaceItem> In(SurfacePage Page)
        {
            List<SurfaceItem> ListFound = new List<SurfaceItem>();
            for (int I = 0; I < Items.Length; I++)
            {
                if (Items[I].Page == Page)
                {
                    ListFound.Add(Items[I]);
                }
            }

            return ListFound;
        }

        public static SurfaceItem Find(string Name)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return null;
            }

            for (int I = 0; I < Items.Length; I++)
            {
                if (Items[I].Name == Name)
                {
                    return Items[I];
                }
            }

            return null;
        }

        public static void Draw(CustomSpriteBatch g, SurfacePage Page, int Index, bool OnDelete, int Funds)
        {
            Texture2D Pixel = GameScreen.sprPixel;
            if (Pixel == null)
            {
                return;
            }

            int X = 70;
            int Y = 64;
            int W = Constants.Width - 70 * 2;
            int H = 430;
            g.Draw(Pixel, new Rectangle(X, Y, W, H), new Color(48, 78, 130, 230));
            g.Draw(Pixel, new Rectangle(X, Y, W, 36), new Color(30, 52, 96, 255));

            int TabX = X + 12;
            for (int P = 0; P < Pages.Length; P++)
            {
                bool Here = Pages[P] == Page;
                Rectangle SelectedRectangleBeforeSelection = new Rectangle(TabX, Y + 6, 88, 24);

                Color Selectedcolor;

                if (Here)
                {
                    Selectedcolor = new Color(230, 190, 70, 255);
                }
                else
                {
                    Selectedcolor = new Color(20, 36, 70, 255);
                }

                g.Draw(Pixel, SelectedRectangleBeforeSelection, Selectedcolor);
                Color SelectedTextColor;

                if (Here)
                {
                    SelectedTextColor = Color.Gray;
                }
                else
                {
                    SelectedTextColor = Color.White;
                }

                TextHelper.DrawText(g, Title(Pages[P]), new Vector2(TabX + 6, Y + 8), SelectedTextColor);
                TabX += 92;
            }

            TextHelper.DrawText(g, Title(Page), new Vector2(X + 16, Y + 48), Color.White);
            Rectangle SelectedRectangleBeforeSelection3 = new Rectangle(X + W - 170, Y + 44, 150, 26);

            Color Selectedcolor3;

            if (OnDelete)
            {
                Selectedcolor3 = new Color(230, 190, 70, 255);
            }
            else
            {
                Selectedcolor3 = new Color(120, 40, 40, 255);
            }

            g.Draw(Pixel, SelectedRectangleBeforeSelection3, Selectedcolor3);
            Color SelectedTextColor3;

            if (OnDelete)
            {
                SelectedTextColor3 = Color.Gray;
            }
            else
            {
                SelectedTextColor3 = Color.White;
            }

            TextHelper.DrawTextRightAligned(g, "[G] Delete Mode", new Vector2(X + W - 28, Y + 48), SelectedTextColor3);

            List<SurfaceItem> ListStock = In(Page);
            int RowH = 32;
            int Visible = System.Math.Max(1, (H - 124) / RowH);
            int First = 0;
            if (Index >= Visible)
            {
                First = Index - Visible + 1;
            }

            if (First > ListStock.Count - Visible)
            {
                First = System.Math.Max(0, ListStock.Count - Visible);
            }

            int RowY = Y + 84;
            int Last = System.Math.Min(ListStock.Count, First + Visible);
            for (int S = First; S < Last; S++)
            {
                bool Selected = S == Index && !OnDelete;
                Rectangle SelectedRectangleBeforeSelection2 = new Rectangle(X + 12, RowY, 180, 28);

                Color Selectedcolor2;

                if (Selected)
                {
                    Selectedcolor2 = new Color(220, 230, 245, 255);
                }
                else
                {
                    Selectedcolor2 = new Color(20, 40, 80, 180);
                }

                g.Draw(Pixel, SelectedRectangleBeforeSelection2, Selectedcolor2);
                Color SelectedTextColor2;

                if (Selected)
                {
                    SelectedTextColor2 = Color.Gray;
                }
                else
                {
                    SelectedTextColor2 = Color.White;
                }

                TextHelper.DrawText(g, ListStock[S].Name, new Vector2(X + 20, RowY + 4), SelectedTextColor2);
                RowY += RowH;
            }

            if (ListStock.Count == 0 || Index < 0 || Index >= ListStock.Count)
            {
                DrawFunds(g, Pixel, X, Y, W, H, Funds);
                return;
            }

            SurfaceItem Card = ListStock[Index];
            int CardX = X + 214;
            TextHelper.DrawText(g, Card.Name, new Vector2(CardX, Y + 84), Color.White);
            DrawPreview(g, Card, new Rectangle(CardX, Y + 112, 200, 150));
            TextHelper.DrawText(g, "$ " + Card.Price, new Vector2(CardX + 220, Y + 120), Color.Gold);
            Wrap(g, Card.Description, CardX, Y + 276);
            DrawFunds(g, Pixel, X, Y, W, H, Funds);
        }

        static void DrawFunds(CustomSpriteBatch g, Texture2D Pixel, int X, int Y, int W, int H, int Funds)
        {
            g.Draw(Pixel, new Rectangle(X, Y + H - 36, W, 36), new Color(20, 40, 70, 255));
            TextHelper.DrawText(g, "Funds", new Vector2(X + 16, Y + H - 28), Color.White);
            TextHelper.DrawText(g, "$ " + Funds, new Vector2(X + W - 140, Y + H - 28), Color.Gold);
        }

        static void Wrap(CustomSpriteBatch g, string Text, int X, int Y)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return;
            }

            string[] ArrayWords = Text.Split(' ');
            string Line = "";
            int Row = 0;
            for (int W = 0; W < ArrayWords.Length; W++)
            {
                string Next;
                if (Line.Length == 0)
                {
                    Next = ArrayWords[W];
                }
                else
                {
                    Next = Line + " " + ArrayWords[W];
                }
                if (Next.Length > 58 && Line.Length > 0)
                {
                    TextHelper.DrawText(g, Line, new Vector2(X, Y + Row * 20), Color.LightGray);
                    Row++;
                    Line = ArrayWords[W];
                }
                else
                {
                    Line = Next;
                }
            }

            if (Line.Length > 0)
            {
                TextHelper.DrawText(g, Line, new Vector2(X, Y + Row * 20), Color.LightGray);
            }
        }

        internal static void DrawPreview(CustomSpriteBatch g, SurfaceItem Card, Rectangle Frame)
        {
            g.End();
            GraphicsDevice Device = g.GraphicsDevice;
            Viewport Previous = Device.Viewport;
            Device.Viewport = new Viewport(Frame.X, Frame.Y, Frame.Width, Frame.Height);
            Device.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
            BuildingItem Box = new BuildingItem();
            if (Card.Use == SurfaceUse.Floor)
            {
                Box.Kind = BuildingKind.Floor;
                Box.Width = Card.ModelSize.X / 3f * 32f;
                Box.Height = 4f;
                Box.Length = Card.ModelSize.Z / 3f * 32f;
            }
            else if (Card.Use == SurfaceUse.Wall)
            {
                Box.Kind = BuildingKind.Wall;
                Box.Width = 36f;
                Box.Height = 28f;
                Box.Length = 4f;
            }
            else if (Card.ModelSize.X > 0f && (Card.Use == SurfaceUse.Stairs || Card.Use == SurfaceUse.Roof ||
                Card.Use == SurfaceUse.Deck || Card.Use == SurfaceUse.Railing || Card.Use == SurfaceUse.Beam || Card.Use == SurfaceUse.WallSection))
            {
                Box.Kind = BuildingKind.Stairs;
                if (Card.Use == SurfaceUse.WallSection)
                {
                    Box.Kind = BuildingKind.Wall;
                }
                if (Card.Use == SurfaceUse.Roof)
                {
                    Box.Kind = BuildingKind.Roof;
                }
                float DisplayScale = 36f / System.Math.Max(Card.ModelSize.X, System.Math.Max(Card.ModelSize.Y, Card.ModelSize.Z));
                Box.Width = Card.ModelSize.X * DisplayScale;
                Box.Height = Card.ModelSize.Y * DisplayScale;
                Box.Length = Card.ModelSize.Z * DisplayScale;
            }
            else if (Card.Use == SurfaceUse.Window)
            {
                Box.Kind = BuildingKind.Window;
                if (Card.Rise > 0f)
                {
                    Box.Height = 18f;
                }
                else
                {
                    Box.Height = 28f;
                }
                if (Card.Span > 0f)
                {
                    Box.Width = Card.Span / Card.Rise * Box.Height;
                }
                else
                {
                    Box.Width = 16f;
                }
                Box.Length = 4f;
            }
            else
            {
                Box.Kind = BuildingKind.Door;
                Box.Height = 28f;
                if (Card.Span > 0f)
                {
                    Box.Width = Card.Span / Card.Rise * Box.Height;
                }
                else
                {
                    Box.Width = 16f;
                }
                Box.Length = 4f;
            }

            Box.Model = Card.Model;
            Box.ModelMeters = Card.Rise;
            Box.ModelShift = Card.ModelShift;

            Box.Swatch = Card.Swatch;
            Vector3 Target = new Vector3(0f, Box.Height * 0.5f, 0f);
            if (Card.Use == SurfaceUse.Deck)
            {
                Target.Y = 0f;
            }
            Vector3 Eye = Target + new Vector3(40f, 24f, 36f);
            Matrix View = Matrix.CreateLookAt(Eye, Target, Vector3.Up);
            float Aspect = Frame.Width / (float)Frame.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 200f);
            PlacedBoxDraw.Show(Device, Box, View, Projection);
            Device.Viewport = Previous;
            g.Begin();
        }

        static SurfaceItem Item(SurfacePage Page, SurfaceUse Use, string Name, int Price, string Description, Vector3 Swatch, float Footstep)
        {
            SurfaceItem Card = new SurfaceItem();
            Card.Page = Page;
            Card.Use = Use;
            Card.Name = Name;
            Card.Price = Price;
            Card.Description = Description;
            Card.Swatch = Swatch;
            Card.Footstep = Footstep;
            return Card;
        }

        static SurfaceItem Balcony()
        {
            SurfaceItem Card = Module(SurfacePage.Floors, SurfaceUse.Deck, "Medieval Tavern Balcony",
                "A covered balcony with guards on three sides. Place it at landing level.", "Balcony.glb", new Vector3(6.20041f, 6.2998824f, 3.2623f));
            Card.StoryHeightMeters = 3.267448f;
            return Card;
        }

        static SurfaceItem GlazedWindow(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = Module(SurfacePage.Windows, SurfaceUse.Window, Name, Description, File, Size);
            Card.HasGlazing = true;
            return Card;
        }

        static SurfaceItem HearthvaleLeaf(string Name, string File, int Side, Vector3 Size, Vector3 ModelShift, Vector3 FrontGrip, Vector3 BackGrip)
        {
            SurfaceItem Card = DoorLeaf(Name, "A hinged leaf for the Hearthvale double doorway.", "Hearthvale/" + File, Size, ModelShift, FrontGrip, BackGrip);
            Card.DoorFrame = "Hearthvale Double Doorway";
            Card.ArrayAlternateDoorFrame = new string[] { "Hearthvale Tall Double Doorway" };
            Card.DoorSide = Side;
            return Card;
        }

        static SurfaceItem HearthvaleFloorEdgeStrip()
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Floors, SurfaceUse.Floor, "Hearthvale Plank B 2.5m", "A narrow floor plank that snaps flush beside Hearthvale tiles.",
                "Hearthvale/Plank B 2.5m.glb", new Vector3(.2f, .040903537f, 2.5f), null, false);
            Card.ModelOriginAtFloorTop = true;
            Card.FloorEdgeStrip = true;
            Card.TrimStart = new FloorTrimEnd(new Vector2(0f, -1.25f), 0f);
            Card.TrimEnd = new FloorTrimEnd(new Vector2(0f, 1.25f), 0f);
            return Card;
        }

        static SurfaceItem HearthvaleFloorTile(string Name, string Description, float Height, float ModelTop = 0f)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Floors, SurfaceUse.Floor, "Hearthvale " + Name, Description, "Hearthvale/" + Name + ".glb",
                new Vector3(3f, Height, 3f), null, false);
            Card.ModelOriginAtFloorTop = true;
            Card.FloorModelTop = ModelTop;
            return Card;
        }

        static SurfaceItem HearthvaleSingleLeaf(string Name, string File, Vector3 Size, Vector3 ModelShift, Vector3 FrontGrip, Vector3 BackGrip)
        {
            SurfaceItem Card = DoorLeaf(Name, "A hinged door for Hearthvale single doorways.", "Hearthvale/" + File, Size, ModelShift, FrontGrip, BackGrip);
            Card.DoorFrame = "Hearthvale Single Doorway";
            Card.ArrayAlternateDoorFrame = new string[] { "Hearthvale Wide Single Doorway", "Hearthvale Single Doorway Plaster" };
            return Card;
        }

        static SurfaceItem TavernLeaf(string Name, string File, Vector3 Size, Vector3 ModelShift, Vector3 FrontGrip, Vector3 BackGrip)
        {
            return DoorLeaf(Name, "A hinged door for the Medieval Tavern doorway.", "Medieval Tavern/" + File, Size, ModelShift, FrontGrip, BackGrip);
        }

        static SurfaceItem DoorLeaf(string Name, string Description, string File, Vector3 Size, Vector3 ModelShift, Vector3 FrontGrip, Vector3 BackGrip)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Doors, SurfaceUse.DoorLeaf, Name, Description, File, Size, null, false);
            Card.ModelShift = ModelShift;
            Card.FrontGrip = FrontGrip;
            Card.BackGrip = BackGrip;
            Card.Price = 55;
            return Card;
        }

        static SurfaceItem Module(SurfacePage Page, SurfaceUse Use, string Name, string Description, string File, Vector3 Size, string SmokeAnimation = null, bool HasGlazing = false)
        {
            return BuildingModule(Page, Use, Name, Description, "Medieval Tavern/" + File, Size, SmokeAnimation, HasGlazing);
        }

        static SurfaceItem HearthvaleBarBeam(string Name, string Description, Vector3 Size)
        {
            SurfaceItem Card = EndJoiningBeam("Hearthvale " + Name, Description, "Hearthvale/" + Name + ".glb", Size);
            Card.BarBeam = true;
            return Card;
        }

        static SurfaceItem EndJoiningBeam(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, Name, Description, File, Size, null, false);
            Card.JoinsOverheadEnds = true;
            return Card;
        }

        static SurfaceItem FixedColumn(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Walls, SurfaceUse.Beam, Name, Description, File, Size, null, false);
            Card.WallGridDivisions = 4;
            Card.FixedUpright = true;
            return Card;
        }

        static SurfaceItem PivotDoorway(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Doors, SurfaceUse.Door, Name, Description, File, Size, null, false);
            Card.FixedDoorway = true;
            Card.WallGridDivisions = 4;
            return Card;
        }

        static SurfaceItem PivotWallSection(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Walls, SurfaceUse.WallSection, Name, Description, File, Size, null, false);
            Card.WallGridDivisions = 4;
            return Card;
        }

        static SurfaceItem BalusterRailing(string Name, string Description, string File, Vector3 Size)
        {
            SurfaceItem Card = BuildingModule(SurfacePage.Walls, SurfaceUse.Railing, Name, Description, File, Size, null, false);
            Card.ExtendsBentRailing = true;
            return Card;
        }

        static SurfaceItem BuildingModule(SurfacePage Page, SurfaceUse Use, string Name, string Description, string File, Vector3 Size, string SmokeAnimation, bool HasGlazing,
            bool HasWalkMesh = false, RailingBends RailingBend = RailingBends.None, StairTrims StairTrim = StairTrims.None)
        {
            SurfaceItem Card = Item(Page, Use, Name, 30, Description, new Vector3(0.62f, 0.51f, 0.37f), 1f);
            Card.Model = BuildingModels + File;
            Card.ModelSize = Size;
            Card.SmokeAnimation = SmokeAnimation;
            Card.HasGlazing = HasGlazing;
            Card.RailingBend = RailingBend;
            Card.StairTrim = StairTrim;
            Card.Span = Size.X;
            Card.Rise = Size.Y;
            if (Use == SurfaceUse.Door || Use == SurfaceUse.Stairs || Use == SurfaceUse.Deck || Use == SurfaceUse.Railing || Use == SurfaceUse.WallSection || Use == SurfaceUse.Beam)
            {
                string PathToModel = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Card.Model);
                ModelRoot Root = null;
                if (System.IO.File.Exists(PathToModel))
                {
                    Root = ModelShapeReader.Read(PathToModel);
                }
                if (Use == SurfaceUse.Railing)
                {
                    List<float> ListYaw = new List<float>();
                    if (StairTrim == StairTrims.Sloped)
                    {
                        Card.SolidMesh = ReadTriangleScene(Root, "Collision");
                    }
                    else
                    {
                        Card.CollisionBounds = ReadCollisionBounds(Root, "Collision", ListYaw);
                        Card.ArrayCollisionYaw = ListYaw.ToArray();
                    }
                    if (StairTrim == StairTrims.Sloped || StairTrim == StairTrims.Panel)
                    {
                        Card.StairTrimFoot = PlanPoint(Root, "Stair Trim Foot");
                        Card.StairTrimTop = PlanPoint(Root, "Stair Trim Top");
                    }
                    if (RailingBend == RailingBends.None)
                    {
                        Card.RailingCorner = ReadPlanMarker(Root, "Railing Corner");
                    }
                    else
                    {
                        Card.RailingStart = ReadPlanMarker(Root, "Railing Start");
                        Card.RailingEnd = ReadPlanMarker(Root, "Railing End");
                    }
                }
                else
                {
                    Card.CollisionBounds = ReadCollisionBounds(Root, "Collision");
                }
                if (Use == SurfaceUse.Stairs)
                {
                    Node LowerFlight = PlanMarker(Root, "Lower flight LOD0");
                    Node UpperFlight = PlanMarker(Root, "Upper flight LOD0");
                    if (LowerFlight != null && UpperFlight != null)
                    {
                        Card.ArrayFlightOrigins = new Vector3[] { PlanPoint(LowerFlight), PlanPoint(UpperFlight) };
                        Card.StairLandingEdge = PlanPoint(Root, "Stair Landing Edge");
                    }
                    else
                    {
                        Node Flight = PlanMarker(Root, "Stair Flight Origin");
                        Node BaseEdge = PlanMarker(Root, "Stair Base Edge");
                        Node LandingEdge = PlanMarker(Root, "Stair Landing Edge");
                        if (Flight != null && BaseEdge != null && LandingEdge != null)
                        {
                            Card.ArrayFlightOrigins = new Vector3[] { PlanPoint(Flight) };
                            Card.StairBaseEdge = PlanPoint(BaseEdge);
                            Card.StairLandingEdge = PlanPoint(LandingEdge);
                            Card.NativeStairRise = true;
                        }
                    }
                }
                if (Use == SurfaceUse.Deck)
                {
                    if (HasWalkMesh)
                    {
                        Card.WalkMesh = ReadTriangleScene(Root, "Walk Surface");
                        Card.TrimStart = ReadFloorTrimEnd(Root, "Floor Trim Start");
                        Card.TrimEnd = ReadFloorTrimEnd(Root, "Floor Trim End");
                        if (RailingBend != RailingBends.None)
                        {
                            Card.RailingMount = ReadPlanMarker(Root, "Railing Mount");
                        }
                    }
                    else
                    {
                        Card.WalkSurfaceBounds = ReadCollisionBounds(Root, "Walk Surface");
                    }
                }
                if (Use == SurfaceUse.WallSection || Use == SurfaceUse.Beam || Use == SurfaceUse.Door)
                {
                    Card.WallPlacementOrigin = ReadPlanMarker(Root, "Placement Origin");
                }
                if (Use == SurfaceUse.Door)
                {
                    Card.DoorOpeningStart = PlanPoint(Root, "Door Opening Start");
                    Card.DoorOpeningEnd = PlanPoint(Root, "Door Opening End");
                }
            }
            return Card;
        }

        internal static PieceTriangle[] ReadDefaultWallFaces(ModelRoot Root)
        {
            List<PieceTriangle> ListTriangle = new List<PieceTriangle>();
            AddSceneTriangles(Root.DefaultScene, ListTriangle, true);
            return ListTriangle.ToArray();
        }

        internal static PieceTriangle[] ReadTriangleScene(ModelRoot Root, string SceneName)
        {
            List<PieceTriangle> ListTriangle = new List<PieceTriangle>();
            if (Root == null)
            {
                return ListTriangle.ToArray();
            }

            foreach (Scene ActiveScene in Root.LogicalScenes)
            {
                if (ActiveScene == Root.DefaultScene || ActiveScene.Name != SceneName)
                {
                    continue;
                }

                AddSceneTriangles(ActiveScene, ListTriangle, false);
            }

            return ListTriangle.ToArray();
        }

        internal static float WallFaceDepth(BuildingItem Wall, float Along, float Height, float Side)
        {
            SurfaceItem Card = FittedModel(Wall.Model);
            if (Card == null)
            {
                return Wall.Length * .5f;
            }

            Vector3 Scale = Card.ModelScale(Wall.Body);
            float X = Along / Scale.X - Wall.ModelShift.X;
            float Y = Height / Scale.Y - Wall.ModelShift.Y;
            float Face = float.NegativeInfinity;
            foreach (PieceTriangle Surface in WallFaces(Card, Wall.Model))
            {
                float Depth = Surface.HeightAt(X, Y);
                if (float.IsFinite(Depth))
                {
                    Face = MathF.Max(Face, Side * (Depth + Wall.ModelShift.Z) * Scale.Z);
                }
            }
            return Face;
        }

        internal static float WallFaceWithin(BuildingItem Wall, float Along, float CenterHeight, float Width, float Rise, float Side)
        {
            SurfaceItem Card = FittedModel(Wall.Model);
            if (Card == null)
            {
                return Wall.Length * .5f;
            }

            Vector3 Scale = Card.ModelScale(Wall.Body);
            Vector2 Center = new Vector2(Along / Scale.X - Wall.ModelShift.X, CenterHeight / Scale.Y - Wall.ModelShift.Y);
            Vector2 HalfSize = new Vector2(Width / Scale.X, Rise / Scale.Y) * .5f;
            float Face = float.NegativeInfinity;
            foreach (PieceTriangle Surface in WallFaces(Card, Wall.Model))
            {
                Face = MathF.Max(Face, Surface.HeightWithin(Center, Vector2.UnitX, Vector2.UnitY, HalfSize, Side));
            }
            return (Face + Side * Wall.ModelShift.Z) * Scale.Z;
        }

        static PieceTriangle[] WallFaces(SurfaceItem Card, string Model)
        {
            if (Card.ArrayWallFaces == null)
            {
                List<PieceTriangle> ListFace = new List<PieceTriangle>();
                string PathToModel = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model);
                if (File.Exists(PathToModel))
                {
                    AddSceneTriangles(ModelShapeReader.Read(PathToModel).DefaultScene, ListFace, true);
                }
                Card.ArrayWallFaces = ListFace.ToArray();
            }
            return Card.ArrayWallFaces;
        }

        static void AddSceneTriangles(Scene SourceScene, List<PieceTriangle> ListTriangle, bool WallFace)
        {
            foreach (Node MeshNode in Node.Flatten(SourceScene))
            {
                if (MeshNode.Mesh == null)
                {
                    continue;
                }

                foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
                {
                    Accessor Positions = Primitive.GetVertexAccessor("POSITION");
                    Accessor Indices = Primitive.IndexAccessor;
                    if (Positions == null || Indices == null || Primitive.DrawPrimitiveType != SharpGLTF.Schema2.PrimitiveType.TRIANGLES)
                    {
                        continue;
                    }

                    IList<System.Numerics.Vector3> ListPositions = Positions.AsVector3Array();
                    IList<uint> ListIndices = Indices.AsIndicesArray();
                    System.Numerics.Matrix4x4 Transform = MeshNode.WorldMatrix;
                    for (int I = 0; I + 2 < ListIndices.Count; I += 3)
                    {
                        Vector3 A = ScenePoint(ListPositions[Convert.ToInt32(ListIndices[I])], Transform, WallFace);
                        Vector3 B = ScenePoint(ListPositions[Convert.ToInt32(ListIndices[I + 1])], Transform, WallFace);
                        Vector3 C = ScenePoint(ListPositions[Convert.ToInt32(ListIndices[I + 2])], Transform, WallFace);
                        ListTriangle.Add(new PieceTriangle(A, B, C));
                    }
                }
            }
        }

        static Vector3 ScenePoint(System.Numerics.Vector3 Point, System.Numerics.Matrix4x4 Transform, bool WallFace)
        {
            Point = System.Numerics.Vector3.Transform(Point, Transform);
            if (WallFace)
            {
                return new Vector3(Point.X, Point.Y, Point.Z);
            }
            return new Vector3(Point.X, Point.Z, Point.Y);
        }

        static Vector3 PlanPoint(ModelRoot Root, string Name)
        {
            Node Marker = PlanMarker(Root, Name);
            if (Marker == null)
            {
                return Vector3.Zero;
            }

            return PlanPoint(Marker);
        }

        static Vector3 PlanPoint(Node Marker)
        {
            System.Numerics.Vector3 Point = Marker.WorldMatrix.Translation;
            return new Vector3(Point.X, Point.Z, Point.Y);
        }

        static FloorTrimEnd ReadFloorTrimEnd(ModelRoot Root, string Name)
        {
            Node Marker = PlanMarker(Root, Name);
            if (Marker == null)
            {
                return null;
            }

            System.Numerics.Matrix4x4 Pose = Marker.WorldMatrix;
            System.Numerics.Vector3 Point = Pose.Translation;
            return new FloorTrimEnd(new Vector2(Point.X, Point.Z), MathF.Atan2(Pose.M13, Pose.M11));
        }

        static Vector2 ReadPlanMarker(ModelRoot Root, string Name)
        {
            Node Marker = PlanMarker(Root, Name);
            if (Marker == null)
            {
                return Vector2.Zero;
            }

            System.Numerics.Vector3 Point = Marker.WorldMatrix.Translation;
            return new Vector2(Point.X, Point.Z);
        }

        static Node PlanMarker(ModelRoot Root, string Name)
        {
            if (Root != null)
            {
                foreach (Node ActiveNode in Root.DefaultScene.VisualChildren)
                {
                    if (ActiveNode.Name == Name)
                    {
                        return ActiveNode;
                    }
                }
            }
            return null;
        }

        internal static BoundingBox[] ReadCollisionBounds(ModelRoot Root, string SceneName, List<float> ListYaw = null)
        {
            if (Root == null)
            {
                return Array.Empty<BoundingBox>();
            }

            List<BoundingBox> ListBounds = new List<BoundingBox>();
            foreach (Scene ActiveScene in Root.LogicalScenes)
            {
                if (ActiveScene == Root.DefaultScene || ActiveScene.Name != SceneName)
                {
                    continue;
                }

                foreach (Node Shape in Node.Flatten(ActiveScene))
                {
                    if (Shape.Mesh == null)
                    {
                        continue;
                    }

                    System.Numerics.Matrix4x4 World = Shape.WorldMatrix;
                    float Yaw = 0f;
                    if (ListYaw != null)
                    {
                        Yaw = MathF.Atan2(World.M13, World.M11);
                        // Fit the box in its own axes, then reapply the yaw when placing it.
                        World *= System.Numerics.Matrix4x4.CreateRotationY(Yaw);
                    }

                    List<Vector3> ListPoints = new List<Vector3>();
                    foreach (MeshPrimitive Primitive in Shape.Mesh.Primitives)
                    {
                        Accessor Positions = Primitive.GetVertexAccessor("POSITION");
                        if (Positions == null)
                        {
                            continue;
                        }

                        foreach (System.Numerics.Vector3 Vertex in Positions.AsVector3Array())
                        {
                            System.Numerics.Vector3 Point = System.Numerics.Vector3.Transform(Vertex, World);
                            ListPoints.Add(new Vector3(Point.X, Point.Y, Point.Z));
                        }
                    }
                    if (ListPoints.Count > 0)
                    {
                        ListBounds.Add(BoundingBox.CreateFromPoints(ListPoints));
                        if (ListYaw != null)
                        {
                            ListYaw.Add(Yaw);
                        }
                    }
                }
            }
            return ListBounds.ToArray();
        }

        static SurfaceItem Opening(SurfaceUse Use, string Name, int Price, string Description, Vector3 Swatch, string File, float Span, float Rise, Vector3 Shift)
        {
            SurfacePage Page;
            if (Use == SurfaceUse.Window)
            {
                Page = SurfacePage.Windows;
            }
            else
            {
                Page = SurfacePage.Doors;
            }
            SurfaceItem Card = Item(Page, Use, Name, Price, Description, Swatch, 1f);
            Card.Model = BuildingModels + File;
            Card.Span = Span;
            Card.Rise = Rise;
            Card.ModelShift = Shift;
            return Card;
        }
    }
}
