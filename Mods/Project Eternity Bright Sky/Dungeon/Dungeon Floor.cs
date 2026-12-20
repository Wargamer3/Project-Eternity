using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor built from the game's map parts: the placed models, the collision and the points that matter (where the player arrives,
    /// the gate out, where monsters can stand). A random floor lays its parts on a grid; a fixed map, such as Dran's, places each part where its cfg says.
    /// A random floor's back floor lays its own grid out from the same cfg, lit by its URA_ lines, with no gate: the tram at its way back
    /// (part 40, whose objects the script moves) is the only way out.
    /// </summary>
    public class DungeonFloor
    {
        /// <summary>
        /// Cells farther than this from the camera's target are not drawn; the floor's fog hides them.
        /// </summary>
        public const float DrawDistance = 720f;

        /// <summary>
        /// The gate's marker (out_2) of the stair-up part, which faces south: PT_MARKER gives it a radius of 20 in the dungeons Bright Sky has.
        /// </summary>
        public const float GateMarkerRadius = 20f;

        /// <summary>
        /// Treasure boxes keep 20 from one another and monsters 20 from boxes (CheckTreasureBox).
        /// </summary>
        public const float BoxSpacing = 20f;

        /// <summary>
        /// SearchiDoPutArea takes at most 196 rectangles from the floor's cells, in row order.
        /// </summary>
        private const int MaximumPutRectCount = 196;

        /// <summary>
        /// ReservNPC_Draw keeps 16 places a map character.
        /// </summary>
        private const int MaximumMapNpcDraws = 16;
        private const int MaximumMonsterPlacementAttempts = 65000;
        private const float MonsterSpacing = 25f;
        private const float MonsterCrowdDistance = 480f;
        private const int MonsterCrowdCount = 3;

        /// <summary>
        /// A fixed map is built around the world's origin, so its collision grid starts half the grid's width lower.
        /// </summary>
        private const float FixedMapGridOrigin = -DungeonFloorLayout.GridSize * DungeonFloorLayout.CellSize / 2f;

        /// <summary>
        /// A town map reaches further than a dungeon's (s32's way to Muska Racka at z 1700): its collision grid is 32 cells of 160 a side.
        /// </summary>
        private const int TownGridSize = 32;
        private const float TownGridOrigin = -TownGridSize * DungeonFloorLayout.CellSize / 2f;

        /// <summary>
        /// DrawWater looks for water over the first 16 rows and columns only, with the grid's 20 cells a row.
        /// </summary>
        private const int WaterGridSize = 16;

        /// <summary>
        /// The layout of a random floor, or null on a fixed map.
        /// </summary>
        public readonly DungeonFloorLayout Layout;
        public readonly DungeonPartSet PartSet;

        /// <summary>
        /// The map pack the floor's models come from.
        /// </summary>
        public readonly string PartPackPath;
        public readonly DungeonCollision Collision;

        /// <summary>
        /// The meshes only the camera meets (each part's PT_CAM mesh), which keep it on the near side of the walls: plain walls without ground,
        /// a few units inside the walls characters meet.
        /// </summary>
        public readonly DungeonCollision CameraCollision;
        public readonly List<PlacedPartModel> ListPlacedModel;

        /// <summary>
        /// _DRAW_EDIT_WATER (suppress_water): the georama's water cells, ripples and river sound are not drawn nor heard.
        /// </summary>
        public bool IsEditWaterHidden;

        /// <summary>
        /// The map's BG_MODEL models (the Moon Sea's sky, stars and land), drawn around the camera before the parts, and the scenery models
        /// buildDummyModel laid on a random floor (DUMMY_MODEL), shown within one cell plus VIEWLEVEL cells of the view.
        /// </summary>
        public readonly List<CharacterModel> ListBackgroundModel;
        private readonly List<PlacedPartModel> ListDummyModel;
        public readonly List<DungeonFloorPiece> ListPiece;
        public readonly List<string> ListMissingModelPath;

        /// <summary>
        /// The floor's fires, in the order the game goes through them.
        /// </summary>
        public readonly List<DungeonFirePoint> ListFire;

        /// <summary>
        /// Where the game hears each cell's water: the cell itself at the water's height, not turned. A fixed map has none (DrawWater only runs
        /// on random floors).
        /// </summary>
        public readonly List<Vector3> ListWaterPosition;

        /// <summary>
        /// The water of each cell of ListWaterPosition, in the same order: its rectangle around that cell's centre.
        /// </summary>
        public readonly List<DungeonWaterArea> ListWaterArea;

        /// <summary>
        /// The rectangles of the dungeon's box areas laid on the floor's cells, turned and moved into the world, where SearchiDoPutArea
        /// puts boxes and monsters. Empty on a fixed map.
        /// </summary>
        public readonly List<BoundingBox> ListPutRect;

        /// <summary>
        /// On a floor with a room gate, the box rectangles of the room its key goes in (SearchiDoPutArea over the room's cells); empty
        /// otherwise. A key room without any loses its gate as the floor is built.
        /// </summary>
        public readonly List<BoundingBox> ListRoomKeyRect;

        /// <summary>
        /// The switchable objects of a fixed map's parts (_SET_DRAW_FLAG), their collision cut out of the parts' meshes, and those switched off.
        /// </summary>
        public readonly List<DungeonSwitchCollision> ListSwitchCollision;
        public readonly List<string> ListHiddenObjectName;

        /// <summary>
        /// The event places (SetupEvent), each where its frame of the part's collision mesh stands on the floor: every part's on a fixed map,
        /// the room gate's, the character parts' and the back floor entrance's on a random floor (the stair-up part's gate is the screen's own).
        /// </summary>
        public readonly List<DungeonMapMarker> ListMarker;

        /// <summary>
        /// The map's own characters where the floor draws them (ReservNPC_Draw), as many as 16 of a number on a random floor.
        /// </summary>
        public readonly List<DungeonMapNpc> ListMapNpc;

        /// <summary>
        /// A town scene map's sky (its cfg's SKY lines), null for a dungeon floor or a map without one.
        /// </summary>
        public readonly DungeonSky Sky;

        /// <summary>
        /// A town scene map's placed sounds and fires that sound, from its scene.scn; none on a dungeon floor.
        /// </summary>
        public readonly DungeonTownSoundSources TownSounds;

        /// <summary>
        /// A town scene map's rippling water (its cfg's WATER_SURFACE lines that follow the camera); none on a dungeon floor.
        /// </summary>
        public readonly List<DungeonWaterSurface> ListWaterSurface;

        /// <summary>
        /// A town scene map's object timers (kind 9 of its scene.scn), each with the placed model of its part: the frame shows from its start
        /// hour to its end hour.
        /// </summary>
        private readonly List<DungeonSceneFunction> ListObjectTimer;
        private readonly List<PlacedPartModel> ListObjectTimerModel;

        /// <summary>
        /// A town scene map's part fires, put in ListFire after its own fires while they burn.
        /// </summary>
        public readonly List<DungeonTownFire> ListTownFire;
        private int FixedFireCount;

        /// <summary>
        /// A town's georama (a walkable scene map with a GeoramaTown), null elsewhere; what each of its 128 slots put on the floor; its
        /// building grids' ground, drawn and walked on; and the scene's models and part records, which its parts are placed from.
        /// </summary>
        public readonly GeoramaGround Georama;
        private readonly GeoramaPartView[] ArrayGeoramaView;
        private readonly List<GeoramaBaseGround> ListBaseGround;
        private readonly List<CollisionTriangle> ListGridTriangle;

        /// <summary>
        /// A town's house doors to their interiors, or an interior's doors out (GeoramaDoor).
        /// </summary>
        public readonly List<GeoramaDoor> ListDoor;

        /// <summary>
        /// The event points of a town map's parts (kind 18 functions), whose programs run while the player stands in them.
        /// </summary>
        public readonly List<DungeonEventPoint> ListEventPoint;

        /// <summary>
        /// The map's flags set (EdSetMapFlag) while it shows: the fires whose completion flag is one of them go out (s30's during Dran's
        /// landing). The save keeps none of them: the scenes that set one clear it again.
        /// </summary>
        public readonly HashSet<int> SetMapFlag;

        /// <summary>
        /// The model of each GROUND line of a town map, in the cfg's order (null where it has none): the fixed parts _HOBJ_FIXPARTS takes
        /// whole by number.
        /// </summary>
        public readonly List<PlacedPartModel> ListGroundModel;

        /// <summary>
        /// A walkable map's fixed objects by their cfg index (GROUND, BUILD and WATER lines, _HOBJ_FIXPARTS's numbers): the model of a ground or
        /// building, or the water model and its ripples of a WATER object; null where none.
        /// </summary>
        public readonly List<PlacedPartModel> ListFixedModel;
        public readonly List<PlacedPartModel> ListFixedWaterModel;
        public readonly List<PlacedPartModel> ListFixedRippleModel;

        /// <summary>
        /// The frames a fixed map's PT_ROT and PT_SCALE animate, by placed model and frame, and their playing animations (FrameObjAnim).
        /// </summary>
        private readonly List<PlacedPartModel> ListFrameAnimationModel;
        private readonly List<string> ListFrameAnimationName;
        private readonly List<DungeonObjectAnimation> ListFrameAnimationPlayer;
        private static readonly Random FrameAnimationRandom = new Random();

        /// <summary>
        /// The doors of the map's GROUND parts, which stay when a town's doors are made again.
        /// </summary>
        private readonly List<GeoramaDoor> ListGroundDoor;

        /// <summary>
        /// An interior's camera (its CAMERA record, SetCameraPos): the eye stands at the record's own matrix and looks at the player.
        /// </summary>
        public bool HasFixedCamera;
        public Vector3 FixedCameraEye;
        private readonly List<string> ListSceneModelPath;
        public readonly List<DungeonSceneFunction> ListSceneFunction;

        private readonly Dictionary<string, Animated3DModel> DicModelByPath;
        private readonly DungeonMapTextures MapTextures;
        private readonly List<string> ListSwitchObjectName;

        /// <summary>
        /// On a random floor of a dungeon whose floor start moves objects of its stairs (DungeonFloorSetup.ListStairObjectName, the Shipwreck's
        /// cranes): the stair parts' objects can be moved too.
        /// </summary>
        private bool HasStairObjects;

        /// <summary>
        /// Every frame of the collision meshes of the parts whose event places are placed, and of the stairs whose objects move, where the floor
        /// puts it, by name (the first of a name kept), so _GET_OBJHDL finds frames no model holds, such as in_2, which the crane ride takes
        /// for its world coord.
        /// </summary>
        private readonly Dictionary<string, Matrix> DicFrameWorld;

        /// <summary>
        /// The switchable objects whose node asks to start hidden (the 'v' code after "__", as the forest's boat d02mob__v).
        /// </summary>
        private readonly List<string> ListStartHiddenObjectName;

        /// <summary>
        /// On a fixed map: the start marker's place and turn, a node of a part model or else a frame of a part's collision mesh (such as in_2).
        /// </summary>
        private Vector3 FixedStartPosition;
        private float FixedStartTurn;

        /// <summary>
        /// On a random floor: where the player arrives in the stair-down part and where the gate's marker sits in the stair-up part, both
        /// from the part's centre before its turn (the dungeon's own, see DungeonFloorSetup).
        /// </summary>
        private readonly Vector3 ArrivalOffset;
        private readonly Vector3 GateOffset;

        /// <summary>
        /// A random floor has a gate out; a fixed map ends some other way, such as Dran's defeat.
        /// </summary>
        public bool HasGate
        {
            get
            {
                return Layout != null && !Layout.IsBackFloor;
            }
        }

        public bool IsBackFloor
        {
            get
            {
                return Layout != null && Layout.IsBackFloor;
            }
        }

        /// <summary>
        /// A random floor, counted from 1, built from the map its dungeon gives it for a party of PartySize members. Its part models come from DicModelByPath, which the screen
        /// keeps for every floor and frees when it unloads; MapTextures, kept with them, runs the texture scrolls of each part model the floor loads.
        /// </summary>
        public DungeonFloor(GraphicsDevice g, ContentManager Content, DungeonFloorSetup Setup, int FloorNumber, DungeonDefinition Dungeon, int Seed,
            int PartySize, Dictionary<string, Animated3DModel> DicModelByPath, DungeonMapTextures MapTextures)
            : this(g, Content, Setup, FloorNumber, Dungeon, CreateLayout(Setup, FloorNumber, Seed, PartySize), DicModelByPath, MapTextures)
        {
        }

        /// <summary>
        /// The back floor of FrontFloor, a random floor counted from 1 (BtCleatRandomMap's UraDungeonMap), built on from its generator.
        /// </summary>
        public DungeonFloor(GraphicsDevice g, ContentManager Content, DungeonFloorSetup Setup, int FloorNumber, DungeonDefinition Dungeon, DungeonFloor FrontFloor,
            Dictionary<string, Animated3DModel> DicModelByPath, DungeonMapTextures MapTextures)
            : this(g, Content, Setup, FloorNumber, Dungeon, new DungeonFloorLayout(FrontFloor.Layout), DicModelByPath, MapTextures)
        {
        }

        private DungeonFloor(GraphicsDevice g, ContentManager Content, DungeonFloorSetup Setup, int FloorNumber, DungeonDefinition Dungeon,
            DungeonFloorLayout NewLayout, Dictionary<string, Animated3DModel> DicModelByPath, DungeonMapTextures MapTextures)
        {
            DungeonRandomMap FloorMap = Setup.GetRandomMap(FloorNumber);
            HasStairObjects = Setup.ListStairObjectName.Count > 0;
            DicFrameWorld = new Dictionary<string, Matrix>();
            Layout = NewLayout;
            PartSet = new DungeonPartSet(BrightSkyContent.DataPath + FloorMap.PartConfigPath, Layout.IsBackFloor);
            PartPackPath = FloorMap.PartPackPath;
            ArrivalOffset = Setup.ArrivalOffset;
            GateOffset = Setup.GateMarkerOffset;
            ListSwitchCollision = new List<DungeonSwitchCollision>();
            ListHiddenObjectName = new List<string>();
            ListStartHiddenObjectName = new List<string>();
            ListSwitchObjectName = new List<string>();
            Collision = new DungeonCollision();
            CameraCollision = new DungeonCollision();
            ListPlacedModel = new List<PlacedPartModel>();
            ListBackgroundModel = new List<CharacterModel>();
            ListDummyModel = new List<PlacedPartModel>();
            ListPiece = new List<DungeonFloorPiece>();
            ListMissingModelPath = new List<string>();
            ListFire = new List<DungeonFirePoint>();
            ListWaterPosition = new List<Vector3>();
            ListWaterArea = new List<DungeonWaterArea>();
            ListPutRect = new List<BoundingBox>();
            ListRoomKeyRect = new List<BoundingBox>();
            this.DicModelByPath = DicModelByPath;
            this.MapTextures = MapTextures;
            FixedStartPosition = Vector3.Zero;
            FixedStartTurn = 0f;
            ListMarker = new List<DungeonMapMarker>();
            ListMapNpc = new List<DungeonMapNpc>();
            Sky = null;
            TownSounds = new DungeonTownSoundSources();
            ListWaterSurface = new List<DungeonWaterSurface>();
            ListObjectTimer = new List<DungeonSceneFunction>();
            ListObjectTimerModel = new List<PlacedPartModel>();
            ListTownFire = new List<DungeonTownFire>();
            Georama = null;
            ArrayGeoramaView = new GeoramaPartView[0];
            ListBaseGround = new List<GeoramaBaseGround>();
            ListGridTriangle = new List<CollisionTriangle>();
            ListDoor = new List<GeoramaDoor>();
            ListGroundDoor = new List<GeoramaDoor>();
            ListEventPoint = new List<DungeonEventPoint>();
            SetMapFlag = new HashSet<int>();
            ListGroundModel = new List<PlacedPartModel>();
            ListFixedModel = new List<PlacedPartModel>();
            ListFixedWaterModel = new List<PlacedPartModel>();
            ListFixedRippleModel = new List<PlacedPartModel>();
            ListFrameAnimationModel = new List<PlacedPartModel>();
            ListFrameAnimationName = new List<string>();
            ListFrameAnimationPlayer = new List<DungeonObjectAnimation>();
            HasFixedCamera = false;
            FixedCameraEye = Vector3.Zero;
            ListSceneModelPath = new List<string>();
            ListSceneFunction = new List<DungeonSceneFunction>();

            if (Layout.HasRoomGate)
            {
                DungeonRoom KeyRoom = Layout.ListRoom[Layout.RoomKeyRoomIndex];
                AddPutRects(Dungeon, KeyRoom.X, KeyRoom.Y, KeyRoom.Width, KeyRoom.Height, ListRoomKeyRect);
                if (ListRoomKeyRect.Count == 0)
                {
                    Layout.RemoveRoomGate();
                }
                else
                {
                    ListSwitchObjectName.AddRange(Setup.ListRoomGateObjectName);
                }
            }

            if (Layout.ListCharacterPartCell.Count > 0)
            {
                ListSwitchObjectName.AddRange(Setup.ListCharacterPartObjectName);
            }

            if (Layout.GetBackFloorEntranceIndex() >= 0)
            {
                ListSwitchObjectName.AddRange(Setup.ListBackFloorEntranceObjectName);
            }

            ListSwitchObjectName.AddRange(Setup.ListStairObjectName);

            for (int Row = 0; Row < DungeonFloorLayout.GridSize; ++Row)
            {
                for (int Column = 0; Column < DungeonFloorLayout.GridSize; ++Column)
                {
                    DungeonCell ActiveCell = Layout.GetCell(Column, Row);
                    if (ActiveCell.PartNumber == DungeonCell.NoPart)
                    {
                        continue;
                    }

                    PlacePart(g, Content, Column, Row, ActiveCell);
                    AddFires(ActiveCell.PartNumber, DungeonFloorLayout.GetCellCenter(Column, Row), ActiveCell.Direction);
                }
            }

            for (int Row = 0; Row < WaterGridSize; ++Row)
            {
                for (int Column = 0; Column < WaterGridSize; ++Column)
                {
                    DungeonCell ActiveCell = Layout.GetCell(Column, Row);
                    if (ActiveCell.PartNumber != DungeonCell.NoPart && PartSet.ListPartHasWater[ActiveCell.PartNumber])
                    {
                        ListWaterPosition.Add(DungeonFloorLayout.GetCellCenter(Column, Row) + new Vector3(0f, PartSet.ListPartWaterHeight[ActiveCell.PartNumber], 0f));
                        ListWaterArea.Add(PartSet.ListPartWater[ActiveCell.PartNumber]);
                    }
                }
            }

            AddPutRects(Dungeon, 0, 0, DungeonFloorLayout.GridSize, DungeonFloorLayout.GridSize, ListPutRect);
            HideDrawFlagObjects();
            LoadBackgroundModels(g, Content);
            for (int D = 0; D < Layout.ListDummyPosition.Count; ++D)
            {
                int Kind = Layout.ListDummyKind[D];
                if (Kind >= PartSet.ListDummyModelName.Count)
                {
                    continue;
                }

                ModelRoot DummyRoot;
                string DummyPath = BrightSkyContent.GetPackedModelPath(PartPackPath, PartSet.ListDummyModelName[Kind]);
                Animated3DModel DummyModel = GetModel(g, Content, DummyPath, out DummyRoot);
                if (DummyModel != null)
                {
                    Vector3 Place = Layout.ListDummyPosition[D];
                    ListDummyModel.Add(new PlacedPartModel(DummyModel, Matrix.CreateTranslation(Place), Place));
                }
            }
        }

        /// <summary>
        /// TEIGI_BG_MODEL: the map pack's background models, unlit; a missing one is reported.
        /// </summary>
        private void LoadBackgroundModels(GraphicsDevice g, ContentManager Content)
        {
            foreach (string ModelName in PartSet.ListBackgroundModelName)
            {
                string ModelPath = BrightSkyContent.GetPackedModelPath(PartPackPath, ModelName);
                if (!File.Exists(ModelPath))
                {
                    ListMissingModelPath.Add(ModelPath);
                    continue;
                }

                CharacterModel BackgroundModel = new CharacterModel(g, Content, ModelPath);
                BackgroundModel.SetUnlit();
                ListBackgroundModel.Add(BackgroundModel);
            }
        }

        /// <summary>
        /// DrawBGModel: each background model at the camera's x and z, y 0, without fog, before the map; the depth is cleared after them so the
        /// map draws over.
        /// </summary>
        public void DrawBackground(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 CameraPosition)
        {
            if (ListBackgroundModel.Count == 0)
            {
                return;
            }

            bool WasFogEnabled = ModelEffect.FogEnabled;
            ModelEffect.FogEnabled = false;
            Matrix World = Matrix.CreateTranslation(CameraPosition.X, 0f, CameraPosition.Z);
            foreach (CharacterModel BackgroundModel in ListBackgroundModel)
            {
                BackgroundModel.Draw(g, gameTime, ModelEffect, View, Projection, World, 1f);
            }

            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.DepthStencilState = DepthStencilState.Default;
            g.BlendState = BlendState.AlphaBlend;
            ModelEffect.FogEnabled = WasFogEnabled;
        }

        /// <summary>
        /// A random floor's layout, with its character parts (drawn from its generator right after its build).
        /// </summary>
        private static DungeonFloorLayout CreateLayout(DungeonFloorSetup Setup, int FloorNumber, int Seed, int PartySize)
        {
            DungeonFloorLayout NewLayout = new DungeonFloorLayout(Seed, Setup.HasDummyModels);
            if (Setup.HasCharacterParts)
            {
                NewLayout.SetCharacterParts(FloorNumber, PartySize, Setup.GetLimitZone(FloorNumber), Setup.FirstXiaoPassageFloor, Setup.ListCharacterPartRule);
            }

            return NewLayout;
        }

        /// <summary>
        /// The objects the PT_DRAW_FLAG lines of the switchable parts laid down switch off, such as the tram's light_on.
        /// </summary>
        private void HideDrawFlagObjects()
        {
            for (int C = 0; C < Layout.ArrayCell.Length; ++C)
            {
                int PartNumber = Layout.ArrayCell[C].PartNumber;
                if (PartNumber < 0 || PartNumber >= PartSet.ListPartHiddenObjectName.Count || !HasMovingObjects(PartNumber))
                {
                    continue;
                }

                foreach (string HiddenObjectName in PartSet.ListPartHiddenObjectName[PartNumber])
                {
                    if (ListSwitchObjectName.Contains(HiddenObjectName))
                    {
                        SetObjectShown(HiddenObjectName, false);
                    }
                }
            }

            foreach (string HiddenObjectName in ListStartHiddenObjectName)
            {
                SetObjectShown(HiddenObjectName, false);
            }
        }

        /// <summary>
        /// Whether a part's objects can be switched and moved by the script and its markers placed: every part's on a fixed map, the room
        /// gate's, the character parts' and the way to the back floor's on a random floor.
        /// </summary>
        private bool HasSwitchObjects(int PartNumber)
        {
            if (Layout == null || PartNumber == DungeonPartNumbers.BackFloorEntranceNorth)
            {
                return true;
            }

            if (PartNumber >= DungeonPartNumbers.XiaoDoorNorth && PartNumber <= DungeonPartNumbers.OsmondPassage)
            {
                return true;
            }

            return PartNumber >= DungeonPartNumbers.RoomGateNorth && PartNumber <= DungeonPartNumbers.RoomGateWest;
        }

        /// <summary>
        /// Whether a part's objects can be switched and moved by the script: those whose event places are placed, and the stairs' when the
        /// dungeon moves objects of its stairs (their gate and arrival stay the screen's own).
        /// </summary>
        private bool HasMovingObjects(int PartNumber)
        {
            if (HasSwitchObjects(PartNumber))
            {
                return true;
            }

            return HasStairObjects && (PartNumber == DungeonPartNumbers.StairDown || PartNumber == DungeonPartNumbers.StairUp);
        }

        /// <summary>
        /// A fixed map, as BtCleatFreeMap draws it: every part of the cfg at its own offset, facing its own turn, then the floor pieces its
        /// DRANS_PARTS lines name, each a character pack of the map's pack placed at the origin. The player arrives at the node StartMarkerName.
        /// The objects of ListSwitchObjectName, nodes of the parts' models and objects of their collision meshes (named without the
        /// exporter's "__" suffix), can be switched off and on again (SetObjectShown); they all stand at first.
        /// Characters collide with the game's own meshes: each part's PT_COLS mesh where its first model stands, and each piece's DRANS_COLS mesh.
        /// The parts' PT_MARKER and PT_HIT_MARKER frames, found in those meshes, are the floor's event places (ListMarker); the start marker may
        /// be one of those frames too.
        /// The camera meets each part's PT_CAM mesh, placed the same way; the pieces have none.
        /// The drawn models do not cover the same ground: on Dran's floor d01g02 draws the walkways between the pieces, and d01g01_a holds them.
        /// The part models come from DicModelByPath and the pieces' from DicPieceModelByPath, which the screen keeps and frees when it unloads;
        /// MapTextures runs the texture scrolls of the part models.
        /// </summary>
        public DungeonFloor(GraphicsDevice g, ContentManager Content, string PartPackPath, string PartConfigPath, string StartMarkerName,
            List<string> ListSwitchObjectName, Dictionary<string, Animated3DModel> DicModelByPath, Dictionary<string, CharacterModel> DicPieceModelByPath,
            DungeonMapTextures MapTextures)
        {
            Layout = null;
            HasStairObjects = false;
            DicFrameWorld = new Dictionary<string, Matrix>();
            PartSet = new DungeonPartSet(BrightSkyContent.DataPath + PartConfigPath);
            this.PartPackPath = PartPackPath;
            this.ListSwitchObjectName = ListSwitchObjectName;
            ArrivalOffset = Vector3.Zero;
            GateOffset = Vector3.Zero;
            ListSwitchCollision = new List<DungeonSwitchCollision>();
            ListHiddenObjectName = new List<string>();
            ListStartHiddenObjectName = new List<string>();
            Collision = new DungeonCollision(FixedMapGridOrigin, FixedMapGridOrigin);
            CameraCollision = new DungeonCollision(FixedMapGridOrigin, FixedMapGridOrigin);
            ListPlacedModel = new List<PlacedPartModel>();
            ListBackgroundModel = new List<CharacterModel>();
            ListDummyModel = new List<PlacedPartModel>();
            ListPiece = new List<DungeonFloorPiece>();
            ListMissingModelPath = new List<string>();
            ListFire = new List<DungeonFirePoint>();
            ListWaterPosition = new List<Vector3>();
            ListWaterArea = new List<DungeonWaterArea>();
            ListPutRect = new List<BoundingBox>();
            ListRoomKeyRect = new List<BoundingBox>();
            this.DicModelByPath = DicModelByPath;
            this.MapTextures = MapTextures;
            FixedStartPosition = Vector3.Zero;
            FixedStartTurn = 0f;
            ListMarker = new List<DungeonMapMarker>();
            ListMapNpc = new List<DungeonMapNpc>();
            Sky = null;
            TownSounds = new DungeonTownSoundSources();
            ListWaterSurface = new List<DungeonWaterSurface>();
            ListObjectTimer = new List<DungeonSceneFunction>();
            ListObjectTimerModel = new List<PlacedPartModel>();
            ListTownFire = new List<DungeonTownFire>();
            Georama = null;
            ArrayGeoramaView = new GeoramaPartView[0];
            ListBaseGround = new List<GeoramaBaseGround>();
            ListGridTriangle = new List<CollisionTriangle>();
            ListDoor = new List<GeoramaDoor>();
            ListGroundDoor = new List<GeoramaDoor>();
            ListEventPoint = new List<DungeonEventPoint>();
            SetMapFlag = new HashSet<int>();
            ListGroundModel = new List<PlacedPartModel>();
            ListFixedModel = new List<PlacedPartModel>();
            ListFixedWaterModel = new List<PlacedPartModel>();
            ListFixedRippleModel = new List<PlacedPartModel>();
            ListFrameAnimationModel = new List<PlacedPartModel>();
            ListFrameAnimationName = new List<string>();
            ListFrameAnimationPlayer = new List<DungeonObjectAnimation>();
            HasFixedCamera = false;
            FixedCameraEye = Vector3.Zero;
            ListSceneModelPath = new List<string>();
            ListSceneFunction = new List<DungeonSceneFunction>();

            // DrawMapFreeStyle: every part at the origin, unturned, so each map character stands at its own place.
            foreach (DungeonPartNpc ActiveNpc in PartSet.ListNpc)
            {
                if (ActiveNpc.PartNumber < PartSet.ListPart.Count)
                {
                    ListMapNpc.Add(new DungeonMapNpc(ActiveNpc, ActiveNpc.Position, ActiveNpc.Rotation.Y));
                }
            }

            for (int PartNumber = 0; PartNumber < PartSet.ListPart.Count; ++PartNumber)
            {
                List<DungeonPartModel> ListPartModel = PartSet.ListPart[PartNumber];
                if (ListPartModel.Count > 0)
                {
                    AddPartCollision(PartPackPath, PartNumber, ListPartModel[0].Offset, ListPartModel[0].GetQuarterTurns(0));
                    AddPartFrames(PartPackPath, PartNumber, ListPartModel[0].Offset, ListPartModel[0].GetQuarterTurns(0), StartMarkerName);
                    AddPartCamera(PartPackPath, PartNumber, ListPartModel[0].Offset, ListPartModel[0].GetQuarterTurns(0));
                    AddFires(PartNumber, ListPartModel[0].Offset, ListPartModel[0].GetQuarterTurns(0));
                }

                foreach (DungeonPartModel ActivePartModel in ListPartModel)
                {
                    string ModelPath = BrightSkyContent.GetPackedModelPath(PartPackPath, ActivePartModel.ModelName);
                    ModelRoot PartRoot;
                    Animated3DModel PartModel = GetModel(g, Content, ModelPath, out PartRoot);
                    if (PartModel == null)
                    {
                        continue;
                    }

                    // A model loaded on an earlier visit to the map is read again only for its nodes.
                    if (PartRoot == null)
                    {
                        PartRoot = ModelRoot.Load(ModelPath);
                    }

                    Matrix World = GetPartRotation(ActivePartModel.GetQuarterTurns(0)) * Matrix.CreateTranslation(ActivePartModel.Offset);
                    PlacedPartModel NewPlacedModel = new PlacedPartModel(PartModel, World, ActivePartModel.Offset);
                    List<string> ListAnimatedFrameName = DungeonFrameAnimation.GetFrameNames(PartSet.ListFrameAnimation, PartNumber);
                    foreach (Node ActiveNode in PartRoot.LogicalNodes)
                    {
                        string ObjectName = DungeonCollisionMesh.GetBaseName(ActiveNode.Name);
                        if (ListSwitchObjectName.Contains(ObjectName) || ListAnimatedFrameName.Contains(ObjectName))
                        {
                            NewPlacedModel.AddSwitchNode(ObjectName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                        }
                    }

                    // InitObjAnime on the part's model: each animation whose frame the model holds plays on it.
                    foreach (DungeonFrameAnimation ActiveAnimation in PartSet.ListFrameAnimation)
                    {
                        if (ActiveAnimation.PartNumber == PartNumber && NewPlacedModel.HasSwitchObject(ActiveAnimation.FrameName))
                        {
                            ListFrameAnimationModel.Add(NewPlacedModel);
                            ListFrameAnimationName.Add(ActiveAnimation.FrameName);
                            ListFrameAnimationPlayer.Add(ActiveAnimation.CreatePlayer());
                        }
                    }

                    ListPlacedModel.Add(NewPlacedModel);

                    Vector3 MarkerPosition;
                    if (GetNodePosition(PartRoot, StartMarkerName, out MarkerPosition))
                    {
                        FixedStartPosition = Vector3.Transform(MarkerPosition, World);
                    }
                }
            }

            for (int P = 0; P < PartSet.ListPieceModelName.Count && P < PartSet.ListPieceCollisionName.Count && P < DungeonCollision.MaximumPieceCount; ++P)
            {
                string PieceName = PartSet.ListPieceModelName[P];
                string PieceModelPath = BrightSkyContent.GetPackedModelPath(PartPackPath, PieceName + "/" + Path.GetFileNameWithoutExtension(PieceName) + ".mds");
                string PieceCollisionPath = BrightSkyContent.GetCollisionMeshPath(PartPackPath, PartSet.ListPieceCollisionName[P]);
                if (!CheckFile(PieceModelPath) || !CheckFile(PieceCollisionPath))
                {
                    continue;
                }

                int PieceNumber = P + 1;
                Collision.AddPiece(PieceNumber, PieceCollisionPath, Matrix.Identity);
                CharacterModel PieceModel;
                if (!DicPieceModelByPath.TryGetValue(PieceModelPath, out PieceModel))
                {
                    PieceModel = new CharacterModel(g, Content, PieceModelPath);
                    DicPieceModelByPath.Add(PieceModelPath, PieceModel);
                }

                ListPiece.Add(new DungeonFloorPiece(PieceNumber, PieceModel));
            }

            LoadBackgroundModels(g, Content);
        }

        /// <summary>
        /// A scene map (DungeonSceneMap): its mapinfo.cfg's lights, fog and background, and its scene.scn models where their own nodes put them,
        /// with no collision, no event places and no characters of its own; its scripts move everyone. The objects its scenes turn can be
        /// turned. The models come from DicModelByPath, kept by the screen.
        /// </summary>
        public DungeonFloor(GraphicsDevice g, ContentManager Content, DungeonSceneMap SceneMap, Dictionary<string, Animated3DModel> DicModelByPath,
            DungeonMapTextures MapTextures)
        {
            Layout = null;
            HasStairObjects = false;
            DicFrameWorld = new Dictionary<string, Matrix>();
            PartSet = new DungeonPartSet(BrightSkyContent.DataPath + SceneMap.ConfigPath);
            PartPackPath = SceneMap.Folder;
            ListSwitchObjectName = SceneMap.ListSwitchObjectName;
            ArrivalOffset = Vector3.Zero;
            GateOffset = Vector3.Zero;
            ListSwitchCollision = new List<DungeonSwitchCollision>();
            ListHiddenObjectName = new List<string>();
            ListStartHiddenObjectName = new List<string>();
            Collision = new DungeonCollision(TownGridOrigin, TownGridOrigin, DungeonFloorLayout.CellSize, TownGridSize, TownGridSize);
            CameraCollision = new DungeonCollision(TownGridOrigin, TownGridOrigin, DungeonFloorLayout.CellSize, TownGridSize, TownGridSize);
            ListPlacedModel = new List<PlacedPartModel>();
            ListBackgroundModel = new List<CharacterModel>();
            ListDummyModel = new List<PlacedPartModel>();
            ListPiece = new List<DungeonFloorPiece>();
            ListMissingModelPath = new List<string>();
            ListFire = new List<DungeonFirePoint>();
            ListWaterPosition = new List<Vector3>();
            ListWaterArea = new List<DungeonWaterArea>();
            ListPutRect = new List<BoundingBox>();
            ListRoomKeyRect = new List<BoundingBox>();
            this.DicModelByPath = DicModelByPath;
            this.MapTextures = MapTextures;
            FixedStartPosition = Vector3.Zero;
            FixedStartTurn = 0f;
            ListMarker = new List<DungeonMapMarker>();
            ListMapNpc = new List<DungeonMapNpc>();
            Sky = null;
            TownSounds = new DungeonTownSoundSources();
            ListWaterSurface = new List<DungeonWaterSurface>();
            ListObjectTimer = new List<DungeonSceneFunction>();
            ListObjectTimerModel = new List<PlacedPartModel>();
            ListTownFire = new List<DungeonTownFire>();
            Georama = null;
            ArrayGeoramaView = new GeoramaPartView[GeoramaGround.MaximumPlacedCount];
            ListBaseGround = new List<GeoramaBaseGround>();
            ListGridTriangle = new List<CollisionTriangle>();
            ListDoor = new List<GeoramaDoor>();
            ListGroundDoor = new List<GeoramaDoor>();
            ListEventPoint = new List<DungeonEventPoint>();
            SetMapFlag = new HashSet<int>();
            ListGroundModel = new List<PlacedPartModel>();
            ListFixedModel = new List<PlacedPartModel>();
            ListFixedWaterModel = new List<PlacedPartModel>();
            ListFixedRippleModel = new List<PlacedPartModel>();
            ListFrameAnimationModel = new List<PlacedPartModel>();
            ListFrameAnimationName = new List<string>();
            ListFrameAnimationPlayer = new List<DungeonObjectAnimation>();
            HasFixedCamera = false;
            FixedCameraEye = Vector3.Zero;
            if (DungeonSky.HasSky(PartSet))
            {
                Sky = new DungeonSky(g, Content, PartSet, ListMissingModelPath);
            }

            List<DungeonWaterSurfaceInfo> ListBuiltWater = PartSet.GetBuiltWaterSurfaces();
            for (int W = 0; W < ListBuiltWater.Count; ++W)
            {
                // A surface named after a part (Queens' rooftop pool and fountain) follows that part's first copy (SyncOwnedWater).
                DungeonWaterSurface NewWater = new DungeonWaterSurface(g, ListBuiltWater[W]);
                NewWater.SurfaceIndex = W;
                NewWater.HasOwner = ListBuiltWater[W].PartNumber != DungeonWaterSurfaceInfo.NoPart;
                NewWater.IsOwnerShown = false;
                NewWater.OwnerWorld = Matrix.Identity;
                ListWaterSurface.Add(NewWater);
            }

            ListSceneFunction = DungeonSceneFunction.ReadAll(BrightSkyContent.DataPath + SceneMap.ScenePackPath);
            ListSceneModelPath = SceneMap.GetModelPaths();
            if (ListSceneModelPath.Count == 0)
            {
                ListMissingModelPath.Add(BrightSkyContent.ModelsPath + SceneMap.Folder + "/" + SceneMap.ModelNamePrefix + "*" + BrightSkyContent.ModelExtension);
            }

            if (!SceneMap.IsWalkable)
            {
                // CEditGround::Load: the cfg's GROUND lines place the scene's parts by name, such as East Harbor's pier moved and turned a quarter
                // or the robot's inside 1000 below the cloud passage (s37, whose parts are not in GROUND order); a scene whose GROUND names are not
                // all its parts' gives its models the GROUND lines' places in their order.
                List<DungeonScenePart> ListSceneOnlyPart = DungeonScenePart.ReadAll(BrightSkyContent.DataPath + SceneMap.ScenePackPath);
                List<string> ListGroundModelPath = new List<string>();
                foreach (DungeonGroundPlace ActivePlace in PartSet.ListGround)
                {
                    DungeonScenePart PlacedPart = DungeonScenePart.Find(ListSceneOnlyPart, ActivePlace.Name);
                    string GroundModelPath = string.Empty;
                    if (PlacedPart != null)
                    {
                        GroundModelPath = DungeonSceneMap.FindModelPath(ListSceneModelPath, PlacedPart.ModelOffset);
                    }

                    if (GroundModelPath.Length == 0)
                    {
                        ListGroundModelPath.Clear();
                        break;
                    }

                    ListGroundModelPath.Add(GroundModelPath);
                }

                if (ListGroundModelPath.Count > 0)
                {
                    for (int G = 0; G < ListGroundModelPath.Count; ++G)
                    {
                        ListGroundModel.Add(AddSceneModel(g, Content, ListGroundModelPath[G], PartSet.ListGround[G].GetWorld(), new List<string>(),
                            new List<DungeonSceneFunction>()));
                    }
                }
                else
                {
                    for (int M = 0; M < ListSceneModelPath.Count; ++M)
                    {
                        Matrix SceneWorld = Matrix.Identity;
                        if (M < PartSet.ListGround.Count)
                        {
                            SceneWorld = PartSet.ListGround[M].GetWorld();
                        }

                        PlacedPartModel SceneModel = AddSceneModel(g, Content, ListSceneModelPath[M], SceneWorld, new List<string>(), new List<DungeonSceneFunction>());
                        if (M < PartSet.ListGround.Count)
                        {
                            ListGroundModel.Add(SceneModel);
                        }
                    }
                }

                FixedFireCount = ListFire.Count;
                return;
            }

            // CEditGround::Load: the GROUND and BUILD lines place their scene parts by name, each with its collision; the plots' parts are
            // the georama's.
            List<DungeonScenePart> ListScenePart = DungeonScenePart.ReadAll(BrightSkyContent.DataPath + SceneMap.ScenePackPath);
            for (int F = 0; F < PartSet.ListFixedPlace.Count; ++F)
            {
                DungeonGroundPlace ActivePlace = PartSet.ListFixedPlace[F];
                bool IsWater = PartSet.ListFixedKind[F] == DungeonPartSet.FixedWaterKind;
                DungeonScenePart PlacedPart = DungeonScenePart.Find(ListScenePart, ActivePlace.Name);
                ListFixedModel.Add(null);
                ListFixedWaterModel.Add(null);
                ListFixedRippleModel.Add(null);
                if (PlacedPart == null)
                {
                    ListMissingModelPath.Add(BrightSkyContent.DataPath + SceneMap.ScenePackPath + " " + ActivePlace.Name);
                    if (PartSet.ListFixedKind[F] == DungeonPartSet.FixedGroundKind)
                    {
                        ListGroundModel.Add(null);
                    }

                    continue;
                }

                if (IsWater)
                {
                    // A WATER object has no collision; DrawWater draws its model and DrawRipple its extra chunk, whatever _DRAW_EDIT_WATER says.
                    ListFixedWaterModel[F] = GetWaterModel(g, Content, PlacedPart.ModelOffset, ActivePlace.GetWorld());
                    if (PlacedPart.ExtraOffset != DungeonScenePart.NoExtra)
                    {
                        ListFixedRippleModel[F] = GetWaterModel(g, Content, PlacedPart.ExtraOffset, ActivePlace.GetWorld());
                    }

                    continue;
                }

                PlacedPartModel GroundModel = AddScenePart(g, Content, PlacedPart, ActivePlace.GetWorld(), new List<string>(), new GeoramaPartView(null));
                ListFixedModel[F] = GroundModel;
                if (PartSet.ListFixedKind[F] == DungeonPartSet.FixedGroundKind)
                {
                    ListGroundModel.Add(GroundModel);
                }

                DungeonEventPoint.AddEventPoints(ListEventPoint, ListSceneFunction, PlacedPart.Name, ActivePlace.GetWorld());
            }

            if (SceneMap.IsInterior)
            {
                // EditInInit's LoadData: the interior's one part where it stands, its doors out and its camera; no fog (MGSetFogParm(10000,
                // 50000)), the cfg's FOG being read only.
                PartSet.HasFog = false;
                foreach (DungeonScenePart ActivePart in ListScenePart)
                {
                    AddScenePart(g, Content, ActivePart, Matrix.Identity, new List<string>(), new GeoramaPartView(null));
                    GeoramaDoor.AddDoors(ListDoor, ListSceneFunction, ActivePart.Name, Matrix.Identity, 0f, SceneMap.InteriorName, -1);
                    DungeonEventPoint.AddEventPoints(ListEventPoint, ListSceneFunction, ActivePart.Name, Matrix.Identity);
                }

                foreach (DungeonSceneFunction ActiveFunction in ListSceneFunction)
                {
                    if (ActiveFunction.Kind == DungeonSceneFunction.CameraKind && !HasFixedCamera)
                    {
                        HasFixedCamera = true;
                        FixedCameraEye = ActiveFunction.Transform.Translation;
                    }
                }
            }

            if (!SceneMap.IsInterior)
            {
                AddGroundDoors(ListScenePart);
                ListGroundDoor.AddRange(ListDoor);
            }

            if (SceneMap.Town != null && PartSet.Georama.IsTown)
            {
                // The ground starts empty: the screen gives it the town's save (EditLoad) or the developer's layout.
                Georama = new GeoramaGround(SceneMap.Town, PartSet.Georama, ListScenePart);
                // The edit cursor shows the chosen part before any copy stands: every plot's model is loaded with the town.
                for (int P = 0; P < GeoramaMapInfo.PlotCount; ++P)
                {
                    DungeonScenePart PlotPart = Georama.GetPlotPart(P);
                    string PlotModelPath = string.Empty;
                    if (PlotPart != null)
                    {
                        PlotModelPath = DungeonSceneMap.FindModelPath(ListSceneModelPath, PlotPart.ModelOffset);
                    }

                    if (PlotModelPath.Length > 0)
                    {
                        ModelRoot PlotRoot;
                        GetModel(g, Content, PlotModelPath, out PlotRoot);
                    }
                }

                for (int A = 0; A < Georama.ListArea.Count; ++A)
                {
                    string GridPath = SceneMap.GetPackedModelPath(PartSet.Georama.ListArea[A].GridModelName);
                    if (File.Exists(GridPath))
                    {
                        ListBaseGround.Add(new GeoramaBaseGround(g, GridPath, Georama.ListArea[A]));
                    }
                    else
                    {
                        ListMissingModelPath.Add(GridPath);
                    }
                }

                SyncGeorama(g, Content);
            }

            FixedFireCount = ListFire.Count;
        }

        /// <summary>
        /// A scene model placed at SceneWorld with its part's object timers, placed sounds (added to ListAddedSound) and fires, the objects
        /// ListElementObjectName names kept by name for the georama's elements. Null when the model is missing.
        /// </summary>
        private PlacedPartModel AddSceneModel(GraphicsDevice g, ContentManager Content, string ModelPath, Matrix SceneWorld, List<string> ListElementObjectName,
            List<DungeonSceneFunction> ListAddedSound)
        {
            ModelRoot SceneRoot;
            Animated3DModel SceneModel = GetModel(g, Content, ModelPath, out SceneRoot);
            if (SceneModel == null)
            {
                return null;
            }

            if (SceneRoot == null)
            {
                SceneRoot = ModelRoot.Load(ModelPath);
            }

            PlacedPartModel NewPlacedModel = new PlacedPartModel(SceneModel, SceneWorld, Vector3.Zero);
            long ModelOffset = DungeonSceneMap.GetSceneOffset(ModelPath);
            List<string> ListTimerName = new List<string>();
            foreach (DungeonSceneFunction ActiveFunction in ListSceneFunction)
            {
                if (ActiveFunction.ModelOffset != ModelOffset)
                {
                    continue;
                }

                if (TownSounds.AddSource(ActiveFunction, SceneWorld))
                {
                    ListAddedSound.Add(ActiveFunction);
                }

                if (ActiveFunction.Kind == DungeonSceneFunction.ObjectTimerKind && ActiveFunction.FrameName.Length > 0)
                {
                    ListObjectTimer.Add(ActiveFunction);
                    ListObjectTimerModel.Add(NewPlacedModel);
                    ListTimerName.Add(ActiveFunction.FrameName);
                }
            }

            foreach (Node ActiveNode in SceneRoot.LogicalNodes)
            {
                string ObjectName = DungeonCollisionMesh.GetBaseName(ActiveNode.Name);
                if (ListSwitchObjectName.Contains(ObjectName) || ListTimerName.Contains(ObjectName) || ListElementObjectName.Contains(ObjectName))
                {
                    NewPlacedModel.AddSwitchNode(ObjectName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                }
            }

            foreach (DungeonSceneFunction ActiveFunction in ListSceneFunction)
            {
                if (ActiveFunction.ModelOffset == ModelOffset && DungeonTownFire.IsFire(ActiveFunction))
                {
                    AddTownFire(ActiveFunction, SceneModel, SceneRoot, SceneWorld, NewPlacedModel);
                }
            }

            ListPlacedModel.Add(NewPlacedModel);
            return NewPlacedModel;
        }

        /// <summary>
        /// A town map's scene part at World: its level of detail 0 model and its collision and camera collision (EPARTS_ARCHIVE's chunks), what
        /// it added kept in View. The model's absence is reported; a part without collision has none, as in the game.
        /// </summary>
        private PlacedPartModel AddScenePart(GraphicsDevice g, ContentManager Content, DungeonScenePart Part, Matrix World, List<string> ListElementObjectName,
            GeoramaPartView View)
        {
            string ModelPath = DungeonSceneMap.FindModelPath(ListSceneModelPath, Part.ModelOffset);
            PlacedPartModel NewPlacedModel = null;
            if (ModelPath.Length == 0)
            {
                ListMissingModelPath.Add(BrightSkyContent.ModelsPath + PartPackPath + "/" + DungeonSceneMap.ModelPrefix + "*" + DungeonSceneMap.SceneOffsetSeparator
                    + Part.ModelOffset.ToString("X") + BrightSkyContent.ModelExtension);
            }
            else
            {
                NewPlacedModel = AddSceneModel(g, Content, ModelPath, World, ListElementObjectName, View.ListSoundFunction);
                View.ModelPath = ModelPath;
            }

            if (Part.ArrayCollisionMesh != null)
            {
                View.ListTriangle.AddRange(Collision.AddRemovableMesh(new DungeonCollisionMesh(Part.ArrayCollisionMesh), World));
            }

            if (Part.ArrayCameraMesh != null)
            {
                View.ListCameraTriangle.AddRange(CameraCollision.AddRemovableMesh(new DungeonCollisionMesh(Part.ArrayCameraMesh), World));
            }

            return NewPlacedModel;
        }

        /// <summary>
        /// The floor follows the georama: each slot whose part changed (placed, picked up, moved or re-tiled) loses what its old part put on the
        /// floor and gets the new one's; then every part shows the objects of its plot's elements that are set (EditPartsObjectOnOff).
        /// </summary>
        public void SyncGeorama(GraphicsDevice g, ContentManager Content)
        {
            if (Georama == null)
            {
                return;
            }

            for (int P = 0; P < ArrayGeoramaView.Length; ++P)
            {
                GeoramaPlacedPart ActivePart = Georama.ArrayPlaced[P];
                GeoramaPartView OldView = ArrayGeoramaView[P];
                if (OldView != null && OldView.Part == ActivePart)
                {
                    continue;
                }

                if (OldView != null)
                {
                    RemoveGeoramaView(OldView);
                    ArrayGeoramaView[P] = null;
                }

                if (ActivePart == null || ActivePart.DrawnPart == null)
                {
                    continue;
                }

                GeoramaPartView NewView = new GeoramaPartView(ActivePart);
                NewView.Model = AddScenePart(g, Content, ActivePart.DrawnPart, ActivePart.GetWorld(), GetElementObjectNames(ActivePart.Plot), NewView);
                if (NewView.Model != null)
                {
                    NewView.Model.IsGeoramaPart = true;
                    NewView.Model.IsNeverClipped = ActivePart.Shape != null && ActivePart.Shape.HasFlatCell();
                }

                AddGeoramaWater(g, Content, NewView);
                ArrayGeoramaView[P] = NewView;
            }

            for (int P = 0; P < ArrayGeoramaView.Length; ++P)
            {
                if (ArrayGeoramaView[P] != null && ArrayGeoramaView[P].Model != null)
                {
                    ArrayGeoramaView[P].Model.SetElementHiddenObjects(GetHiddenElementObjects(ArrayGeoramaView[P].Part.Plot));
                }

                if (ArrayGeoramaView[P] != null)
                {
                    foreach (PlacedPartModel ActiveRipple in ArrayGeoramaView[P].ListRippleModel)
                    {
                        ActiveRipple.SetElementHiddenObjects(GetHiddenElementObjects(ArrayGeoramaView[P].Part.Plot));
                    }
                }
            }

            // The grids' own ground (CEditGround::PickUpPoly reads it with the parts'): flat cells lose it as roads and the oasis cover them.
            foreach (GeoramaBaseGround ActiveGround in ListBaseGround)
            {
                ActiveGround.Remake();
            }

            Collision.RemoveTriangles(ListGridTriangle);
            ListGridTriangle.Clear();
            foreach (GeoramaArea ActiveArea in Georama.ListArea)
            {
                List<Vector3> ListPosition = ActiveArea.GetGroundTriangles();
                int TriangleCount = ListPosition.Count / 3;
                List<int> ListIgnoreMask = new List<int>(new int[TriangleCount]);
                List<int> ListFootSound = new List<int>();
                for (int T = 0; T < TriangleCount; ++T)
                {
                    ListFootSound.Add(Georama.Town.GridFootSound);
                }

                ListGridTriangle.AddRange(Collision.AddRemovableMesh(new DungeonCollisionMesh(ListPosition, ListIgnoreMask, ListFootSound), Matrix.Identity));
            }

            RebuildTownDoors();
        }

        /// <summary>
        /// EdInitEventPoint over the map's GROUND parts: the doors of each one a MAPJUMP gives an interior.
        /// </summary>
        private void AddGroundDoors(List<DungeonScenePart> ListScenePart)
        {
            for (int G = 0; G < PartSet.ListGround.Count && G < PartSet.ListGroundMapJump.Count; ++G)
            {
                DungeonGroundPlace ActiveGround = PartSet.ListGround[G];
                if (DungeonScenePart.Find(ListScenePart, ActiveGround.Name) != null)
                {
                    GeoramaDoor.AddDoors(ListDoor, ListSceneFunction, ActiveGround.Name, ActiveGround.GetWorld(), ActiveGround.Rotation.Y,
                        PartSet.ListGroundMapJump[G], -1);
                }
            }
        }

        /// <summary>
        /// EdInitEventPoint over the town's parts: the doors of the BUILD houses and of each placed house whose plot has an interior.
        /// </summary>
        private void RebuildTownDoors()
        {
            ListDoor.Clear();
            ListDoor.AddRange(ListGroundDoor);
            for (int B = 0; B < PartSet.Georama.ListBuild.Count; ++B)
            {
                DungeonGroundPlace ActiveBuild = PartSet.Georama.ListBuild[B];
                GeoramaDoor.AddDoors(ListDoor, ListSceneFunction, ActiveBuild.Name, ActiveBuild.GetWorld(), ActiveBuild.Rotation.Y,
                    PartSet.Georama.ListBuildMapJump[B], -1);
            }

            for (int S = 0; S < Georama.ArrayPlaced.Length; ++S)
            {
                GeoramaPlacedPart ActivePlaced = Georama.ArrayPlaced[S];
                if (ActivePlaced == null || ActivePlaced.DrawnPart == null)
                {
                    continue;
                }

                if (ActivePlaced.Plot >= 0 && ActivePlaced.Plot < GeoramaMapInfo.PlotCount)
                {
                    GeoramaDoor.AddDoors(ListDoor, ListSceneFunction, ActivePlaced.DrawnPart.Name, ActivePlaced.GetWorld(),
                        GeoramaPlacedPart.GetTurnAngle(ActivePlaced.Turn), PartSet.Georama.ArrayPlotMapJump[ActivePlaced.Plot], ActivePlaced.Plot);
                }
            }
        }

        /// <summary>
        /// The door of the town that leads to the interior, or null.
        /// </summary>
        public GeoramaDoor GetDoorTo(string InteriorName)
        {
            foreach (GeoramaDoor ActiveDoor in ListDoor)
            {
                if (ActiveDoor.InteriorName == InteriorName)
                {
                    return ActiveDoor;
                }
            }

            return null;
        }

        /// <summary>
        /// DrawWater and DrawRipple for one part: the water cell (RIVER 7) unturned on a river, bridge or part on a river, on each of a 2 by 2
        /// pond's four cells, then the part's ripples (its archive's extra chunk) turned with it.
        /// </summary>
        private void AddGeoramaWater(GraphicsDevice g, ContentManager Content, GeoramaPartView View)
        {
            GeoramaPlacedPart ActivePart = View.Part;
            DungeonScenePart WaterCell = Georama.WaterCellPart;
            List<Vector3> ListCellPosition = new List<Vector3>();
            if (ActivePart.Subtype == GeoramaMapInfo.PartSubtypes.River || ActivePart.Subtype == GeoramaMapInfo.PartSubtypes.Bridge
                || ActivePart.Subtype == GeoramaMapInfo.PartSubtypes.OnRiver)
            {
                ListCellPosition.Add(ActivePart.Position);
            }
            else if (ActivePart.Subtype == GeoramaMapInfo.PartSubtypes.Lake && ActivePart.Width == 2 && ActivePart.Height == 2
                && ActivePart.AreaIndex >= 0 && ActivePart.AreaIndex < Georama.ListArea.Count)
            {
                float Half = 0.5f * Georama.ListArea[ActivePart.AreaIndex].UnitSize;
                ListCellPosition.Add(ActivePart.Position + new Vector3(Half, 0f, Half));
                ListCellPosition.Add(ActivePart.Position + new Vector3(-Half, 0f, Half));
                ListCellPosition.Add(ActivePart.Position + new Vector3(-Half, 0f, -Half));
                ListCellPosition.Add(ActivePart.Position + new Vector3(Half, 0f, -Half));
            }

            if (WaterCell != null)
            {
                foreach (Vector3 CellPosition in ListCellPosition)
                {
                    AddWaterModel(g, Content, View.ListWaterModel, WaterCell.ModelOffset, Matrix.CreateTranslation(CellPosition));
                }
            }

            if (ActivePart.DrawnPart.ExtraOffset != DungeonScenePart.NoExtra)
            {
                // CMapParts::FrameObjectOnOff also switches the elements' frames in the extra chunk (the fountain's mizu and hukidasi).
                PlacedPartModel Ripple = GetWaterModel(g, Content, ActivePart.DrawnPart.ExtraOffset, ActivePart.GetWorld(), GetElementObjectNames(ActivePart.Plot));
                if (Ripple != null)
                {
                    Ripple.IsGeoramaPart = true;
                    View.ListRippleModel.Add(Ripple);
                }
            }
        }

        private void AddWaterModel(GraphicsDevice g, ContentManager Content, List<PlacedPartModel> ListWater, long ModelOffset, Matrix World)
        {
            PlacedPartModel NewWater = GetWaterModel(g, Content, ModelOffset, World);
            if (NewWater != null)
            {
                NewWater.IsGeoramaPart = true;
                ListWater.Add(NewWater);
            }
        }

        /// <summary>
        /// The scene model at that offset placed at World, with no collision; null (reported) when missing.
        /// </summary>
        private PlacedPartModel GetWaterModel(GraphicsDevice g, ContentManager Content, long ModelOffset, Matrix World)
        {
            return GetWaterModel(g, Content, ModelOffset, World, new List<string>());
        }

        /// <summary>
        /// The same, its objects named in ListElementObjectName kept switchable for the elements.
        /// </summary>
        private PlacedPartModel GetWaterModel(GraphicsDevice g, ContentManager Content, long ModelOffset, Matrix World, List<string> ListElementObjectName)
        {
            string ModelPath = DungeonSceneMap.FindModelPath(ListSceneModelPath, ModelOffset);
            if (ModelPath.Length == 0)
            {
                ListMissingModelPath.Add(BrightSkyContent.ModelsPath + PartPackPath + "/" + DungeonSceneMap.ModelPrefix + "*" + DungeonSceneMap.SceneOffsetSeparator
                    + ModelOffset.ToString("X") + BrightSkyContent.ModelExtension);
                return null;
            }

            ModelRoot WaterRoot;
            Animated3DModel WaterModel = GetModel(g, Content, ModelPath, out WaterRoot);
            if (WaterModel == null)
            {
                return null;
            }

            PlacedPartModel NewWater = new PlacedPartModel(WaterModel, World, Vector3.Zero);
            if (ListElementObjectName.Count > 0)
            {
                if (WaterRoot == null)
                {
                    WaterRoot = ModelRoot.Load(ModelPath);
                }

                foreach (Node ActiveNode in WaterRoot.LogicalNodes)
                {
                    string ObjectName = DungeonCollisionMesh.GetBaseName(ActiveNode.Name);
                    if (ListElementObjectName.Contains(ObjectName))
                    {
                        NewWater.AddSwitchNode(ObjectName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                    }
                }
            }

            return NewWater;
        }

        /// <summary>
        /// The georama's water after every other part: the water cells (DrawWater) before the refracting surface, the ripples (DrawRipple)
        /// after it; neither while _DRAW_EDIT_WATER hides them.
        /// </summary>
        public void DrawGeoramaWater(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, bool IsRipple)
        {
            // The fixed WATER objects first, which _DRAW_EDIT_WATER leaves alone (it only stops the placed parts' loops).
            List<PlacedPartModel> ListFixedWater = ListFixedWaterModel;
            if (IsRipple)
            {
                ListFixedWater = ListFixedRippleModel;
            }

            foreach (PlacedPartModel ActiveWater in ListFixedWater)
            {
                if (ActiveWater != null && !ActiveWater.IsPartHidden)
                {
                    ActiveWater.Draw(g, gameTime, ModelEffect, View, Projection);
                }
            }

            if (Georama == null || IsEditWaterHidden)
            {
                return;
            }

            foreach (GeoramaPartView ActiveView in ArrayGeoramaView)
            {
                if (ActiveView == null)
                {
                    continue;
                }

                List<PlacedPartModel> ListWater = ActiveView.ListWaterModel;
                if (IsRipple)
                {
                    ListWater = ActiveView.ListRippleModel;
                }

                foreach (PlacedPartModel ActiveWater in ListWater)
                {
                    ActiveWater.Draw(g, gameTime, ModelEffect, View, Projection);
                }
            }
        }

        private void RemoveGeoramaView(GeoramaPartView View)
        {
            Collision.RemoveTriangles(View.ListTriangle);
            CameraCollision.RemoveTriangles(View.ListCameraTriangle);
            if (View.Model == null)
            {
                return;
            }

            ListPlacedModel.Remove(View.Model);
            foreach (DungeonSceneFunction ActiveFunction in View.ListSoundFunction)
            {
                TownSounds.RemoveSource(ActiveFunction, View.Model.World);
            }

            for (int T = ListObjectTimerModel.Count - 1; T >= 0; --T)
            {
                if (ListObjectTimerModel[T] == View.Model)
                {
                    ListObjectTimer.RemoveAt(T);
                    ListObjectTimerModel.RemoveAt(T);
                }
            }

            for (int F = ListTownFire.Count - 1; F >= 0; --F)
            {
                if (ListTownFire[F].PlacedModel == View.Model)
                {
                    ListTownFire.RemoveAt(F);
                }
            }
        }

        /// <summary>
        /// Every object an element of the plot's part names (GetElementObjName: names[0] split on spaces, a leading '-' or '*' taken off).
        /// </summary>
        private List<string> GetElementObjectNames(int Plot)
        {
            List<string> ListObjectName = new List<string>();
            foreach (GeoramaElement ActiveElement in Georama.Town.ArrayPartData[Plot].ArrayElement)
            {
                foreach (string ObjectName in ActiveElement.ObjectNames.Split(' '))
                {
                    string TrimmedName = ObjectName.TrimStart(GeoramaElement.InvertPrefix, GeoramaElement.OwnOnlyPrefix);
                    if (TrimmedName.Length > 0 && !ListObjectName.Contains(TrimmedName))
                    {
                        ListObjectName.Add(TrimmedName);
                    }
                }
            }

            if (Georama.Town.ConnectorObjectName.Length > 0 && !ListObjectName.Contains(Georama.Town.ConnectorObjectName))
            {
                ListObjectName.Add(Georama.Town.ConnectorObjectName);
            }

            return ListObjectName;
        }

        /// <summary>
        /// EdPartsObjectOnOff: the objects of the plot's elements (ids below 36) left out, a plain name while its element is not set, a name
        /// after '-' while it is. A name after '*' only loses its own mesh, its children staying (draw_flag 0), which the models' node scaling
        /// cannot show apart: it stays drawn.
        /// </summary>
        private List<string> GetHiddenElementObjects(int Plot)
        {
            List<string> ListHiddenName = new List<string>();
            GeoramaPartData Data = Georama.Town.ArrayPartData[Plot];
            for (int E = 0; E < GeoramaPartData.ElementCount; ++E)
            {
                GeoramaElement ActiveElement = Data.ArrayElement[E];
                if (!ActiveElement.HasObjects || ActiveElement.Id < 0 || ActiveElement.Id >= GeoramaElement.ObjectElementLimit)
                {
                    continue;
                }

                bool IsEnabled = Georama.ArrayPartState[Plot].ArrayElementEnabled[E];
                foreach (string ObjectName in ActiveElement.ObjectNames.Split(' '))
                {
                    if (ObjectName.Length == 0 || ObjectName[0] == GeoramaElement.OwnOnlyPrefix)
                    {
                        continue;
                    }

                    if (ObjectName[0] == GeoramaElement.InvertPrefix)
                    {
                        if (IsEnabled)
                        {
                            ListHiddenName.Add(ObjectName.Substring(1));
                        }
                    }
                    else if (!IsEnabled)
                    {
                        ListHiddenName.Add(ObjectName);
                    }
                }
            }

            if (Georama.Town.ConnectorObjectName.Length > 0 && !Georama.ArrayConnectorShown[Plot])
            {
                ListHiddenName.Add(Georama.Town.ConnectorObjectName);
            }

            return ListHiddenName;
        }

        /// <summary>
        /// A scene part's level of detail 0 model at World, as the edit cursor shows the chosen part; nothing when it was not loaded.
        /// </summary>
        public void DrawScenePart(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonScenePart Part,
            Matrix World)
        {
            string ModelPath = DungeonSceneMap.FindModelPath(ListSceneModelPath, Part.ModelOffset);
            Animated3DModel PartModel;
            if (ModelPath.Length == 0 || !DicModelByPath.TryGetValue(ModelPath, out PartModel) || PartModel == null)
            {
                return;
            }

            PartModel.Draw(g, gameTime, ModelEffect, View, Projection, World);
        }


        /// <summary>
        /// InitEditEffect's frame (SearchFrame: the first of the record's frame name, else the part's root) and the record's position in it.
        /// The frames above it are kept to see whether an object timer hides it.
        /// </summary>
        private void AddTownFire(DungeonSceneFunction Function, Animated3DModel SceneModel, ModelRoot SceneRoot, Matrix SceneWorld, PlacedPartModel PlacedModel)
        {
            Matrix FrameWorld = SceneWorld;
            List<string> ListFrameChainName = new List<string>();
            string FrameName = DungeonCollisionMesh.GetBaseName(Function.FrameName);
            foreach (Node ActiveNode in SceneRoot.LogicalNodes)
            {
                if (FrameName.Length == 0 || DungeonCollisionMesh.GetBaseName(ActiveNode.Name) != FrameName)
                {
                    continue;
                }

                FrameWorld = SceneModel.GetNodeModelTransform(ActiveNode.LogicalIndex) * SceneWorld;
                for (Node ChainNode = ActiveNode; ChainNode != null; ChainNode = ChainNode.VisualParent)
                {
                    ListFrameChainName.Add(DungeonCollisionMesh.GetBaseName(ChainNode.Name));
                }

                break;
            }

            ListTownFire.Add(new DungeonTownFire(Function, PlacedModel, Vector3.Transform(Function.Position, FrameWorld), ListFrameChainName));
        }

        /// <summary>
        /// CMapParts::DrawEffect's fires: the town fires that burn at the clock follow the map's own fires.
        /// </summary>
        public void ApplyTownFires(float Clock)
        {
            if (ListTownFire.Count == 0)
            {
                return;
            }

            ListFire.RemoveRange(FixedFireCount, ListFire.Count - FixedFireCount);
            foreach (DungeonTownFire ActiveFire in ListTownFire)
            {
                bool IsPutOut = ActiveFire.Function.CompletionFlag > 0 && SetMapFlag.Contains(ActiveFire.Function.CompletionFlag);
                if (ActiveFire.IsBurning(Clock) && !IsPutOut)
                {
                    ListFire.Add(ActiveFire.FirePoint);
                }
            }
        }

        /// <summary>
        /// A part's PT_COLS mesh at Position, turned from BaseTurn. A part without one has no collision, as in the game.
        /// </summary>
        private void AddPartCollision(string PartPackPath, int PartNumber, Vector3 Position, int BaseTurn)
        {
            string CollisionName = PartSet.ListPartCollisionName[PartNumber];
            if (CollisionName.Length == 0)
            {
                return;
            }

            string CollisionPath = BrightSkyContent.GetCollisionMeshPath(PartPackPath, CollisionName);
            if (!CheckFile(CollisionPath))
            {
                return;
            }

            int QuarterTurns = PartSet.GetCollisionQuarterTurns(PartNumber, BaseTurn);
            Matrix World = GetPartRotation(QuarterTurns) * Matrix.CreateTranslation(Position);
            if (ListSwitchObjectName.Count == 0 || !HasMovingObjects(PartNumber))
            {
                Collision.AddCollisionMesh(CollisionPath, World);
                return;
            }

            DungeonCollisionMesh PartMesh = new DungeonCollisionMesh(CollisionPath);
            Collision.AddTriangles(PartMesh.GetObjectMesh(ListSwitchObjectName, false), World, DungeonCollision.NoPiece);
            foreach (string ObjectName in ListSwitchObjectName)
            {
                List<string> ListObjectName = new List<string>();
                ListObjectName.Add(ObjectName);
                DungeonCollisionMesh ObjectMesh = PartMesh.GetObjectMesh(ListObjectName, true);
                if (ObjectMesh.TriangleCount == 0)
                {
                    continue;
                }

                Matrix ParentWorld = Matrix.Identity;
                Matrix ObjectWorld = Matrix.Identity;
                int ObjectIndex = PartMesh.FindObject(ObjectName);
                if (ObjectIndex >= 0)
                {
                    ObjectWorld = PartMesh.ListObjectWorld[ObjectIndex];
                    if (PartMesh.ListObjectParent[ObjectIndex] >= 0)
                    {
                        ParentWorld = PartMesh.ListObjectWorld[PartMesh.ListObjectParent[ObjectIndex]];
                    }
                }

                DungeonSwitchCollision NewSwitch = new DungeonSwitchCollision(ObjectName, ObjectMesh, World, ParentWorld, ObjectWorld);
                NewSwitch.ListTriangle = Collision.AddRemovableMesh(ObjectMesh, World);
                ListSwitchCollision.Add(NewSwitch);
            }
        }

        /// <summary>
        /// The object timers (EDIT_OBJECT_TIMER, stepped two a frame by the town loop): each frame shown from its start to its end hour, hidden
        /// otherwise, in its own part's model.
        /// </summary>
        public void ApplyObjectTimers(float Clock)
        {
            if (ListObjectTimer.Count == 0)
            {
                return;
            }

            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                List<string> ListTimerHidden = new List<string>();
                for (int T = 0; T < ListObjectTimer.Count; ++T)
                {
                    if (ListObjectTimerModel[T] == ActivePlacedModel && !ListObjectTimer[T].IsOn(Clock) && !ListTimerHidden.Contains(ListObjectTimer[T].FrameName))
                    {
                        ListTimerHidden.Add(ListObjectTimer[T].FrameName);
                    }
                }

                ActivePlacedModel.SetTimerHiddenObjects(ListTimerHidden);
            }
        }

        /// <summary>
        /// DrawWaterSurface's owner branch for each part's surface: the plot's first copy standing (GetPartsObject), its element naming the
        /// surface set (draw_on of that frame), within the clip point; at the part's place plus the offset, turned with the part.
        /// </summary>
        public void SyncOwnedWater()
        {
            foreach (DungeonWaterSurface ActiveWater in ListWaterSurface)
            {
                if (!ActiveWater.HasOwner)
                {
                    continue;
                }

                ActiveWater.IsOwnerShown = false;
                if (Georama == null)
                {
                    continue;
                }

                int Plot = ActiveWater.Info.PartNumber;
                GeoramaPlacedPart Owner = Georama.GetFirstPart(Plot);
                if (Owner == null || !IsOwnerObjectShown(Plot, ActiveWater.Info.Name))
                {
                    continue;
                }

                if (Georama.ClipDistance > 0f && Vector3.Distance(Owner.Position, Georama.ClipPoint) > Georama.ClipDistance)
                {
                    continue;
                }

                ActiveWater.IsOwnerShown = true;
                ActiveWater.OwnerWorld = Matrix.CreateRotationY(GeoramaPlacedPart.GetTurnAngle(Owner.Turn))
                    * Matrix.CreateTranslation(Owner.Position + ActiveWater.Info.Offset);
            }
        }

        /// <summary>
        /// Whether the plot's object of that name shows: an element naming it must be set; a name no element has always shows.
        /// </summary>
        private bool IsOwnerObjectShown(int Plot, string ObjectName)
        {
            if (ObjectName.Length == 0 || Plot < 0 || Plot >= GeoramaMapInfo.PlotCount)
            {
                return true;
            }

            GeoramaPartData Data = Georama.Town.ArrayPartData[Plot];
            for (int E = 0; E < GeoramaPartData.ElementCount; ++E)
            {
                foreach (string ElementName in Data.ArrayElement[E].ObjectNames.Split(' '))
                {
                    if (ElementName == ObjectName)
                    {
                        return Georama.ArrayPartState[Plot].ArrayElementEnabled[E];
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// The water ripples a frame (CEditGround::StepWater).
        /// </summary>
        public void StepWater(Random GameRandom)
        {
            foreach (DungeonWaterSurface ActiveWater in ListWaterSurface)
            {
                ActiveWater.Step(GameRandom);
            }
        }

        public void DrawWater(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 CameraPosition, Vector3 CameraDirection, Texture2D Picture)
        {
            foreach (DungeonWaterSurface ActiveWater in ListWaterSurface)
            {
                ActiveWater.Draw(g, View, Projection, CameraPosition, CameraDirection, Picture);
            }
        }

        /// <summary>
        /// The sky and the water let go of their graphics.
        /// </summary>
        public void DisposeTownEffects()
        {
            if (Sky != null)
            {
                Sky.Dispose();
            }

            foreach (GeoramaBaseGround ActiveGround in ListBaseGround)
            {
                ActiveGround.Dispose();
            }

            foreach (DungeonWaterSurface ActiveWater in ListWaterSurface)
            {
                ActiveWater.Dispose();
            }
        }

        /// <summary>
        /// _SET_DRAW_FLAG on a fixed map: the object's nodes are drawn or not, and its collision stands or goes.
        /// </summary>
        /// <summary>
        /// _OBJ_DRAW on a handle of a whole fixed part: the GROUND line's model shown or hidden.
        /// </summary>
        public void SetGroundPartShown(int GroundPart, bool IsShown)
        {
            // A walkable map counts its fixed objects as the game does, GROUND, BUILD and WATER lines together.
            if (ListFixedModel.Count > 0)
            {
                if (GroundPart >= 0 && GroundPart < ListFixedModel.Count)
                {
                    List<PlacedPartModel> ListShown = new List<PlacedPartModel>();
                    ListShown.Add(ListFixedModel[GroundPart]);
                    ListShown.Add(ListFixedWaterModel[GroundPart]);
                    ListShown.Add(ListFixedRippleModel[GroundPart]);
                    foreach (PlacedPartModel ActiveModel in ListShown)
                    {
                        if (ActiveModel != null)
                        {
                            ActiveModel.IsPartHidden = !IsShown;
                        }
                    }
                }

                return;
            }

            if (GroundPart >= 0 && GroundPart < ListGroundModel.Count && ListGroundModel[GroundPart] != null)
            {
                ListGroundModel[GroundPart].IsPartHidden = !IsShown;
            }
        }

        public void SetObjectShown(string ObjectName, bool IsShown)
        {
            if (IsShown)
            {
                ListHiddenObjectName.Remove(ObjectName);
            }
            else if (!ListHiddenObjectName.Contains(ObjectName))
            {
                ListHiddenObjectName.Add(ObjectName);
            }

            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                ActivePlacedModel.SetHiddenObjects(ListHiddenObjectName);
            }

            foreach (DungeonSwitchCollision ActiveSwitch in ListSwitchCollision)
            {
                if (ActiveSwitch.ObjectName != ObjectName)
                {
                    continue;
                }

                if (IsShown && ActiveSwitch.ListTriangle == null)
                {
                    ActiveSwitch.ListTriangle = Collision.AddRemovableMesh(ActiveSwitch.Mesh, ActiveSwitch.GetPlacedWorld());
                }
                else if (!IsShown && ActiveSwitch.ListTriangle != null)
                {
                    Collision.RemoveTriangles(ActiveSwitch.ListTriangle);
                    ActiveSwitch.ListTriangle = null;
                }
            }
        }

        /// <summary>
        /// _SET_OBJHDL_POS on a fixed map: the object's nodes and its collision are moved by Offset in their parent (zero puts them back).
        /// </summary>
        public void SetObjectOffset(string ObjectName, Vector3 Offset)
        {
            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                ActivePlacedModel.SetObjectOffset(ObjectName, Offset);
            }

            foreach (DungeonSwitchCollision ActiveSwitch in ListSwitchCollision)
            {
                if (ActiveSwitch.ObjectName != ObjectName || ActiveSwitch.Offset == Offset)
                {
                    continue;
                }

                ActiveSwitch.Offset = Offset;
                if (ActiveSwitch.ListTriangle != null)
                {
                    Collision.RemoveTriangles(ActiveSwitch.ListTriangle);
                    ActiveSwitch.ListTriangle = Collision.AddRemovableMesh(ActiveSwitch.Mesh, ActiveSwitch.GetPlacedWorld());
                }
            }
        }

        /// <summary>
        /// _SET_OBJHDL_ROT and the object animations: the object's nodes turn by Rotation (radians) in place of their own turn, and so does its
        /// collision when it is a switchable object (the Moon Sea's doors swing shut and open).
        /// </summary>
        public void SetObjectRotation(string ObjectName, Vector3 Rotation)
        {
            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                ActivePlacedModel.SetObjectRotation(ObjectName, Rotation);
            }

            foreach (DungeonSwitchCollision ActiveSwitch in ListSwitchCollision)
            {
                if (ActiveSwitch.ObjectName != ObjectName || (ActiveSwitch.IsTurned && ActiveSwitch.Rotation == Rotation))
                {
                    continue;
                }

                ActiveSwitch.Rotation = Rotation;
                ActiveSwitch.IsTurned = true;
                if (ActiveSwitch.ListTriangle != null)
                {
                    Collision.RemoveTriangles(ActiveSwitch.ListTriangle);
                    ActiveSwitch.ListTriangle = Collision.AddRemovableMesh(ActiveSwitch.Mesh, ActiveSwitch.GetPlacedWorld());
                }
            }
        }

        /// <summary>
        /// _SET_OBJ_POS on a frame of the georama part of a plot (SetObjHandle on ObjParts): each placed copy's frame of that name, its model read
        /// again for the frame's nodes the first time, moves by Offset in its parent until the part is placed again.
        /// </summary>
        public void SetGeoramaObjectOffset(int Plot, string FrameName, Vector3 Offset)
        {
            foreach (GeoramaPartView ActiveView in ArrayGeoramaView)
            {
                if (ActiveView == null || ActiveView.Model == null || ActiveView.Part.Plot != Plot)
                {
                    continue;
                }

                if (!ActiveView.Model.HasSwitchObject(FrameName))
                {
                    foreach (Node ActiveNode in ModelRoot.Load(ActiveView.ModelPath).LogicalNodes)
                    {
                        if (DungeonCollisionMesh.GetBaseName(ActiveNode.Name) == FrameName)
                        {
                            ActiveView.Model.AddSwitchNode(FrameName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                        }
                    }
                }

                ActiveView.Model.SetObjectOffset(FrameName, Offset);
            }
        }

        /// <summary>
        /// _GET_OBJHDL_POS and _GET_OBJHDL_ROT on a switchable object of the map's models: its matrix in the world, false when no model holds it.
        /// </summary>
        public bool GetObjectWorld(string ObjectName, out Matrix ObjectWorld)
        {
            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                if (ActivePlacedModel.GetObjectWorld(ObjectName, out ObjectWorld))
                {
                    return true;
                }
            }

            if (DicFrameWorld.TryGetValue(ObjectName, out ObjectWorld))
            {
                return true;
            }

            ObjectWorld = Matrix.Identity;
            return false;
        }

        /// <summary>
        /// The event places of a part (SetupEvent) and the start marker when it is a frame of the part's collision mesh: each frame where the
        /// part's PT_COLS mesh stands, facing the turn of its matrix's third row (atan2 of its x and z). A frame the mesh lacks places nothing.
        /// </summary>
        private void AddPartFrames(string PartPackPath, int PartNumber, Vector3 Position, int BaseTurn, string StartMarkerName)
        {
            string CollisionName = PartSet.ListPartCollisionName[PartNumber];
            if (CollisionName.Length == 0)
            {
                return;
            }

            string CollisionPath = BrightSkyContent.GetCollisionMeshPath(PartPackPath, CollisionName);
            if (!File.Exists(CollisionPath))
            {
                return;
            }

            DungeonCollisionMesh PartMesh = new DungeonCollisionMesh(CollisionPath);
            Matrix World = GetPartRotation(PartSet.GetCollisionQuarterTurns(PartNumber, BaseTurn)) * Matrix.CreateTranslation(Position);
            AddFrameWorlds(PartMesh, World);
            foreach (DungeonMapMarker ActiveMarker in PartSet.ListPartMarker[PartNumber])
            {
                int ObjectIndex = PartMesh.FindObject(ActiveMarker.FrameName);
                if (ObjectIndex < 0)
                {
                    continue;
                }

                Matrix MarkerWorld = PartMesh.ListObjectWorld[ObjectIndex] * World;
                ListMarker.Add(ActiveMarker.Place(MarkerWorld.Translation, (float)Math.Atan2(MarkerWorld.M31, MarkerWorld.M33)));
            }

            int StartIndex = -1;
            if (StartMarkerName.Length > 0)
            {
                StartIndex = PartMesh.FindObject(StartMarkerName);
            }

            if (StartIndex >= 0)
            {
                Matrix StartWorld = PartMesh.ListObjectWorld[StartIndex] * World;
                FixedStartPosition = StartWorld.Translation;
                FixedStartTurn = (float)Math.Atan2(StartWorld.M31, StartWorld.M33);
            }
        }

        /// <summary>
        /// A part's PT_CAM mesh at Position, turned from BaseTurn. A part without one lets the camera through, as in the game.
        /// </summary>
        private void AddPartCamera(string PartPackPath, int PartNumber, Vector3 Position, int BaseTurn)
        {
            string CameraMeshName = PartSet.ListPartCameraName[PartNumber];
            if (CameraMeshName.Length == 0)
            {
                return;
            }

            string CameraMeshPath = BrightSkyContent.GetCollisionMeshPath(PartPackPath, CameraMeshName);
            if (!CheckFile(CameraMeshPath))
            {
                return;
            }

            int QuarterTurns = PartSet.GetCameraQuarterTurns(PartNumber, BaseTurn);
            CameraCollision.AddCollisionMesh(CameraMeshPath, GetPartRotation(QuarterTurns) * Matrix.CreateTranslation(Position));
        }

        private bool CheckFile(string FilePath)
        {
            if (File.Exists(FilePath))
            {
                return true;
            }

            ListMissingModelPath.Add(FilePath);
            return false;
        }

        /// <summary>
        /// Where a named node of a model sits in the model, such as a marker the cfg's PT_MARKER lines refer to.
        /// </summary>
        private static bool GetNodePosition(ModelRoot Root, string NodeName, out Vector3 Position)
        {
            Position = Vector3.Zero;

            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Name == NodeName)
                {
                    System.Numerics.Vector3 Translation = ActiveNode.WorldMatrix.Translation;
                    Position = new Vector3(Translation.X, Translation.Y, Translation.Z);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A cell of a random floor: each model of its part at the cell plus the model's offset, turned by the cell's direction and its own turn.
        /// The part's collision mesh sits on the cell itself, turned by the cell's direction and its PT_COLS turn (movechara's random-map branch),
        /// and its camera mesh the same way with its PT_CAM turn (autoCamTrial's).
        /// </summary>
        private void PlacePart(GraphicsDevice g, ContentManager Content, int Column, int Row, DungeonCell ActiveCell)
        {
            Vector3 CellCenter = DungeonFloorLayout.GetCellCenter(Column, Row);

            foreach (DungeonPartModel ActivePartModel in PartSet.GetPart(ActiveCell.PartNumber))
            {
                string ModelPath = BrightSkyContent.GetPackedModelPath(PartPackPath, ActivePartModel.ModelName);
                ModelRoot PartRoot;
                Animated3DModel PartModel = GetModel(g, Content, ModelPath, out PartRoot);
                if (PartModel == null)
                {
                    continue;
                }

                Matrix World = GetPartRotation(ActivePartModel.GetQuarterTurns(ActiveCell.Direction)) * Matrix.CreateTranslation(CellCenter + ActivePartModel.Offset);
                PlacedPartModel NewPlacedModel = new PlacedPartModel(PartModel, World, CellCenter);
                if (HasMovingObjects(ActiveCell.PartNumber) && ListSwitchObjectName.Count > 0)
                {
                    AddSwitchNodes(NewPlacedModel, PartRoot, ModelPath);
                }

                ListPlacedModel.Add(NewPlacedModel);
            }

            AddPartCollision(PartPackPath, ActiveCell.PartNumber, CellCenter, ActiveCell.Direction);
            AddPartCamera(PartPackPath, ActiveCell.PartNumber, CellCenter, ActiveCell.Direction);
            AddMapNpcs(ActiveCell.PartNumber, CellCenter, ActiveCell.Direction);
            if (HasSwitchObjects(ActiveCell.PartNumber))
            {
                AddPartFrames(PartPackPath, ActiveCell.PartNumber, CellCenter, ActiveCell.Direction, string.Empty);
            }
            else if (HasMovingObjects(ActiveCell.PartNumber))
            {
                AddStairFrames(ActiveCell.PartNumber, CellCenter, ActiveCell.Direction);
            }
        }

        /// <summary>
        /// DrawMapCalc's ReservNPC_Draw: each map character of the part at the cell's place plus its own, turned back a quarter for each of the
        /// cell's turns; 16 of a number at most.
        /// </summary>
        private void AddMapNpcs(int PartNumber, Vector3 CellCenter, int Direction)
        {
            foreach (DungeonPartNpc ActiveNpc in PartSet.ListNpc)
            {
                if (ActiveNpc.PartNumber != PartNumber || CountMapNpcDraws(ActiveNpc) >= MaximumMapNpcDraws)
                {
                    continue;
                }

                ListMapNpc.Add(new DungeonMapNpc(ActiveNpc, CellCenter + ActiveNpc.Position, ActiveNpc.GetCellTurn(Direction)));
            }
        }

        private int CountMapNpcDraws(DungeonPartNpc Npc)
        {
            int DrawCount = 0;
            foreach (DungeonMapNpc ActiveMapNpc in ListMapNpc)
            {
                if (ActiveMapNpc.Npc == Npc)
                {
                    ++DrawCount;
                }
            }

            return DrawCount;
        }

        /// <summary>
        /// Every frame of a stair part's collision mesh where the part stands (by the same placement as its collision), named for GetObjectWorld.
        /// </summary>
        private void AddStairFrames(int PartNumber, Vector3 Position, int BaseTurn)
        {
            string CollisionName = PartSet.ListPartCollisionName[PartNumber];
            if (CollisionName.Length == 0)
            {
                return;
            }

            string CollisionPath = BrightSkyContent.GetCollisionMeshPath(PartPackPath, CollisionName);
            if (!File.Exists(CollisionPath))
            {
                return;
            }

            DungeonCollisionMesh PartMesh = new DungeonCollisionMesh(CollisionPath);
            AddFrameWorlds(PartMesh, GetPartRotation(PartSet.GetCollisionQuarterTurns(PartNumber, BaseTurn)) * Matrix.CreateTranslation(Position));
        }

        private void AddFrameWorlds(DungeonCollisionMesh PartMesh, Matrix World)
        {
            for (int O = 0; O < PartMesh.ListObjectWorld.Count; ++O)
            {
                if (!DicFrameWorld.ContainsKey(PartMesh.ListObjectName[O]))
                {
                    DicFrameWorld.Add(PartMesh.ListObjectName[O], PartMesh.ListObjectWorld[O] * World);
                }
            }
        }

        /// <summary>
        /// The nodes of a placed model that ListSwitchObjectName names (without the exporter's "__" suffix). A model loaded for an earlier
        /// floor is read again only for its nodes.
        /// </summary>
        private void AddSwitchNodes(PlacedPartModel NewPlacedModel, ModelRoot PartRoot, string ModelPath)
        {
            if (PartRoot == null)
            {
                PartRoot = ModelRoot.Load(ModelPath);
            }

            foreach (Node ActiveNode in PartRoot.LogicalNodes)
            {
                string ObjectName = DungeonCollisionMesh.GetBaseName(ActiveNode.Name);
                if (ListSwitchObjectName.Contains(ObjectName))
                {
                    NewPlacedModel.AddSwitchNode(ObjectName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                    if (DungeonCollisionMesh.HasStartHiddenCode(ActiveNode.Name) && !ListStartHiddenObjectName.Contains(ObjectName))
                    {
                        ListStartHiddenObjectName.Add(ObjectName);
                    }
                }
            }
        }

        /// <summary>
        /// A part's fires where the part stands, turned with it: on a random floor by its cell's direction (DrawFire), on a fixed map by its
        /// first model's turn (DrawFireFreeStyle).
        /// </summary>
        private void AddFires(int PartNumber, Vector3 Position, int QuarterTurns)
        {
            if (PartNumber < 0 || PartNumber >= PartSet.ListPartFire.Count)
            {
                return;
            }

            foreach (DungeonFirePoint ActiveFire in PartSet.ListPartFire[PartNumber])
            {
                ListFire.Add(new DungeonFirePoint(Position + Vector3.Transform(ActiveFire.Position, GetPartRotation(QuarterTurns)), Position, ActiveFire.Layers));
            }
        }

        /// <summary>
        /// A part model, loaded once for every floor; its texture scrolls join MapTextures then. LoadedRoot is the glTF read to build it now, or null
        /// when it was already loaded or is missing.
        /// </summary>
        private Animated3DModel GetModel(GraphicsDevice g, ContentManager Content, string ModelPath, out ModelRoot LoadedRoot)
        {
            LoadedRoot = null;
            Animated3DModel PartModel;
            if (DicModelByPath.TryGetValue(ModelPath, out PartModel))
            {
                if (PartModel == null && !ListMissingModelPath.Contains(ModelPath))
                {
                    ListMissingModelPath.Add(ModelPath);
                }

                return PartModel;
            }

            if (!File.Exists(ModelPath))
            {
                ListMissingModelPath.Add(ModelPath);
                DicModelByPath.Add(ModelPath, null);
                return null;
            }

            LoadedRoot = MapFrameCodes.Load(ModelPath);
            PartModel = new Animated3DModel(g, Content, LoadedRoot, BrightSkyModelMetadata.Instance, null);
            DicModelByPath.Add(ModelPath, PartModel);
            MapTextures.Add(g, PartModel, LoadedRoot);
            return PartModel;
        }

        /// <summary>
        /// A model of a map pack, such as a treasure box, from the models the screen keeps. Null when it was not exported.
        /// </summary>
        public Animated3DModel GetPackedModel(GraphicsDevice g, ContentManager Content, string PackPath, string ModelName)
        {
            ModelRoot LoadedRoot;
            return GetModel(g, Content, BrightSkyContent.GetPackedModelPath(PackPath, ModelName), out LoadedRoot);
        }

        /// <summary>
        /// A part turns about Y by -90 degrees per quarter turn: one quarter turn sends +X to +Z.
        /// </summary>
        public static Matrix GetPartRotation(int QuarterTurns)
        {
            return Matrix.CreateRotationY(-MathHelper.PiOver2 * QuarterTurns);
        }

        /// <summary>
        /// The player arrives in the stair-down cell, ahead of its door, facing the corridor to the south; on a back floor, which the tram's
        /// ride arrives at, the middle of its way back (of the grid's corner without one).
        /// </summary>
        public Vector3 GetStartPosition()
        {
            if (Layout == null)
            {
                return FixedStartPosition;
            }

            if (Layout.IsBackFloor)
            {
                int EntranceIndex = Math.Max(Layout.GetBackFloorEntranceIndex(), 0);
                return DungeonFloorLayout.GetCellCenter(EntranceIndex % DungeonFloorLayout.GridSize, EntranceIndex / DungeonFloorLayout.GridSize);
            }

            Vector3 CellCenter = DungeonFloorLayout.GetCellCenter(Layout.StairDownColumn, Layout.StairDownRow);
            return CellCenter + Vector3.Transform(ArrivalOffset, GetPartRotation(Layout.GetCell(Layout.StairDownColumn, Layout.StairDownRow).Direction));
        }

        /// <summary>
        /// The turn of a fixed map's start marker, which its event script takes as its world coord (F_8ef8 on in_2); 0 on a random floor.
        /// </summary>
        public float GetStartTurn()
        {
            return FixedStartTurn;
        }

        public Vector3 GetGatePosition()
        {
            Vector3 CellCenter = DungeonFloorLayout.GetCellCenter(Layout.StairUpColumn, Layout.StairUpRow);
            return CellCenter + Vector3.Transform(GateOffset, GetPartRotation(Layout.GetCell(Layout.StairUpColumn, Layout.StairUpRow).Direction));
        }

        /// <summary>
        /// The healing zone of the part in a cell, or null when it has none, the cell is empty or the floor is a fixed map.
        /// </summary>
        public DungeonHealZone GetHealZone(int Column, int Row)
        {
            if (Layout == null)
            {
                return null;
            }

            DungeonCell ActiveCell = Layout.GetCell(Column, Row);
            if (ActiveCell.PartNumber == DungeonCell.NoPart)
            {
                return null;
            }

            return PartSet.ListPartHealZone[ActiveCell.PartNumber];
        }

        /// <summary>
        /// CMonstorUnit::ArrangementPos's places: a random point of the floor's box areas, 20 or more from every box, Atla and trap circle
        /// (ListObjectPosition), more than 25 from every monster already placed, with fewer than three of them within 480. A monster that finds
        /// no place in 65000 points is left out.
        /// </summary>
        public List<Vector3> GetMonsterPositions(int MonsterCount, Random PlacementRandom, List<Vector3> ListObjectPosition)
        {
            List<Vector3> ListPosition = new List<Vector3>();

            if (ListPutRect.Count == 0)
            {
                return ListPosition;
            }

            for (int M = 0; M < MonsterCount; ++M)
            {
                for (int A = 0; A < MaximumMonsterPlacementAttempts; ++A)
                {
                    Vector3 Position = GetPutPosition(PlacementRandom);
                    if (IsNearBox(ListObjectPosition, Position) || !IsMonsterPositionFree(ListPosition, Position))
                    {
                        continue;
                    }

                    ListPosition.Add(Position);
                    break;
                }
            }

            return ListPosition;
        }

        /// <summary>
        /// SearchiDoPutArea: one of the floor's box rectangles at random, whatever its size, then a random point of it, at the height of its
        /// first corner. The floor must have box rectangles.
        /// </summary>
        public Vector3 GetPutPosition(Random PlacementRandom)
        {
            return GetPutPosition(ListPutRect, PlacementRandom);
        }

        /// <summary>
        /// GetRoomLinkInfo's SearchiDoPutArea: where the room gate's key box goes, a point of one of the key room's rectangles, from the draws
        /// the layout took for it out of the floor's seed. The floor must have a room gate and key rectangles.
        /// </summary>
        public Vector3 GetRoomKeyPosition()
        {
            int RectIndex = (int)DungeonRandom.Scale(ListRoomKeyRect.Count, Layout.RoomKeyRectDraw);
            if (RectIndex >= ListRoomKeyRect.Count)
            {
                RectIndex = ListRoomKeyRect.Count - 1;
            }

            BoundingBox PutRect = ListRoomKeyRect[RectIndex];
            float X = PutRect.Min.X + DungeonRandom.Scale(PutRect.Max.X - PutRect.Min.X, Layout.RoomKeyXDraw);
            float Z = PutRect.Min.Z + DungeonRandom.Scale(PutRect.Max.Z - PutRect.Min.Z, Layout.RoomKeyZDraw);
            return new Vector3(X, PutRect.Min.Y, Z);
        }

        private static Vector3 GetPutPosition(List<BoundingBox> ListRect, Random PlacementRandom)
        {
            BoundingBox PutRect = ListRect[PlacementRandom.Next(ListRect.Count)];
            float X = PutRect.Min.X + (float)PlacementRandom.NextDouble() * (PutRect.Max.X - PutRect.Min.X);
            float Z = PutRect.Min.Z + (float)PlacementRandom.NextDouble() * (PutRect.Max.Z - PutRect.Min.Z);
            return new Vector3(X, PutRect.Min.Y, Z);
        }

        /// <summary>
        /// CheckTreasureBox: whether a point is nearer than 20 to one of the boxes.
        /// </summary>
        public static bool IsNearBox(List<Vector3> ListBoxPosition, Vector3 Position)
        {
            foreach (Vector3 BoxPosition in ListBoxPosition)
            {
                if (Vector3.Distance(BoxPosition, Position) < BoxSpacing)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The rectangles SearchiDoPutArea gathers over Width x Height cells from (X, Y): for every cell in row order, every rectangle of the
        /// areas of its part, turned by the area's quarter turns plus the cell's direction around the cell's centre, up to 196.
        /// </summary>
        private void AddPutRects(DungeonDefinition Dungeon, int X, int Y, int Width, int Height, List<BoundingBox> ListRect)
        {
            for (int Row = Y; Row < Y + Height; ++Row)
            {
                for (int Column = X; Column < X + Width; ++Column)
                {
                    DungeonCell ActiveCell = Layout.GetCell(Column, Row);
                    foreach (DungeonBoxArea ActiveArea in Dungeon.ListBoxArea)
                    {
                        if (ActiveArea.PartNumber != ActiveCell.PartNumber)
                        {
                            continue;
                        }

                        Matrix Rotation = GetPartRotation((ActiveArea.Direction + ActiveCell.Direction) % 4);
                        Vector3 CellCenter = DungeonFloorLayout.GetCellCenter(Column, Row);
                        foreach (DungeonBoxRect ActiveRect in ActiveArea.ListRect)
                        {
                            if (ListRect.Count >= MaximumPutRectCount)
                            {
                                return;
                            }

                            Vector3 FirstCorner = Vector3.Transform(new Vector3(ActiveRect.X0, 0f, ActiveRect.Z0), Rotation);
                            Vector3 SecondCorner = Vector3.Transform(new Vector3(ActiveRect.X1, 0f, ActiveRect.Z1), Rotation);
                            Vector3 Min = Vector3.Min(FirstCorner, SecondCorner) + CellCenter;
                            Vector3 Max = Vector3.Max(FirstCorner, SecondCorner) + CellCenter;
                            Min.Y = ActiveRect.Y0;
                            Max.Y = ActiveRect.Y0;
                            ListRect.Add(new BoundingBox(Min, Max));
                        }
                    }
                }
            }
        }

        private static bool IsMonsterPositionFree(List<Vector3> ListPosition, Vector3 Position)
        {
            int CrowdCount = 0;

            foreach (Vector3 OtherPosition in ListPosition)
            {
                float Distance = Vector3.Distance(OtherPosition, Position);
                if (Distance < MonsterSpacing)
                {
                    return false;
                }

                if (Distance < MonsterCrowdDistance)
                {
                    ++CrowdCount;
                }
            }

            return CrowdCount < MonsterCrowdCount;
        }

        /// <summary>
        /// Steps the floor pieces each tick.
        /// </summary>
        public void Update()
        {
            foreach (DungeonFloorPiece ActivePiece in ListPiece)
            {
                ActivePiece.Update(Collision);
            }
        }

        /// <summary>
        /// ObjAnimePlay of the map's PT_ROT and PT_SCALE, every tick, scenes included.
        /// </summary>
        public void StepFrameAnimations()
        {
            for (int A = 0; A < ListFrameAnimationPlayer.Count; ++A)
            {
                DungeonFrameAnimation.Play(ListFrameAnimationModel[A], ListFrameAnimationName[A], ListFrameAnimationPlayer[A], FrameAnimationRandom);
            }
        }

        /// <summary>
        /// A random floor only draws the cells near the view; a fixed map, whose parts span the whole map, draws them all.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 ViewCenter)
        {
            // DrawBaseGround: a town's grids come first, in every mode.
            foreach (GeoramaBaseGround ActiveGround in ListBaseGround)
            {
                ActiveGround.Draw(g, ModelEffect, View, Projection);
            }

            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                Vector3 Difference = ActivePlacedModel.CellCenter - ViewCenter;
                if (Layout != null && Difference.X * Difference.X + Difference.Z * Difference.Z > DrawDistance * DrawDistance)
                {
                    continue;
                }

                if (ActivePlacedModel.IsGeoramaPart && !ActivePlacedModel.IsNeverClipped && Georama != null && Georama.ClipDistance > 0f
                    && Vector3.Distance(ActivePlacedModel.World.Translation, Georama.ClipPoint) > Georama.ClipDistance)
                {
                    continue;
                }

                if (ActivePlacedModel.IsPartHidden)
                {
                    continue;
                }

                ActivePlacedModel.Draw(g, gameTime, ModelEffect, View, Projection);
            }

            foreach (DungeonFloorPiece ActivePiece in ListPiece)
            {
                ActivePiece.Draw(g, gameTime, ModelEffect, View, Projection, Collision);
            }

            // DrawDummyModel: a scenery model within 160 x (1 + VIEWLEVEL).
            float DummyDistance = DungeonFloorLayout.CellSize * (1f + PartSet.ViewLevel);
            foreach (PlacedPartModel ActiveDummy in ListDummyModel)
            {
                if (Vector3.Distance(ActiveDummy.CellCenter, ViewCenter) < DummyDistance)
                {
                    ActiveDummy.Draw(g, gameTime, ModelEffect, View, Projection);
                }
            }
        }
    }
}
