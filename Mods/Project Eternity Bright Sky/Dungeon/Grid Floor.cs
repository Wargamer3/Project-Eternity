using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 dungeon floor: the grid CAutoMapGen builds from a room script, each cell placing the PARTS template of its library map
    /// that the parts table names, at the cell's corner times the cell size, never turned (each turn of a part has its own template).
    /// Each piece of a template is a model of the map's .pcp packs: drawn when the pack's info.cfg gives it TYPE 0, the collision characters meet
    /// with TYPE 1 (unless its PIECE_COL_TYPE hides it), the camera's collision with TYPE 2. The border trees stand two cells around the grid.
    /// </summary>
    public class GridFloor
    {
        /// <summary>
        /// Cells farther than this from the view are not drawn: FAR_CLIP 1300 in most of the rooms' templates.
        /// </summary>
        public const float DrawDistance = 1300f;

        /// <summary>
        /// The dungeon is shown at noon.
        /// </summary>
        public const int DefaultHour = 12;

        /// <summary>
        /// The collision grid reaches past the floor's by the two rings of border trees.
        /// </summary>
        private const int BorderCellCount = 2;
        private const int ShiftJisCodePage = 932;

        /// <summary>
        /// Where d01's floor start (program 1010) puts the player: the event's frame stands on the way in part (_GET_DUN_WORLD_COORD kind 2),
        /// turned by the part's rotation plus a quarter turn, and the player stands at -175 on its X axis turned by minus a quarter turn
        /// (_EOH_SET_POS, _EOH_SET_ROT). That is 175 from the part's center through its open side, facing out of it.
        /// </summary>
        private const float StartEventX = -175f;

        /// <summary>
        /// A finished map's collision grid: cells of this size, centered on the map.
        /// </summary>
        private const float RoomCellSize = 200f;
        private const int TemplateCellCount = 40;

        /// <summary>
        /// The boards of an empty house of the village, and the ones of the English texts.
        /// </summary>
        private const string VacancyPieceStart = "npclive";
        private const string EnglishVacancyPieceStart = "npclive1";
        private const string PositionAttribute = "POSITION";

        /// <summary>
        /// How far behind what a photo shows a subject still counts.
        /// </summary>
        private const float SubjectDepth = 10f;

        public readonly GridFloorGenerator Generator;
        public readonly GridMapScript Map;

        /// <summary>
        /// The sky pack the map may have beside it, such as map/g/g03/g03.sky.
        /// </summary>
        public readonly string SkyPath;
        public readonly DungeonCollision Collision;
        public readonly DungeonCollision CameraCollision;
        public readonly List<PlacedPartModel> ListPlacedModel;

        /// <summary>
        /// The village's river and the models of the ground it cuts through; null for any other map.
        /// </summary>
        public VillageRiverView RiverView;
        private readonly List<PlacedPartModel> ListGroundModel;
        private readonly List<PlacedPartModel> ListBlendedModel;

        /// <summary>
        /// The models in view with materials the game subtracts, and what turns the screen over around them.
        /// </summary>
        private readonly List<PlacedPartModel> ListSubtractedModel;
        private readonly ScreenInversion SubtractionInversion;

        /// <summary>
        /// The event boxes of the placed templates, such as each way on's gate (event 300).
        /// </summary>
        public readonly List<GridPlacedEvent> ListEvent;

        /// <summary>
        /// What Max's camera takes ideas from.
        /// </summary>
        private readonly List<GridPlacedSubject> ListSubject;
        public readonly List<GridPlacedSound> ListSound;

        /// <summary>
        /// The healing springs of the placed templates.
        /// </summary>
        public readonly List<Vector3> ListHealingPoint;
        public readonly List<string> ListMissingPath;
        public readonly float CellWidth;
        public readonly float CellDepth;
        public Vector3 StartPosition;
        public float StartFacing;

        /// <summary>
        /// _GET_DUN_WORLD_COORD kind 2: the center of the way in's cell and the turn of its part.
        /// </summary>
        public Vector3 WayInPosition;
        public float WayInRotation;
        public string WayInPartName;

        /// <summary>
        /// The pieces of a finished map with motions of their own (TYPE 3), such as the train's engine.
        /// </summary>
        public readonly List<GridRoomPiece> ListCharacterPiece;

        /// <summary>
        /// The triangles of each collision and camera piece of the parts with an event, by the part and the piece's name (GetRoomPieceKey): an event
        /// may take them away.
        /// </summary>
        private readonly Dictionary<string, List<CollisionTriangle>> DicTriangleByPiece;

        /// <summary>
        /// The drawn pieces by part and piece name, the parts scripts can hold (_EOH_SYNC_OBJ), every one of a finished map and the ones with an event or
        /// a moving frame on a made floor, and the moving frames with the model each moves.
        /// </summary>
        private readonly Dictionary<string, PlacedPartModel> DicPlacedByPiece;
        private readonly Dictionary<string, GridRoomPart> DicRoomPart;
        private readonly Dictionary<string, GridPartLight> DicPartLightByName;
        public readonly GridFloorLights Lights;

        /// <summary>
        /// The names of the parts the scripts can hold, whose places in the list are the parts' numbers (EVENT_DATA_MAP_PARTS_NO).
        /// </summary>
        private readonly List<string> ListRoomPartName;
        private readonly List<GridMapAnimation> ListAnimation;
        private readonly List<PlacedPartModel> ListAnimatedModel;
        private readonly List<Matrix> ListAnimatedWorld;
        private readonly string ModelPackPath;

        /// <summary>
        /// The map's packs, with the .mpk and the name of each: an added map brings its own.
        /// </summary>
        private readonly List<GridModelPack> ListModelPack;
        private readonly List<string> ListPackPath;
        private readonly List<string> ListPackName;

        /// <summary>
        /// The moving pictures of every map read so far, by the map's path without its extension, and the maps of this floor.
        /// </summary>
        private readonly Dictionary<string, GridMapTextures> DicTexturesByPath;
        private readonly List<string> ListTexturesPath;
        private readonly float Hour;

        /// <summary>
        /// The hour the clocks and the night lights of the map follow.
        /// </summary>
        private float CurrentHour;

        /// <summary>
        /// What the materials of a model with coloured frames look like in all its places: the game's pieces of one model share its frames, so an
        /// animation that colours one colours them all.
        /// </summary>
        private readonly Dictionary<string, Dictionary<int, ModelMaterialSample>> DicSharedSampleByPath;
        private readonly List<string> ListColoredModelPath;
        public readonly float ShownDistance;

        /// <summary>
        /// What Palm Brinks shows of its districts, none in another map.
        /// </summary>
        public readonly TownDistrictView Districts;
        private readonly Dictionary<string, Animated3DModel> DicModelByPath;
        private readonly Dictionary<string, DungeonCollisionMesh> DicMeshByPath;

        /// <summary>
        /// The materials the map's script colours in each model, and how each coloured model's materials are drawn without the colours.
        /// </summary>
        private readonly Dictionary<string, List<GridPieceMaterial>> DicPaintedMaterialByPath;
        private readonly Dictionary<string, Dictionary<int, ModelMaterialSample>> DicOwnSampleByPath;
        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;

        /// <summary>
        /// FloorName names the floor's library map in the dungeon's folder, such as d01f01 in map/d/d01/f01. The part models come from DicModelByPath and
        /// the collision meshes from DicMeshByPath, which the screen keeps for every floor.
        /// </summary>
        public GridFloor(GraphicsDevice g, ContentManager Content, GridDungeon Dungeon, string FloorName, GridRoomScript RoomScript,
            int FloorNumber, int GenerationFlags, int Seed, Dictionary<string, Animated3DModel> DicModelByPath,
            Dictionary<string, DungeonCollisionMesh> DicMeshByPath, Dictionary<string, GridMapTextures> DicTexturesByPath)
            : this(g, Content, Dungeon.GetFloorGroup(FloorNumber).Folder, FloorName, RoomScript,
                CreateGenerator(RoomScript, Dungeon, FloorNumber, GenerationFlags, Seed), DefaultHour,
                Dungeon.GetFloorGroup(FloorNumber).DrawDistance, DicModelByPath, DicMeshByPath, DicTexturesByPath)
        {
            float CellSize = System.Math.Max(CellWidth, CellDepth);
            int ColumnCount = Generator.GridWidth + BorderCellCount * 2;
            int RowCount = Generator.GridHeight + BorderCellCount * 2;
            Collision = new DungeonCollision(-BorderCellCount * CellWidth, -BorderCellCount * CellDepth, CellSize, ColumnCount, RowCount);
            Collision.IsGroundTwoSided = true;
            CameraCollision = new DungeonCollision(-BorderCellCount * CellWidth, -BorderCellCount * CellDepth, CellSize, ColumnCount, RowCount);
            ReadPaintedMaterials();
            SetStart();

            for (int R = 0; R < Generator.GridHeight; ++R)
            {
                for (int C = 0; C < Generator.GridWidth; ++C)
                {
                    GridFloorCell ActiveCell = Generator.GetCell(C, R);
                    if (ActiveCell.Part < 0 || ActiveCell.Part >= Generator.ListPartsInfo.Count)
                    {
                        continue;
                    }

                    // The Ocean's Roar Cave has no closed door for some of its rooms: they stay open rather than leave a hole in the floor.
                    if ((ActiveCell.Kind & GridPartsInfo.KindClosed) != 0 && Map.GetTemplate(Generator.ListPartsInfo[ActiveCell.Part].Name) == null)
                    {
                        Generator.UnlockRoom(ActiveCell);
                    }

                    PlaceTemplate(g, Content, Generator.ListPartsInfo[ActiveCell.Part].Name, C, R);
                }
            }

            foreach (GridFloorTree ActiveTree in Generator.ListTree)
            {
                if (ActiveTree.IsInner)
                {
                    PlaceTemplate(g, Content, GridFloorTree.InnerTreePart, ActiveTree.Column, ActiveTree.Row);
                }
                else
                {
                    PlaceTemplate(g, Content, GridFloorTree.OuterTreePart, ActiveTree.Column, ActiveTree.Row);
                }
            }

            if ((Generator.GenerationFlags & GridFloorGenerator.FlagDummyMountain) != 0)
            {
                PlaceMountain(g, Content);
            }
        }

        /// <summary>
        /// A finished map: the parts it places itself (MAP_PARTS), its own event boxes, sounds and moving frames, and the event boxes of
        /// the .cfg beside it when it has one.
        /// </summary>
        public GridFloor(GraphicsDevice g, ContentManager Content, FinishedRoom Room, int Chapter, int FloorNumber, float Hour, GridRoomScript RoomScript,
            Dictionary<string, Animated3DModel> DicModelByPath, Dictionary<string, DungeonCollisionMesh> DicMeshByPath,
            Dictionary<string, GridMapTextures> DicTexturesByPath)
            : this(g, Content, Room.Folder, Room.Name, RoomScript, new GridFloorGenerator(GridPartsTable.CreatePartsInfo(), RoomScript, 0, FloorNumber,
                GridFloorGenerator.RouteNormal, 0), Hour, Room.DrawDistance, DicModelByPath, DicMeshByPath,
                DicTexturesByPath)
        {
            float Origin = -RoomCellSize * Room.CellCount * 0.5f;
            Collision = new DungeonCollision(Origin, Origin, RoomCellSize, Room.CellCount, Room.CellCount);
            Collision.IsGroundTwoSided = true;
            CameraCollision = new DungeonCollision(Origin, Origin, RoomCellSize, Room.CellCount, Room.CellCount);
            if (TownRoom.IsIxionInPlaceOfTrain(Room, Chapter))
            {
                AddMap(TownRoom.IxionFolder, TownRoom.IxionName);
            }
            else if (Room.AddedMapName != string.Empty)
            {
                AddMap(Room.AddedMapFolder, Room.AddedMapName);
            }

            if (Room.ArrayDistrictFolder.Length > 0)
            {
                Districts = new TownDistrictView();
            }

            foreach (string DistrictFolder in Room.ArrayDistrictFolder)
            {
                AddDistrict(DistrictFolder);
            }

            Map.SetHour(Hour);
            ReadPaintedMaterials();

            foreach (GridMapPlacedPart ActivePart in Map.ListPlacedPart)
            {
                AddRoomPart(ActivePart);
                if (ActivePart.IsShown)
                {
                    int FirstModel = ListPlacedModel.Count;
                    PlaceTemplate(g, Content, ActivePart.TemplateName, ActivePart.Name, ActivePart.GetWorld(), 0, 0);
                    for (int M = FirstModel; Districts != null && M < ListPlacedModel.Count; ++M)
                    {
                        Districts.Add(ListPlacedModel[M], ActivePart.DistrictName);
                    }
                }
            }

            foreach (GridMapSound ActiveSound in Map.ListMapSound)
            {
                ListSound.Add(new GridPlacedSound(ActiveSound, Matrix.Identity, string.Empty));
            }

            AddMapEvents(Map.ListMapEvent);
            if (Room.HasEventFile)
            {
                string EventPath = BrightSky2Content.GetRoomEventPath(Room.Folder, Room.Name);
                if (CheckFile(EventPath))
                {
                    GridMapScript OwnScript = GridMapScript.ParseEvents(ReadText(EventPath));
                    AddMapEvents(OwnScript.ListMapEvent);
                    if (Districts != null)
                    {
                        Districts.ListOcclusion.AddRange(OwnScript.ListOcclusion);
                        Districts.ListHiddenZone.AddRange(OwnScript.ListHiddenZone);
                    }
                }
            }

            foreach (GridMapAnimation ActiveAnimation in Map.ListAnimation)
            {
                if (!ActiveAnimation.IsOfTemplate)
                {
                    AddAnimation(ActiveAnimation);
                    continue;
                }

                foreach (GridMapPlacedPart ActivePart in Map.ListPlacedPart)
                {
                    if (ActivePart.TemplateName == ActiveAnimation.PartName)
                    {
                        AddAnimation(new GridMapAnimation(ActiveAnimation, ActivePart.Name));
                    }
                }
            }
        }

        private GridFloor(GraphicsDevice g, ContentManager Content, string FloorFolder, string FloorName, GridRoomScript RoomScript, GridFloorGenerator Generator,
            float Hour, float ShownDistance, Dictionary<string, Animated3DModel> DicModelByPath, Dictionary<string, DungeonCollisionMesh> DicMeshByPath,
            Dictionary<string, GridMapTextures> DicTexturesByPath)
        {
            this.DicModelByPath = DicModelByPath;
            this.DicTexturesByPath = DicTexturesByPath;
            ListTexturesPath = new List<string>();
            this.DicMeshByPath = DicMeshByPath;
            this.ShownDistance = ShownDistance;
            Device = g;
            this.Content = Content;
            DicPaintedMaterialByPath = new Dictionary<string, List<GridPieceMaterial>>();
            DicOwnSampleByPath = new Dictionary<string, Dictionary<int, ModelMaterialSample>>();
            ListPlacedModel = new List<PlacedPartModel>();
            RiverView = null;
            Districts = null;
            ListGroundModel = new List<PlacedPartModel>();
            ListBlendedModel = new List<PlacedPartModel>();
            ListSubtractedModel = new List<PlacedPartModel>();
            SubtractionInversion = new ScreenInversion(g);
            ListEvent = new List<GridPlacedEvent>();
            ListSubject = new List<GridPlacedSubject>();
            ListSound = new List<GridPlacedSound>();
            ListHealingPoint = new List<Vector3>();
            ListMissingPath = new List<string>();
            DicTriangleByPiece = new Dictionary<string, List<CollisionTriangle>>();
            DicPlacedByPiece = new Dictionary<string, PlacedPartModel>();
            DicRoomPart = new Dictionary<string, GridRoomPart>();
            DicPartLightByName = new Dictionary<string, GridPartLight>();
            ListRoomPartName = new List<string>();
            ListCharacterPiece = new List<GridRoomPiece>();
            ListAnimation = new List<GridMapAnimation>();
            DicSharedSampleByPath = new Dictionary<string, Dictionary<int, ModelMaterialSample>>();
            ListColoredModelPath = new List<string>();
            ListAnimatedModel = new List<PlacedPartModel>();
            ListAnimatedWorld = new List<Matrix>();
            ListModelPack = new List<GridModelPack>();
            ListPackPath = new List<string>();
            ListPackName = new List<string>();
            ModelPackPath = BrightSky2Content.GetFloorModelPackPath(FloorFolder, FloorName);
            CellWidth = RoomScript.CellWidth;
            CellDepth = RoomScript.CellDepth;
            StartPosition = Vector3.Zero;
            StartFacing = 0f;
            WayInPosition = Vector3.Zero;
            WayInRotation = 0f;
            WayInPartName = string.Empty;
            this.Generator = Generator;

            Map = ReadMap(FloorFolder, FloorName);
            Lights = new GridFloorLights(Map);
            SkyPath = FloorFolder + "/" + FloorName + BrightSky2Content.SkyExtension;
            this.Hour = Map.GetShownHour(Hour);
            CurrentHour = this.Hour;
            AddPacks(Map, ModelPackPath);
            AddTextures(FloorFolder, FloorName);
        }

        private GridMapScript ReadMap(string MapFolder, string MapName)
        {
            string MapPath = BrightSky2Content.GetFloorMapPath(MapFolder, MapName);
            if (CheckFile(MapPath))
            {
                return GridMapScript.Parse(ReadText(MapPath));
            }

            return new GridMapScript();
        }

        /// <summary>
        /// The packs of a map, by the info.cfg of each.
        /// </summary>
        private void AddPacks(GridMapScript SourceMap, string PackPath)
        {
            foreach (string ModelPackName in SourceMap.ListModelPack)
            {
                ListPackPath.Add(PackPath);
                ListPackName.Add(ModelPackName);
                string PackInfoPath = BrightSky2Content.GetInnerPackMemberPath(PackPath, ModelPackName, BrightSky2Content.PackInfoName);
                if (CheckFile(PackInfoPath))
                {
                    ListModelPack.Add(GridModelPack.Parse(ReadText(PackInfoPath)));
                }
                else
                {
                    ListModelPack.Add(new GridModelPack());
                }
            }
        }

        /// <summary>
        /// GetAddMapPath's map: its parts and its models add to the map's own, which places them.
        /// </summary>
        private void AddMap(string AddedMapFolder, string AddedMapName)
        {
            GridMapScript AddedMap = ReadMap(AddedMapFolder, AddedMapName);
            Map.AddTemplates(AddedMap);
            AddPacks(AddedMap, BrightSky2Content.GetFloorModelPackPath(AddedMapFolder, AddedMapName));
            AddTextures(AddedMapFolder, AddedMapName);
        }

        /// <summary>
        /// A map shown together with the room's: its parts and models, and the event boxes of the .cfg beside it.
        /// </summary>
        private void AddDistrict(string DistrictFolder)
        {
            string DistrictName = Path.GetFileName(DistrictFolder);
            GridMapScript District = ReadMap(DistrictFolder, DistrictName);
            Map.AddDistrict(District, DistrictName);
            AddPacks(District, BrightSky2Content.GetFloorModelPackPath(DistrictFolder, DistrictName));
            AddTextures(DistrictFolder, DistrictName);
        }

        private void AddTextures(string MapFolder, string MapName)
        {
            string MapFilePath = MapFolder + "/" + MapName;
            ListTexturesPath.Add(MapFilePath);
            if (!DicTexturesByPath.ContainsKey(MapFilePath))
            {
                DicTexturesByPath.Add(MapFilePath, new GridMapTextures(Device, MapFilePath));
            }
        }

        /// <summary>
        /// The moving pictures of the map a model comes from.
        /// </summary>
        private GridMapTextures GetTextures(string ModelPath)
        {
            foreach (string ActivePath in ListTexturesPath)
            {
                if (ModelPath.StartsWith(BrightSky2Content.ModelsPath + ActivePath + BrightSky2Content.ModelPackExtension))
                {
                    return DicTexturesByPath[ActivePath];
                }
            }

            return DicTexturesByPath[ListTexturesPath[0]];
        }

        /// <summary>
        /// The glTF export of a model of the pack, and a member of it kept as the game has it.
        /// </summary>
        private string GetModelPath(int PackIndex, string ModelName)
        {
            return BrightSky2Content.GetInnerPackModelPath(ListPackPath[PackIndex], ListPackName[PackIndex], ModelName);
        }

        private string GetMemberPath(int PackIndex, string ModelName)
        {
            return BrightSky2Content.GetInnerPackMemberPath(ListPackPath[PackIndex], ListPackName[PackIndex], ModelName);
        }

        private void AddRoomPart(GridMapPlacedPart PlacedPart)
        {
            GridRoomPart RoomPart = new GridRoomPart(PlacedPart);
            GridMapTemplate ActiveTemplate = Map.GetTemplate(PlacedPart.TemplateName);
            if (ActiveTemplate == null || DicRoomPart.ContainsKey(PlacedPart.Name))
            {
                return;
            }

            DicRoomPart.Add(PlacedPart.Name, RoomPart);
            DicPartLightByName.Add(PlacedPart.Name, Lights.AddPart(ActiveTemplate, PlacedPart.Name, RoomPart, Matrix.Identity));
            ListRoomPartName.Add(PlacedPart.Name);
            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                GridRoomPiece NewPiece = new GridRoomPiece(RoomPart, ActivePiece, ActivePiece.IsShownAt(Hour));
                RoomPart.ListPiece.Add(NewPiece);
                int PackIndex;
                if (GetModelType(ActivePiece.ModelName, out PackIndex) == GridModelPack.TypeCharacter)
                {
                    ListCharacterPiece.Add(NewPiece);
                }
            }
        }

        /// <summary>
        /// The pack of a piece with motions of its own, inside the map's, such as map/cmn/trn/train.mpk__train_0.pcp/kikan-m.chr.
        /// </summary>
        public string GetCharacterPackPath(GridRoomPiece CharacterPiece)
        {
            int PackIndex;
            GetModelType(CharacterPiece.Piece.ModelName, out PackIndex);
            return BrightSky2Content.GetInnerPackPath(ListPackPath[PackIndex], ListPackName[PackIndex]) + "/" + CharacterPiece.Piece.ModelName;
        }

        private static GridFloorGenerator CreateGenerator(GridRoomScript RoomScript, GridDungeon Dungeon, int FloorNumber, int GenerationFlags,
            int Seed)
        {
            GridFloorGenerator NewGenerator = new GridFloorGenerator(GridPartsTable.CreatePartsInfo(), RoomScript,
                GenerationFlags, FloorNumber, Dungeon.Map.GetRouteBits(FloorNumber), Seed);
            NewGenerator.Build();
            return NewGenerator;
        }

        private void AddMapEvents(List<GridMapEvent> ListMapEvent)
        {
            foreach (GridMapEvent ActiveEvent in ListMapEvent)
            {
                ListEvent.Add(new GridPlacedEvent(ActiveEvent, ActiveEvent.Local, string.Empty, 0, 0));
            }
        }

        /// <summary>
        /// InitObjAnime: the frames of that name of the piece's model, as the model has them.
        /// </summary>
        private void AddAnimation(GridMapAnimation NewAnimation)
        {
            PlacedPartModel AnimatedModel;
            if (!DicPlacedByPiece.TryGetValue(GetRoomPieceKey(NewAnimation.PartName, NewAnimation.PieceName), out AnimatedModel))
            {
                return;
            }

            foreach (Node ActiveNode in GetFrameNodes(NewAnimation.PartName, NewAnimation.PieceName, NewAnimation.FrameName))
            {
                AnimatedModel.AddSwitchNode(NewAnimation.FrameName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                if (IsColoring(NewAnimation))
                {
                    AnimatedModel.SetObjectMaterials(NewAnimation.FrameName, DungeonModelNodes.GetMaterialIndices(ActiveNode));
                }
            }

            ListAnimation.Add(NewAnimation);
            ListAnimatedModel.Add(AnimatedModel);
            ListAnimatedWorld.Add(AnimatedModel.World);
        }

        private List<Node> GetFrameNodes(string PartName, string PieceName, string FrameName)
        {
            GridMapPiece Piece = GetRoomPart(PartName).GetPiece(PieceName).Piece;
            int PackIndex;
            GetModelType(Piece.ModelName, out PackIndex);
            List<Node> ListNode = new List<Node>();
            foreach (Node ActiveNode in LoadModelRoot(GetModelPath(PackIndex, Piece.ModelName)).LogicalNodes)
            {
                if (GetFrameName(ActiveNode.Name) == FrameName)
                {
                    ListNode.Add(ActiveNode);
                }
            }

            return ListNode;
        }

        /// <summary>
        /// Turns a frame of a piece, such as a gate (CFrame::SetRotation).
        /// </summary>
        public void TurnRoomFrame(string PartName, string PieceName, string FrameName, Vector3 Rotation)
        {
            PlacedPartModel TurnedModel;
            if (!DicPlacedByPiece.TryGetValue(GetRoomPieceKey(PartName, PieceName), out TurnedModel))
            {
                return;
            }

            if (!TurnedModel.HasSwitchNode(FrameName))
            {
                foreach (Node ActiveNode in GetFrameNodes(PartName, PieceName, FrameName))
                {
                    TurnedModel.AddSwitchNode(FrameName, ActiveNode.LogicalIndex, ActiveNode.LocalMatrix);
                }
            }

            TurnedModel.SetObjectRotation(FrameName, Rotation);
        }

        /// <summary>
        /// A frame's name without its drawing codes, such as grid1 of grid1--n1.
        /// </summary>
        private static string GetFrameName(string NodeName)
        {
            if (NodeName == null)
            {
                return string.Empty;
            }

            int CodeStart = NodeName.IndexOf(MapFrameCodes.GridCodeSeparator, System.StringComparison.Ordinal);
            if (CodeStart < 0)
            {
                return NodeName;
            }

            return NodeName.Substring(0, CodeStart);
        }

        /// <summary>
        /// A script changes the hour: the map's light, and the pieces that are there at some hours only.
        /// </summary>
        public void SetHour(float NewHour)
        {
            Map.SetHour(NewHour);
            float ShownHour = Map.GetShownHour(NewHour);
            CurrentHour = ShownHour;
            foreach (GridRoomPart ActivePart in DicRoomPart.Values)
            {
                foreach (GridRoomPiece ActivePiece in ActivePart.ListPiece)
                {
                    bool IsInTime = ActivePiece.Piece.IsShownAt(ShownHour);
                    if (IsInTime != ActivePiece.IsInTime)
                    {
                        ActivePiece.IsInTime = IsInTime;
                        PlaceRoomPiece(ActivePiece);
                    }
                }
            }
        }

        /// <summary>
        /// The moving pictures of the map, once a tick.
        /// </summary>
        public void StepTextures()
        {
            Lights.Step();
            foreach (string ActivePath in ListTexturesPath)
            {
                DicTexturesByPath[ActivePath].Step();
            }
        }

        /// <summary>
        /// The moving frames of the map, once a tick. An animation without a frame's name is the whole piece's.
        /// </summary>
        public void StepAnimations()
        {
            for (int A = 0; A < ListAnimation.Count; ++A)
            {
                ListAnimation[A].Step(CurrentHour);
                Vector3 Value = ListAnimation[A].GetValue();
                switch (ListAnimation[A].ValueKind)
                {
                    case GridMapAnimation.ValueKinds.Position:
                        ListAnimatedModel[A].SetObjectOffset(ListAnimation[A].FrameName, Value);
                        break;

                    case GridMapAnimation.ValueKinds.Rotation:
                        ListAnimatedModel[A].SetObjectRotation(ListAnimation[A].FrameName, Value);
                        break;

                    case GridMapAnimation.ValueKinds.Scale:
                        if (ListAnimation[A].FrameName == string.Empty)
                        {
                            ListAnimatedModel[A].World = Matrix.CreateScale(Value) * ListAnimatedWorld[A];
                        }
                        else
                        {
                            ListAnimatedModel[A].SetObjectScale(ListAnimation[A].FrameName, Value);
                        }

                        break;

                    case GridMapAnimation.ValueKinds.Color:
                        ListAnimatedModel[A].SetObjectColor(ListAnimation[A].FrameName, Value);
                        break;

                    case GridMapAnimation.ValueKinds.Alpha:
                        ListAnimatedModel[A].SetObjectAlpha(ListAnimation[A].FrameName, Value.X);
                        break;
                }
            }
        }

        private static string GetRoomPieceKey(string PartName, string PieceName)
        {
            return PartName + "/" + PieceName;
        }

        /// <summary>
        /// _EOH_SYNC_OBJ: a part of the map for a script to move and show, or null when the map lacks it. The same part is given back each time, as a
        /// script leaves it.
        /// </summary>
        public GridRoomPart GetRoomPart(string PartName)
        {
            GridRoomPart RoomPart;
            if (DicRoomPart.TryGetValue(PartName, out RoomPart))
            {
                return RoomPart;
            }

            return null;
        }

        public List<GridRoomPart> GetRoomPartsOfTemplate(string TemplateName)
        {
            List<GridRoomPart> ListPart = new List<GridRoomPart>();
            foreach (string ActiveName in ListRoomPartName)
            {
                if (DicRoomPart[ActiveName].TemplateName == TemplateName)
                {
                    ListPart.Add(DicRoomPart[ActiveName]);
                }
            }

            return ListPart;
        }

        public int GetRoomPartNumber(string PartName)
        {
            return ListRoomPartName.IndexOf(PartName);
        }

        /// <summary>
        /// The name of a part a script holds by its number, or empty.
        /// </summary>
        public string GetRoomPartName(int PartNumber)
        {
            if (PartNumber < 0 || PartNumber >= ListRoomPartName.Count)
            {
                return string.Empty;
            }

            return ListRoomPartName[PartNumber];
        }

        /// <summary>
        /// The name of the template a part a script holds by its number was made from, or empty.
        /// </summary>
        public string GetRoomPartTemplateName(int PartNumber)
        {
            if (PartNumber < 0 || PartNumber >= ListRoomPartName.Count)
            {
                return string.Empty;
            }

            return DicRoomPart[ListRoomPartName[PartNumber]].TemplateName;
        }

        /// <summary>
        /// The model of a piece a script or a monster takes a frame of (CFrame::SearchFrame: the first of that name), and where the frame stands in its
        /// parent; null when the piece is not drawn or has no such frame.
        /// </summary>
        public PlacedPartModel GetFrameModel(GridRoomPiece RoomPiece, string FrameName, out Vector3 OwnPosition)
        {
            OwnPosition = Vector3.Zero;
            PlacedPartModel PieceModel;
            if (!DicPlacedByPiece.TryGetValue(GetRoomPieceKey(RoomPiece.Part.Name, RoomPiece.Piece.Name), out PieceModel))
            {
                return null;
            }

            int PackIndex;
            GetModelType(RoomPiece.Piece.ModelName, out PackIndex);
            DungeonModelNodes Nodes = DungeonModelNodes.Get(GetModelPath(PackIndex, RoomPiece.Piece.ModelName), null);
            for (int N = 0; N < Nodes.ListName.Count; ++N)
            {
                if (GetFrameName(Nodes.ListName[N]) != FrameName)
                {
                    continue;
                }

                OwnPosition = new Vector3(Nodes.ListLocal[N].Translation.X, Nodes.ListLocal[N].Translation.Y, Nodes.ListLocal[N].Translation.Z);
                if (!PieceModel.HasSwitchObject(FrameName))
                {
                    PieceModel.AddSwitchNode(FrameName, Nodes.ListIndex[N], Nodes.ListLocal[N]);
                }

                return PieceModel;
            }

            return null;
        }

        /// <summary>
        /// Puts the pieces a script moved where they are now: the drawn ones' models, and the triangles of the collision ones that are shown.
        /// </summary>
        public void PlaceRoomPart(GridRoomPart RoomPart)
        {
            foreach (GridRoomPiece ActivePiece in RoomPart.ListPiece)
            {
                PlaceRoomPiece(ActivePiece);
            }
        }

        /// <summary>
        /// The parts a fixed camera looks through are not drawn while the view is from it.
        /// </summary>
        public void ClearCameraWay(Vector3 CameraPosition)
        {
            foreach (GridRoomPart ActivePart in DicRoomPart.Values)
            {
                bool IsInWay = ActivePart.GroupName != string.Empty && Map.IsGroupHidden(ActivePart.GroupName, CameraPosition);
                if (IsInWay != ActivePart.IsInCameraWay)
                {
                    ActivePart.IsInCameraWay = IsInWay;
                    PlaceRoomPart(ActivePart);
                }
            }
        }

        /// <summary>
        /// _SET_MAPOBJ_SHOW: a part of the room, or one of its pieces, whichever the room has.
        /// </summary>
        public void ShowRoomPart(string PartName, bool IsShown)
        {
            GridRoomPart RoomPart = GetRoomPart(PartName);
            if (RoomPart != null)
            {
                RoomPart.IsShown = IsShown;
                PlaceRoomPart(RoomPart);
            }
        }

        public void ShowRoomPiece(string PartName, string PieceName, bool IsShown)
        {
            GridRoomPart RoomPart = GetRoomPart(PartName);
            if (RoomPart == null)
            {
                return;
            }

            GridRoomPiece RoomPiece = RoomPart.GetPiece(PieceName);
            if (RoomPiece != null)
            {
                RoomPiece.IsShown = IsShown;
                PlaceRoomPiece(RoomPiece);
            }
        }

        public void PlaceRoomPiece(GridRoomPiece RoomPiece)
        {
            if (!RoomPiece.IsChanged)
            {
                return;
            }

            RoomPiece.PlacedWorld = RoomPiece.GetWorld();
            RoomPiece.IsPlacedShown = RoomPiece.IsDrawn;
            int PackIndex;
            int ModelType = GetModelType(RoomPiece.Piece.ModelName, out PackIndex);
            string PieceKey = GetRoomPieceKey(RoomPiece.Part.Name, RoomPiece.Piece.Name);
            if (ModelType == GridModelPack.TypeDrawn)
            {
                PlaceRoomModel(RoomPiece, PieceKey, GetModelPath(PackIndex, RoomPiece.Piece.ModelName));
                return;
            }

            DungeonCollision PieceCollision = Collision;
            if (ModelType == GridModelPack.TypeCamera)
            {
                PieceCollision = CameraCollision;
            }
            else if (ModelType != GridModelPack.TypeCollision || RoomPiece.Piece.CollisionType != 0)
            {
                return;
            }

            List<CollisionTriangle> ListTriangle;
            if (DicTriangleByPiece.TryGetValue(PieceKey, out ListTriangle))
            {
                PieceCollision.RemoveTriangles(ListTriangle);
                DicTriangleByPiece.Remove(PieceKey);
            }

            DungeonCollisionMesh Mesh = GetMesh(GetMemberPath(PackIndex, RoomPiece.Piece.ModelName));
            if (RoomPiece.IsDrawn && Mesh != null)
            {
                DicTriangleByPiece.Add(PieceKey, PieceCollision.AddRemovableMesh(Mesh, RoomPiece.GetWorld()));
            }
        }

        private void PlaceRoomModel(GridRoomPiece RoomPiece, string PieceKey, string ModelPath)
        {
            PlacedPartModel PlacedModel;
            bool IsPlaced = DicPlacedByPiece.TryGetValue(PieceKey, out PlacedModel);
            if (IsPlaced && RoomPiece.IsDrawn)
            {
                PlacedModel.World = RoomPiece.GetWorld();
                return;
            }

            if (IsPlaced)
            {
                ListPlacedModel.Remove(PlacedModel);
                DicPlacedByPiece.Remove(PieceKey);
                if (Districts != null)
                {
                    Districts.Remove(PlacedModel);
                }
            }

            Animated3DModel PieceModel = GetModel(Device, Content, ModelPath);
            if (RoomPiece.IsDrawn && PieceModel != null)
            {
                PlacedModel = new PlacedPartModel(PieceModel, RoomPiece.GetWorld(), RoomPiece.Part.Position);
                SetPlacedSamples(PlacedModel, ModelPath, RoomPiece.Piece);
                LightPiece(PlacedModel, DicPartLightByName[RoomPiece.Part.Name], RoomPiece.Piece);
                DicPlacedByPiece.Add(PieceKey, PlacedModel);
                ListPlacedModel.Add(PlacedModel);
                if (Districts != null)
                {
                    Districts.Add(PlacedModel, RoomPiece.Part.DistrictName);
                }
            }
        }

        /// <summary>
        /// A part the party placed in the village, or a piece of its river: it takes its place among the map's own under PlacedName.
        /// </summary>
        public void AddEditPart(string PlacedName, string TemplateName, Vector3 Position, float Angle)
        {
            GridMapPlacedPart EditPart = new GridMapPlacedPart(PlacedName, true);
            EditPart.TemplateName = TemplateName;
            EditPart.Position = Position;
            EditPart.Rotation = new Vector3(0f, Angle, 0f);
            AddRoomPart(EditPart);
            PlaceTemplate(Device, Content, TemplateName, PlacedName, EditPart.GetWorld(), 0, 0);
            foreach (GridMapAnimation ActiveAnimation in Map.ListAnimation)
            {
                if (ActiveAnimation.IsOfTemplate && ActiveAnimation.PartName == TemplateName)
                {
                    AddAnimation(new GridMapAnimation(ActiveAnimation, PlacedName));
                }
            }
        }

        /// <summary>
        /// The part is drawn Rise above its place, where its collision and its boxes stay.
        /// </summary>
        public void SetPartRise(string PartName, float Rise)
        {
            foreach (GridRoomPiece ActivePiece in GetRoomPart(PartName).ListPiece)
            {
                PlacedPartModel RisenModel;
                if (DicPlacedByPiece.TryGetValue(GetRoomPieceKey(PartName, ActivePiece.Piece.Name), out RisenModel))
                {
                    RisenModel.World = ActivePiece.PlacedWorld * Matrix.CreateTranslation(0f, Rise, 0f);
                }
            }

            for (int A = 0; A < ListAnimation.Count; ++A)
            {
                if (ListAnimation[A].PartName == PartName)
                {
                    ListAnimatedWorld[A] = ListAnimatedModel[A].World;
                }
            }
        }

        /// <summary>
        /// The river cuts through every part of that template: the garden of the palace also has its ground among the map's own parts.
        /// </summary>
        public void SetGroundTemplate(string TemplateName)
        {
            foreach (GridRoomPart ActivePart in DicRoomPart.Values)
            {
                if (ActivePart.TemplateName != TemplateName)
                {
                    continue;
                }

                foreach (GridRoomPiece ActivePiece in ActivePart.ListPiece)
                {
                    PlacedPartModel GroundModel;
                    if (DicPlacedByPiece.TryGetValue(GetRoomPieceKey(ActivePart.Name, ActivePiece.Piece.Name), out GroundModel) && ListPlacedModel.Remove(GroundModel))
                    {
                        ListGroundModel.Add(GroundModel);
                    }
                }
            }
        }

        /// <summary>
        /// A drawn model of the map's packs by its name, such as the water of the village's river.
        /// </summary>
        public Animated3DModel GetMapModel(string ModelName)
        {
            int PackIndex;
            GetModelType(ModelName, out PackIndex);
            return GetModel(Device, Content, GetModelPath(PackIndex, ModelName));
        }

        /// <summary>
        /// The triangles of a model of the map, or null when the content does not have them.
        /// </summary>
        public DungeonCollisionMesh GetMapMesh(string ModelName)
        {
            int PackIndex;
            GetModelType(ModelName, out PackIndex);
            return GetMesh(GetMemberPath(PackIndex, ModelName));
        }

        /// <summary>
        /// The river of the village makes its sound at each of its cells.
        /// </summary>
        public void SetRiverSounds(List<Vector3> ListWaterPosition)
        {
            for (int S = ListSound.Count - 1; S >= 0; --S)
            {
                if (ListSound[S].PartName == GridPlacedSound.RiverPartName)
                {
                    ListSound.RemoveAt(S);
                }
            }

            foreach (Vector3 ActivePosition in ListWaterPosition)
            {
                ListSound.Add(new GridPlacedSound(ActivePosition));
            }
        }

        /// <summary>
        /// The placed part of that name leaves with its models, its collision, its boxes, its sounds and its moving frames.
        /// </summary>
        public void RemoveEditPart(string PlacedName)
        {
            GridRoomPart EditPart = GetRoomPart(PlacedName);
            if (EditPart == null)
            {
                return;
            }

            EditPart.IsShown = false;
            PlaceRoomPart(EditPart);
            DicRoomPart.Remove(PlacedName);
            Lights.ListPart.Remove(DicPartLightByName[PlacedName]);
            DicPartLightByName.Remove(PlacedName);
            ListRoomPartName.Remove(PlacedName);
            foreach (GridRoomPiece ActivePiece in EditPart.ListPiece)
            {
                ListCharacterPiece.Remove(ActivePiece);
            }

            for (int E = ListEvent.Count - 1; E >= 0; --E)
            {
                if (ListEvent[E].PartName == PlacedName)
                {
                    ListEvent.RemoveAt(E);
                }
            }

            for (int S = ListSubject.Count - 1; S >= 0; --S)
            {
                if (ListSubject[S].PartName == PlacedName)
                {
                    ListSubject.RemoveAt(S);
                }
            }

            for (int S = ListSound.Count - 1; S >= 0; --S)
            {
                if (ListSound[S].PartName == PlacedName)
                {
                    ListSound.RemoveAt(S);
                }
            }

            for (int A = ListAnimation.Count - 1; A >= 0; --A)
            {
                if (ListAnimation[A].PartName == PlacedName)
                {
                    ListAnimation.RemoveAt(A);
                    ListAnimatedModel.RemoveAt(A);
                    ListAnimatedWorld.RemoveAt(A);
                }
            }
        }

        /// <summary>
        /// CEditMap::UpdateHouse: the boards that say nobody lives in a placed house, in the language of the game's texts.
        /// </summary>
        public void ShowVacancy(string PlacedName, bool IsVacant)
        {
            foreach (GridRoomPiece ActivePiece in GetRoomPart(PlacedName).ListPiece)
            {
                if (ActivePiece.Piece.Name.StartsWith(VacancyPieceStart, System.StringComparison.Ordinal))
                {
                    ActivePiece.IsShown = IsVacant && ActivePiece.Piece.Name.StartsWith(EnglishVacancyPieceStart, System.StringComparison.Ordinal);
                    PlaceRoomPiece(ActivePiece);
                }
            }
        }

        /// <summary>
        /// Walls that are not the map's own under a name, such as the ones round a river's cell of a village; no mesh takes the ones of that name away.
        /// </summary>
        public void SetEditWalls(string WallName, DungeonCollisionMesh WallMesh, Matrix World)
        {
            List<CollisionTriangle> ListTriangle;
            if (DicTriangleByPiece.TryGetValue(WallName, out ListTriangle))
            {
                Collision.RemoveTriangles(ListTriangle);
                DicTriangleByPiece.Remove(WallName);
            }

            if (WallMesh != null)
            {
                DicTriangleByPiece.Add(WallName, Collision.AddRemovableMesh(WallMesh, World));
            }
        }

        /// <summary>
        /// CMapParts::SearchPieceColType: the mesh a template is placed in the village by, with its place in the template, or null.
        /// </summary>
        public DungeonCollisionMesh GetPlacingMesh(string TemplateName, out Matrix Local)
        {
            Local = Matrix.Identity;
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate == null)
            {
                return null;
            }

            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                if (ActivePiece.CollisionType == GridModelPack.TypeCollision)
                {
                    int PackIndex;
                    GetModelType(ActivePiece.ModelName, out PackIndex);
                    Local = ActivePiece.Local;
                    return GetMesh(GetMemberPath(PackIndex, ActivePiece.ModelName));
                }
            }

            return null;
        }

        /// <summary>
        /// CMapParts::CreateBoundBox: the bounds of a template's drawn models.
        /// </summary>
        public BoundingBox GetDrawnBounds(string TemplateName)
        {
            BoundingBox DrawnBounds = new BoundingBox(Vector3.Zero, Vector3.Zero);
            bool HasBounds = false;
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate == null)
            {
                return DrawnBounds;
            }

            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                int PackIndex;
                if (GetModelType(ActivePiece.ModelName, out PackIndex) != GridModelPack.TypeDrawn)
                {
                    continue;
                }

                string ModelPath = GetModelPath(PackIndex, ActivePiece.ModelName);
                if (!CheckFile(ModelPath))
                {
                    continue;
                }

                foreach (Node ActiveNode in ModelRoot.Load(ModelPath).LogicalNodes)
                {
                    if (ActiveNode.Mesh == null)
                    {
                        continue;
                    }

                    foreach (MeshPrimitive ActivePrimitive in ActiveNode.Mesh.Primitives)
                    {
                        foreach (System.Numerics.Vector3 ActiveVertex in ActivePrimitive.GetVertexAccessor(PositionAttribute).AsVector3Array())
                        {
                            System.Numerics.Vector3 NodePosition = System.Numerics.Vector3.Transform(ActiveVertex, ActiveNode.WorldMatrix);
                            Vector3 Position = Vector3.Transform(new Vector3(NodePosition.X, NodePosition.Y, NodePosition.Z), ActivePiece.Local);
                            if (!HasBounds)
                            {
                                HasBounds = true;
                                DrawnBounds = new BoundingBox(Position, Position);
                            }

                            DrawnBounds.Min = Vector3.Min(DrawnBounds.Min, Position);
                            DrawnBounds.Max = Vector3.Max(DrawnBounds.Max, Position);
                        }
                    }
                }
            }

            return DrawnBounds;
        }

        /// <summary>
        /// CMap::InScreenFunc: the nearest subject in the middle of a picture, not behind what the picture shows there, or null.
        /// </summary>
        public GridMapSubject GetSubject(Vector3 CameraPosition, Vector3 CameraDirection, float ShownDistance)
        {
            GridMapSubject Nearest = null;
            float NearestDistance = ShownDistance + SubjectDepth;
            foreach (GridPlacedSubject ActiveSubject in ListSubject)
            {
                GridRoomPart SubjectPart = GetRoomPart(ActiveSubject.PartName);
                if (SubjectPart != null && !SubjectPart.IsShown)
                {
                    continue;
                }

                float Distance = ActiveSubject.GetHitDistance(CameraPosition, CameraDirection);
                if (Distance != GridPlacedSubject.NoHit && Distance <= NearestDistance)
                {
                    Nearest = ActiveSubject.Definition;
                    NearestDistance = Distance;
                }
            }

            return Nearest;
        }

        /// <summary>
        /// _FUNC_POINT_SHOW: the event boxes of that name of a part, or of the map itself without a part's name, answer or not.
        /// </summary>
        public void ShowEvent(string PartName, string EventName, bool IsShown)
        {
            foreach (GridPlacedEvent ActiveEvent in ListEvent)
            {
                if (ActiveEvent.PartName == PartName && ActiveEvent.Name == EventName)
                {
                    ActiveEvent.IsShown = IsShown;
                }
            }

            Lights.ShowPoint(PartName, EventName, IsShown);
        }

        /// <summary>
        /// PartsOnOff: a part of the future the village brings back or takes away, or one of its pieces with the part's name before it.
        /// </summary>
        public void ShowFuturePart(string PartAndPiece, bool IsShown)
        {
            string[] ArrayName = PartAndPiece.Split('/');
            GridRoomPart RoomPart = GetRoomPart(ArrayName[0]);
            if (RoomPart == null)
            {
                return;
            }

            if (ArrayName.Length > 1)
            {
                GridRoomPiece RoomPiece = RoomPart.GetPiece(ArrayName[1]);
                if (RoomPiece != null)
                {
                    RoomPiece.IsShown = IsShown;
                    PlaceRoomPiece(RoomPiece);
                }

                return;
            }

            RoomPart.IsShown = IsShown;
            PlaceRoomPart(RoomPart);
            foreach (GridPlacedEvent ActiveEvent in ListEvent)
            {
                if (ActiveEvent.PartName == RoomPart.Name)
                {
                    ActiveEvent.IsShown = IsShown;
                }
            }
        }

        /// <summary>
        /// The template of the part a cell holds, or null.
        /// </summary>
        public GridMapTemplate GetCellTemplate(int Column, int Row)
        {
            int Part = Generator.GetCell(Column, Row).Part;
            if (Part < 0 || Part >= Generator.ListPartsInfo.Count)
            {
                return null;
            }

            return Map.GetTemplate(Generator.ListPartsInfo[Part].Name);
        }

        /// <summary>
        /// GetPlaceParts of _GET_PARTS_ORIGIN and _GET_PARTS_FUNC_POS: the template of the part nearest to a place and its middle, or null on a floor
        /// without parts.
        /// </summary>
        public GridMapTemplate GetNearPart(Vector3 Position, out Vector3 PartPosition)
        {
            GridMapTemplate NearTemplate = null;
            float NearestDistance = 0f;
            PartPosition = Vector3.Zero;
            for (int R = 0; R < Generator.GridHeight; ++R)
            {
                for (int C = 0; C < Generator.GridWidth; ++C)
                {
                    GridMapTemplate ActiveTemplate = GetCellTemplate(C, R);
                    float PartDistance = Vector3.Distance(GetCellCenter(C, R), Position);
                    if (ActiveTemplate != null && (NearTemplate == null || PartDistance < NearestDistance))
                    {
                        NearTemplate = ActiveTemplate;
                        NearestDistance = PartDistance;
                        PartPosition = GetCellCenter(C, R);
                    }
                }
            }

            return NearTemplate;
        }

        /// <summary>
        /// GetAttrStatus: whether a place is out of the floor, past its cells or in a hidden one.
        /// </summary>
        public bool IsOutside(Vector3 Position)
        {
            int Column = GetColumn(Position);
            int Row = GetRow(Position);
            return !Generator.IsInside(Column, Row) || (Generator.GetCell(Column, Row).Attribute & GridRoomLayout.AttributeHidden) != 0;
        }

        public Vector3 GetCellCenter(int Column, int Row)
        {
            return new Vector3(Column * CellWidth, 0f, Row * CellDepth);
        }

        /// <summary>
        /// Every piece of a template at a cell: drawn pieces as part models, collision pieces into the floor's collision. The way in and a part with an
        /// event or a moving frame get a name of their own, the template's and its cell's, so that the event's script can hold them.
        /// </summary>
        private void PlaceTemplate(GraphicsDevice g, ContentManager Content, string TemplateName, int Column, int Row)
        {
            string PlacedName = string.Empty;
            List<GridMapAnimation> ListPartAnimation = new List<GridMapAnimation>();
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate != null)
            {
                string CellName = GetCellPartName(TemplateName, Column, Row);
                foreach (GridMapAnimation ActiveAnimation in Map.ListAnimation)
                {
                    if (ActiveAnimation.IsOfTemplate && ActiveAnimation.PartName == TemplateName)
                    {
                        ListPartAnimation.Add(new GridMapAnimation(ActiveAnimation, CellName));
                    }
                }

                if (ActiveTemplate.ListEvent.Count > 0 || ListPartAnimation.Count > 0 || CellName == WayInPartName)
                {
                    PlacedName = CellName;
                    GridMapPlacedPart CellPart = new GridMapPlacedPart(CellName, true);
                    CellPart.TemplateName = TemplateName;
                    CellPart.Position = GetCellCenter(Column, Row);
                    AddRoomPart(CellPart);
                }
            }

            PlaceTemplate(g, Content, TemplateName, PlacedName, Matrix.CreateTranslation(GetCellCenter(Column, Row)), Column, Row);
            foreach (GridMapAnimation ActiveAnimation in ListPartAnimation)
            {
                AddAnimation(ActiveAnimation);
            }
        }

        private static string GetCellPartName(string TemplateName, int Column, int Row)
        {
            return TemplateName + "," + Column + "," + Row;
        }

        /// <summary>
        /// SetDummyMountain: the valley around the floor, one part at the origin, seen from every cell.
        /// </summary>
        private void PlaceMountain(GraphicsDevice g, ContentManager Content)
        {
            int FirstModel = ListPlacedModel.Count;
            PlaceTemplate(g, Content, GridFloorTree.InnerTreePart, 0, 0);
            for (int M = FirstModel; M < ListPlacedModel.Count; ++M)
            {
                ListGroundModel.Add(ListPlacedModel[M]);
            }

            ListPlacedModel.RemoveRange(FirstModel, ListPlacedModel.Count - FirstModel);
        }

        /// <summary>
        /// PlacedName is the part's own name, or empty for a part no script holds.
        /// </summary>
        private void PlaceTemplate(GraphicsDevice g, ContentManager Content, string TemplateName, string PlacedName, Matrix PartWorld, int Column, int Row)
        {
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate == null)
            {
                ListMissingPath.Add(BrightSky2Content.ModelsPath + ModelPackPath + " PARTS " + TemplateName);
                return;
            }

            GridPartLight PartLight;
            if (!DicPartLightByName.TryGetValue(PlacedName, out PartLight))
            {
                PartLight = Lights.AddPart(ActiveTemplate, PlacedName, null, PartWorld);
            }

            foreach (GridMapEvent ActiveEvent in ActiveTemplate.ListEvent)
            {
                ListEvent.Add(new GridPlacedEvent(ActiveEvent, ActiveEvent.Local * PartWorld, PlacedName, Column, Row));
            }

            foreach (GridMapSubject ActiveSubject in ActiveTemplate.ListSubject)
            {
                ListSubject.Add(new GridPlacedSubject(ActiveSubject, ActiveSubject.Local * PartWorld, PlacedName));
            }

            foreach (GridMapSound ActiveSound in ActiveTemplate.ListSound)
            {
                ListSound.Add(new GridPlacedSound(ActiveSound, PartWorld, PlacedName));
            }

            foreach (Vector3 ActivePoint in ActiveTemplate.ListHealingPoint)
            {
                ListHealingPoint.Add(Vector3.Transform(ActivePoint, PartWorld));
            }

            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                if (!ActivePiece.IsShown || !ActivePiece.IsShownAt(Hour))
                {
                    continue;
                }

                int PackIndex;
                int ModelType = GetModelType(ActivePiece.ModelName, out PackIndex);
                Matrix World = ActivePiece.Local * PartWorld;

                if (ModelType == GridModelPack.TypeDrawn)
                {
                    string ModelPath = GetModelPath(PackIndex, ActivePiece.ModelName);
                    Animated3DModel PieceModel = GetModel(g, Content, ModelPath);
                    if (PieceModel != null)
                    {
                        PlacedPartModel NewPlacedModel = new PlacedPartModel(PieceModel, World, PartWorld.Translation);
                        SetPlacedSamples(NewPlacedModel, ModelPath, ActivePiece);
                        LightPiece(NewPlacedModel, PartLight, ActivePiece);
                        ListPlacedModel.Add(NewPlacedModel);
                        if (PlacedName != string.Empty)
                        {
                            DicPlacedByPiece[GetRoomPieceKey(PlacedName, ActivePiece.Name)] = NewPlacedModel;
                        }
                    }
                }
                else if (ModelType == GridModelPack.TypeCollision && ActivePiece.CollisionType == 0)
                {
                    DungeonCollisionMesh Mesh = GetMesh(GetMemberPath(PackIndex, ActivePiece.ModelName));
                    if (Mesh != null)
                    {
                        PlaceMesh(Collision, Mesh, World, ActivePiece, PlacedName);
                    }
                }
                else if (ModelType == GridModelPack.TypeCamera)
                {
                    DungeonCollisionMesh Mesh = GetMesh(GetMemberPath(PackIndex, ActivePiece.ModelName));
                    if (Mesh != null)
                    {
                        PlaceMesh(CameraCollision, Mesh, World, ActivePiece, PlacedName);
                    }
                }
            }
        }

        private static void LightPiece(PlacedPartModel PieceModel, GridPartLight PartLight, GridMapPiece Piece)
        {
            PartLight.AddBounds(ModelBounds.Get(PieceModel.Model).GetPlaced(Piece.Local));
            PieceModel.SetPieceLight(new GridPieceLight(PartLight));
        }

        /// <summary>
        /// The scripts may take away any of the collision pieces of a part they can hold.
        /// </summary>
        private void PlaceMesh(DungeonCollision PieceCollision, DungeonCollisionMesh Mesh, Matrix World, GridMapPiece ActivePiece, string PlacedName)
        {
            if (PlacedName == string.Empty)
            {
                PieceCollision.AddTriangles(Mesh, World, DungeonCollision.NoPiece);
                return;
            }

            DicTriangleByPiece[GetRoomPieceKey(PlacedName, ActivePiece.Name)] = PieceCollision.AddRemovableMesh(Mesh, World);
        }

        /// <summary>
        /// func_46040's end: the locked door's event gone (_FUNC_POINT_SHOW), what blocked the way and the camera out of it.
        /// </summary>
        public void OpenDoor(GridPlacedEvent DoorEvent, string CollisionPieceName, string CameraPieceName)
        {
            DoorEvent.IsShown = false;
            HidePiece(DoorEvent, CollisionPieceName);
            HidePiece(DoorEvent, CameraPieceName);
        }

        private void HidePiece(GridPlacedEvent PlacedEvent, string PieceName)
        {
            GridRoomPiece RoomPiece = GetRoomPart(PlacedEvent.PartName).GetPiece(PieceName);
            if (RoomPiece != null)
            {
                RoomPiece.IsShown = false;
                PlaceRoomPiece(RoomPiece);
            }
        }

        /// <summary>
        /// The cell of a place on a made floor.
        /// </summary>
        public int GetColumn(Vector3 Position)
        {
            return (int)((Position.X + 0.5f * CellWidth) / CellWidth);
        }

        public int GetRow(Vector3 Position)
        {
            return (int)((Position.Z + 0.5f * CellDepth) / CellDepth);
        }

        /// <summary>
        /// Whether the place is in the cells of the room behind the locked door.
        /// </summary>
        public bool IsInLockedRoom(Vector3 Position)
        {
            int Column = GetColumn(Position);
            int Row = GetRow(Position);
            foreach (GridFloorRoom ActiveRoom in Generator.ListRoom)
            {
                if (ActiveRoom.Number == Generator.LockedRoom && Column >= ActiveRoom.Column && Column < ActiveRoom.Column + ActiveRoom.Width && Row >= ActiveRoom.Row
                    && Row < ActiveRoom.Row + ActiveRoom.Height)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// CMap::PlaceParts of a part the game moves about (the random stone obj01, the broken pieces obj02): the full paths of its drawn
        /// models and its collision meshes, each with its place in the part. Nothing for a part the map lacks.
        /// </summary>
        public void GetPartPieces(string TemplateName, List<string> ListModelPath, List<Matrix> ListModelLocal, List<DungeonCollisionMesh> ListMesh,
            List<Matrix> ListMeshLocal)
        {
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate == null)
            {
                ListMissingPath.Add(BrightSky2Content.ModelsPath + ModelPackPath + " PARTS " + TemplateName);
                return;
            }

            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                if (!ActivePiece.IsShown || !ActivePiece.IsShownAt(Hour))
                {
                    continue;
                }

                int PackIndex;
                int ModelType = GetModelType(ActivePiece.ModelName, out PackIndex);
                if (ModelType == GridModelPack.TypeDrawn)
                {
                    string ModelPath = GetModelPath(PackIndex, ActivePiece.ModelName);
                    if (CheckFile(ModelPath))
                    {
                        ListModelPath.Add(ModelPath);
                        ListModelLocal.Add(ActivePiece.Local);
                    }
                }
                else if (ModelType == GridModelPack.TypeCollision && ActivePiece.CollisionType == 0)
                {
                    DungeonCollisionMesh Mesh = GetMesh(GetMemberPath(PackIndex, ActivePiece.ModelName));
                    if (Mesh != null)
                    {
                        ListMesh.Add(Mesh);
                        ListMeshLocal.Add(ActivePiece.Local);
                    }
                }
            }
        }

        /// <summary>
        /// _EOH_SYNC_OBJ on a piece of an event's part, then _EOH_SET_SHOW or _OBJS_MOVE: the piece of that name drawn Offset from its place
        /// (a hidden piece shows).
        /// </summary>
        public void MovePiece(GridPlacedEvent PlacedEvent, string PieceName, Vector3 Offset)
        {
            GridRoomPiece RoomPiece = GetRoomPart(PlacedEvent.PartName).GetPiece(PieceName);
            if (RoomPiece != null)
            {
                RoomPiece.IsShown = true;
                RoomPiece.Position = RoomPiece.Piece.Position + Offset;
                PlaceRoomPiece(RoomPiece);
            }
        }

        /// <summary>
        /// The type the first .pcp holding a model gives it, as CMap::SearchMDS looks through the map's packs in order.
        /// </summary>
        private int GetModelType(string ModelName, out int PackIndex)
        {
            for (int P = 0; P < ListModelPack.Count; ++P)
            {
                int ModelType = ListModelPack[P].GetModelType(ModelName);
                if (ModelType != GridModelPack.NoType)
                {
                    PackIndex = P;
                    return ModelType;
                }
            }

            PackIndex = 0;
            return GridModelPack.NoType;
        }

        /// <summary>
        /// The player starts in the way in, inside its open side, facing out of the dead end.
        /// </summary>
        private void SetStart()
        {
            if (Generator.WayInCell < 0)
            {
                return;
            }

            int Column = Generator.WayInCell % Generator.GridWidth;
            int Row = Generator.WayInCell / Generator.GridWidth;
            GridFloorCell WayIn = Generator.GetCell(Column, Row);
            float PartRotation = GetWayInRotation(WayIn.Part - GridFloorGenerator.FirstDeadEndPart - GridFloorGenerator.WayInOffset);
            float EventRotation = MathHelper.WrapAngle(PartRotation + MathHelper.PiOver2);
            float Cosine = (float)System.Math.Cos(EventRotation);
            float Sine = (float)System.Math.Sin(EventRotation);
            WayInPosition = GetCellCenter(Column, Row);
            WayInRotation = PartRotation;
            WayInPartName = GetCellPartName(Generator.ListPartsInfo[WayIn.Part].Name, Column, Row);
            StartPosition = WayInPosition + new Vector3(StartEventX * Cosine, 0f, -StartEventX * Sine);
            StartFacing = MathHelper.WrapAngle(EventRotation - MathHelper.PiOver2);
        }

        /// <summary>
        /// xchg_rot_list: the rotation SearchMapEventParts gives way32 to way35.
        /// </summary>
        private static float GetWayInRotation(int WayInIndex)
        {
            switch (WayInIndex)
            {
                case 1:
                    return -MathHelper.PiOver2;

                case 2:
                    return MathHelper.Pi;

                case 3:
                    return MathHelper.PiOver2;

                default:
                    return 0f;
            }
        }

        private Animated3DModel GetModel(GraphicsDevice g, ContentManager Content, string ModelPath)
        {
            Animated3DModel PartModel;
            if (DicModelByPath.TryGetValue(ModelPath, out PartModel))
            {
                if (PartModel == null && !ListMissingPath.Contains(ModelPath))
                {
                    ListMissingPath.Add(ModelPath);
                }

                return PartModel;
            }

            if (!File.Exists(ModelPath))
            {
                ListMissingPath.Add(ModelPath);
                DicModelByPath.Add(ModelPath, null);
                return null;
            }

            ModelRoot Root = LoadModelRoot(ModelPath);
            GridMapTextures MapTextures = GetTextures(ModelPath);
            MapTextures.SetMaterialBlends(Root);
            TownModelLight.AddBackFaces(Root);
            PartModel = new Animated3DModel(g, Content, Root, BrightSkyModelMetadata.Instance, null);
            MapTextures.Dress(PartModel, Root);
            ModelSubtraction.Add(PartModel, Root);
            ModelBounds.Add(PartModel, Root);
            Dictionary<int, ModelMaterialSample> DicDepthSample = GetDepthSamples(Root);
            if (DicDepthSample.Count > 0)
            {
                PartModel.SetMaterialSamples(DicDepthSample);
            }

            DicModelByPath.Add(ModelPath, PartModel);
            return PartModel;
        }

        private ModelRoot LoadModelRoot(string ModelPath)
        {
            List<GridPieceMaterial> ListPainted;
            if (!DicPaintedMaterialByPath.TryGetValue(ModelPath, out ListPainted))
            {
                ListPainted = new List<GridPieceMaterial>();
            }

            return MapFrameCodes.Load(ModelPath, MapFrameCodes.GridCodeSeparator, ListPainted);
        }

        private static Dictionary<int, ModelMaterialSample> GetDepthSamples(ModelRoot Root)
        {
            Dictionary<int, ModelMaterialSample> DicDepthSample = new Dictionary<int, ModelMaterialSample>();
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                if (BrightSkyModelMetadata.IsBlendedWithDepth(ActiveMaterial))
                {
                    DicDepthSample.Add(ActiveMaterial.LogicalIndex, new ModelMaterialSample(null, Vector2.Zero, 1f, false, true));
                }
            }

            return DicDepthSample;
        }

        private void SetPlacedSamples(PlacedPartModel PlacedModel, string ModelPath, GridMapPiece Piece)
        {
            if (!PlacedModel.HasSubtraction && !ListColoredModelPath.Contains(ModelPath))
            {
                if (Piece.ListMaterial.Count > 0)
                {
                    PlacedModel.DicMaterialSample = GetPieceSamples(PlacedModel.Model, ModelPath, Piece, null, Vector3.One);
                }

                return;
            }

            Dictionary<int, ModelMaterialSample> DicSharedSample;
            if (!DicSharedSampleByPath.TryGetValue(ModelPath, out DicSharedSample))
            {
                DicSharedSample = GetPieceSamples(PlacedModel.Model, ModelPath, Piece, null, Vector3.One);
                DicSharedSampleByPath.Add(ModelPath, DicSharedSample);
            }

            PlacedModel.DicMaterialSample = DicSharedSample;
        }

        private static bool IsColoring(GridMapAnimation Animation)
        {
            return Animation.ValueKind == GridMapAnimation.ValueKinds.Color || Animation.ValueKind == GridMapAnimation.ValueKinds.Alpha;
        }

        private GridMapTemplate GetAnimatedTemplate(GridMapAnimation Animation)
        {
            if (Animation.IsOfTemplate)
            {
                return Map.GetTemplate(Animation.PartName);
            }

            foreach (GridMapPlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Name == Animation.PartName)
                {
                    return Map.GetTemplate(ActivePart.TemplateName);
                }
            }

            return null;
        }

        /// <summary>
        /// The frames PIECE_MATERIAL or an animation colours in each model of the map's packs.
        /// </summary>
        private void ReadPaintedMaterials()
        {
            foreach (GridMapTemplate ActiveTemplate in Map.DicTemplateByName.Values)
            {
                foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
                {
                    int PackIndex;
                    if (ActivePiece.ListMaterial.Count == 0 || GetModelType(ActivePiece.ModelName, out PackIndex) != GridModelPack.TypeDrawn)
                    {
                        continue;
                    }

                    DicPaintedMaterialByPath[GetModelPath(PackIndex, ActivePiece.ModelName)] = ActivePiece.ListMaterial;
                }
            }

            foreach (GridMapAnimation ActiveAnimation in Map.ListAnimation)
            {
                GridMapTemplate ActiveTemplate = GetAnimatedTemplate(ActiveAnimation);
                if (IsColoring(ActiveAnimation) && ActiveTemplate != null)
                {
                    AddColoredFrame(ActiveTemplate, ActiveAnimation);
                }
            }
        }

        private void AddColoredFrame(GridMapTemplate Template, GridMapAnimation ColorAnimation)
        {
            foreach (GridMapPiece ActivePiece in Template.ListPiece)
            {
                int PackIndex;
                if (ActivePiece.Name != ColorAnimation.PieceName || GetModelType(ActivePiece.ModelName, out PackIndex) != GridModelPack.TypeDrawn)
                {
                    continue;
                }

                string ModelPath = GetModelPath(PackIndex, ActivePiece.ModelName);
                if (!ListColoredModelPath.Contains(ModelPath))
                {
                    ListColoredModelPath.Add(ModelPath);
                }

                List<GridPieceMaterial> ListColored = new List<GridPieceMaterial>();
                List<GridPieceMaterial> ListPainted;
                if (DicPaintedMaterialByPath.TryGetValue(ModelPath, out ListPainted))
                {
                    ListColored.AddRange(ListPainted);
                }

                bool IsKnown = false;
                foreach (GridPieceMaterial ActiveMaterial in ListColored)
                {
                    IsKnown = IsKnown || ActiveMaterial.FrameName == ColorAnimation.FrameName;
                }

                if (!IsKnown)
                {
                    ListColored.Add(new GridPieceMaterial(ColorAnimation.FrameName, 0, Vector3.One, GridPieceMaterial.NoPaintSlot));
                    DicPaintedMaterialByPath[ModelPath] = ListColored;
                }
            }
        }

        /// <summary>
        /// What a piece's materials look like with the part's paints (null for none) and a light over them.
        /// </summary>
        private Dictionary<int, ModelMaterialSample> GetPieceSamples(Animated3DModel PieceModel, string ModelPath, GridMapPiece Piece, int[] ArrayPaint, Vector3 Light)
        {
            Dictionary<int, ModelMaterialSample> DicOwnSample;
            if (!DicOwnSampleByPath.TryGetValue(ModelPath, out DicOwnSample))
            {
                ModelRoot Root = LoadModelRoot(ModelPath);
                GetTextures(ModelPath).SetMaterialBlends(Root);
                DicOwnSample = GetDepthSamples(Root);
                DicOwnSampleByPath.Add(ModelPath, DicOwnSample);
            }

            Dictionary<int, ModelMaterialSample> DicSample = new Dictionary<int, ModelMaterialSample>();
            for (int M = 0; M < PieceModel.Definition.Materials.Count; ++M)
            {
                Vector3 MaterialColor = Light;
                foreach (GridPieceMaterial ActiveMaterial in Piece.ListMaterial)
                {
                    if (ActiveMaterial.IsMaterial(PieceModel.Definition.Materials[M].Name))
                    {
                        MaterialColor *= GetMaterialColor(ActiveMaterial, ArrayPaint);
                        break;
                    }
                }

                ModelMaterialSample Sample;
                if (!DicOwnSample.TryGetValue(M, out Sample))
                {
                    Sample = new ModelMaterialSample(Vector3.One);
                }

                DicSample.Add(M, Sample.MultiplyColor(MaterialColor));
            }

            return DicSample;
        }

        private static Vector3 GetMaterialColor(GridPieceMaterial Material, int[] ArrayPaint)
        {
            if (ArrayPaint == null || Material.PaintSlot < 0 || Material.PaintSlot >= ArrayPaint.Length || ArrayPaint[Material.PaintSlot] == VillagePlacedPart.NoPaint)
            {
                return Material.Color;
            }

            return VillagePaint.ArrayPaint[ArrayPaint[Material.PaintSlot]].Color;
        }

        /// <summary>
        /// CEditParts::UpdateColor: the paints of a placed part, under the light it has while the party points at it.
        /// </summary>
        public void PaintEditPart(string PlacedName, int[] ArrayPaint, Vector3 Light)
        {
            foreach (GridRoomPiece ActivePiece in GetRoomPart(PlacedName).ListPiece)
            {
                PlacedPartModel PlacedModel;
                if (DicPlacedByPiece.TryGetValue(GetRoomPieceKey(PlacedName, ActivePiece.Piece.Name), out PlacedModel))
                {
                    int PackIndex;
                    GetModelType(ActivePiece.Piece.ModelName, out PackIndex);
                    PlacedModel.DicMaterialSample = GetPieceSamples(PlacedModel.Model, GetModelPath(PackIndex, ActivePiece.Piece.ModelName), ActivePiece.Piece,
                        ArrayPaint, Light);
                }
            }
        }

        /// <summary>
        /// The drawn pieces of a template the party holds, in its own colours under Light.
        /// </summary>
        public List<PlacedPartModel> GetTemplateModels(string TemplateName, Vector3 Light)
        {
            List<PlacedPartModel> ListTemplateModel = new List<PlacedPartModel>();
            foreach (GridMapPiece ActivePiece in Map.GetTemplate(TemplateName).ListPiece)
            {
                int PackIndex;
                if (!ActivePiece.IsShown || !ActivePiece.IsShownAt(Hour) || GetModelType(ActivePiece.ModelName, out PackIndex) != GridModelPack.TypeDrawn)
                {
                    continue;
                }

                string ModelPath = GetModelPath(PackIndex, ActivePiece.ModelName);
                Animated3DModel PieceModel = GetModel(Device, Content, ModelPath);
                if (PieceModel != null)
                {
                    PlacedPartModel PieceView = new PlacedPartModel(PieceModel, ActivePiece.Local, Vector3.Zero);
                    PieceView.DicMaterialSample = GetPieceSamples(PieceModel, ModelPath, ActivePiece, null, Light);
                    PieceView.SetPieceLight(new GridPieceLight(Lights.BareLight));
                    ListTemplateModel.Add(PieceView);
                }
            }

            return ListTemplateModel;
        }

        /// <summary>
        /// The meshes of one kind of a template that is never placed, such as the walls the village's building checks (geo_check).
        /// </summary>
        public DungeonCollision GetTemplateCollision(string TemplateName, int ModelType)
        {
            float Origin = -RoomCellSize * TemplateCellCount * 0.5f;
            DungeonCollision TemplateCollision = new DungeonCollision(Origin, Origin, RoomCellSize, TemplateCellCount, TemplateCellCount);
            foreach (GridMapPiece ActivePiece in Map.GetTemplate(TemplateName).ListPiece)
            {
                int PackIndex;
                if (GetModelType(ActivePiece.ModelName, out PackIndex) == ModelType)
                {
                    TemplateCollision.AddTriangles(GetMesh(GetMemberPath(PackIndex, ActivePiece.ModelName)), ActivePiece.Local, DungeonCollision.NoPiece);
                }
            }

            return TemplateCollision;
        }

        private DungeonCollisionMesh GetMesh(string MeshPath)
        {
            DungeonCollisionMesh Mesh;
            if (DicMeshByPath.TryGetValue(MeshPath, out Mesh))
            {
                return Mesh;
            }

            if (!CheckFile(MeshPath))
            {
                DicMeshByPath.Add(MeshPath, null);
                return null;
            }

            Mesh = GridCollisionMesh.Read(MeshPath);
            DicMeshByPath.Add(MeshPath, Mesh);
            return Mesh;
        }

        private bool CheckFile(string FilePath)
        {
            if (File.Exists(FilePath))
            {
                return true;
            }

            ListMissingPath.Add(FilePath);
            return false;
        }

        /// <summary>
        /// The game's text files are Shift-JIS. Every byte that matters to the parser (names, numbers, quotes, commas and semicolons) is ASCII,
        /// and no Shift-JIS character uses those bytes, so reading them as Latin-1 keeps every statement whole.
        /// </summary>
        public static string ReadText(string FilePath)
        {
            return LatinText.Encoding.GetString(File.ReadAllBytes(FilePath));
        }

        /// <summary>
        /// A file whose texts are shown to the player, with the game's own characters in them.
        /// </summary>
        public static string ReadShownText(string FilePath)
        {
            return CodePagesEncodingProvider.Instance.GetEncoding(ShiftJisCodePage).GetString(File.ReadAllBytes(FilePath));
        }

        /// <summary>
        /// The solid parts of every model come before the first blended one, which the solid parts of a model drawn later would otherwise cover.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 ViewCenter)
        {
            Lights.StartPicture();
            ListBlendedModel.Clear();
            ListSubtractedModel.Clear();
            foreach (PlacedPartModel ActiveGroundModel in ListGroundModel)
            {
                ActiveGroundModel.Draw(g, gameTime, ModelEffect, View, Projection);
            }

            if (RiverView != null && RiverView.HasRiver)
            {
                RiverView.DrawHoles(g, View, Projection);
            }

            if (Districts != null)
            {
                Districts.SetEye(Matrix.Invert(View).Translation);
            }

            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                Vector3 Difference = ActivePlacedModel.CellCenter - ViewCenter;
                if (Difference.X * Difference.X + Difference.Z * Difference.Z > ShownDistance * ShownDistance)
                {
                    continue;
                }

                // A node a script or an animation moved can stand out of the model's own bounds.
                if (!ActivePlacedModel.HasHiddenNodes && !ModelBounds.Get(ActivePlacedModel.Model).IsInView(ActivePlacedModel.World, View, Projection))
                {
                    continue;
                }

                if (Districts != null && !Districts.IsDrawn(ActivePlacedModel))
                {
                    continue;
                }

                if (ActivePlacedModel.DrawStage(g, ModelEffect, View, Projection, Animated3DModel.DrawStages.Solid))
                {
                    ListBlendedModel.Add(ActivePlacedModel);
                }

                if (ActivePlacedModel.HasSubtraction)
                {
                    ListSubtractedModel.Add(ActivePlacedModel);
                }
            }

            foreach (PlacedPartModel ActiveBlendedModel in ListBlendedModel)
            {
                ActiveBlendedModel.DrawStage(g, ModelEffect, View, Projection, Animated3DModel.DrawStages.Blended);
            }

            if (ListSubtractedModel.Count == 0)
            {
                return;
            }

            SubtractionInversion.Draw(g);
            foreach (PlacedPartModel ActiveSubtractedModel in ListSubtractedModel)
            {
                ActiveSubtractedModel.DrawSubtracted(g, ModelEffect, View, Projection);
            }

            SubtractionInversion.Draw(g);
        }
    }
}
