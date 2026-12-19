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
        /// Cells farther than this from the view are not drawn: FAR_CLIP 1300 in the floor's templates.
        /// </summary>
        public const float DrawDistance = 1300f;

        /// <summary>
        /// The map is shown at noon until the floor keeps its own hour.
        /// </summary>
        public const int ShownHour = 12;

        /// <summary>
        /// The collision grid reaches past the floor's by the two rings of border trees.
        /// </summary>
        private const int BorderCellCount = 2;

        /// <summary>
        /// Where d01's floor start (program 1010) puts the player: the event's frame stands on the way in part (_GET_DUN_WORLD_COORD kind 2),
        /// turned by the part's rotation plus a quarter turn, and the player stands at -175 on its X axis turned by minus a quarter turn
        /// (_EOH_SET_POS, _EOH_SET_ROT). That is 175 from the part's center through its open side, facing out of it.
        /// </summary>
        private const float StartEventX = -175f;

        public readonly GridFloorGenerator Generator;
        public readonly GridMapScript Map;
        public readonly DungeonCollision Collision;
        public readonly DungeonCollision CameraCollision;
        public readonly List<PlacedPartModel> ListPlacedModel;

        /// <summary>
        /// The event boxes of the placed templates, such as each way on's gate (event 300).
        /// </summary>
        public readonly List<GridPlacedEvent> ListEvent;
        public readonly List<string> ListMissingPath;
        public readonly float CellWidth;
        public readonly float CellDepth;
        public Vector3 StartPosition;
        public float StartFacing;

        private readonly string ModelPackPath;
        private readonly List<GridModelPack> ListModelPack;
        private readonly Dictionary<string, Animated3DModel> DicModelByPath;
        private readonly Dictionary<string, DungeonCollisionMesh> DicMeshByPath;
        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;

        /// <summary>
        /// FloorFolder and FloorName name the floor's library map, such as map/d/d01/f01 and d01f01. The part models come from DicModelByPath and
        /// the collision meshes from DicMeshByPath, which the screen keeps for every floor.
        /// </summary>
        public GridFloor(GraphicsDevice g, ContentManager Content, string FloorFolder, string FloorName, GridRoomScript RoomScript, int GenerationFlags,
            int FloorNumber, int Seed, Dictionary<string, Animated3DModel> DicModelByPath, Dictionary<string, DungeonCollisionMesh> DicMeshByPath)
        {
            this.DicModelByPath = DicModelByPath;
            this.DicMeshByPath = DicMeshByPath;
            Device = g;
            this.Content = Content;
            ListPlacedModel = new List<PlacedPartModel>();
            ListEvent = new List<GridPlacedEvent>();
            ListMissingPath = new List<string>();
            ListModelPack = new List<GridModelPack>();
            ModelPackPath = BrightSky2Content.GetFloorModelPackPath(FloorFolder, FloorName);
            CellWidth = RoomScript.CellWidth;
            CellDepth = RoomScript.CellDepth;
            StartPosition = Vector3.Zero;
            StartFacing = 0f;

            Generator = new GridFloorGenerator(GridPartsTable.CreatePartsInfo(), RoomScript, GenerationFlags, FloorNumber, GridFloorGenerator.RouteNormal, Seed);
            Generator.Build();

            string MapPath = BrightSky2Content.GetFloorMapPath(FloorFolder, FloorName);
            if (CheckFile(MapPath))
            {
                Map = GridMapScript.Parse(ReadText(MapPath));
            }
            else
            {
                Map = new GridMapScript();
            }

            foreach (string ModelPackName in Map.ListModelPack)
            {
                string PackInfoPath = BrightSky2Content.GetInnerPackMemberPath(ModelPackPath, ModelPackName, BrightSky2Content.PackInfoName);
                if (CheckFile(PackInfoPath))
                {
                    ListModelPack.Add(GridModelPack.Parse(ReadText(PackInfoPath)));
                }
                else
                {
                    ListModelPack.Add(new GridModelPack());
                }
            }

            float CellSize = System.Math.Max(CellWidth, CellDepth);
            int ColumnCount = Generator.GridWidth + BorderCellCount * 2;
            int RowCount = Generator.GridHeight + BorderCellCount * 2;
            Collision = new DungeonCollision(-BorderCellCount * CellWidth, -BorderCellCount * CellDepth, CellSize, ColumnCount, RowCount);
            CameraCollision = new DungeonCollision(-BorderCellCount * CellWidth, -BorderCellCount * CellDepth, CellSize, ColumnCount, RowCount);

            for (int R = 0; R < Generator.GridHeight; ++R)
            {
                for (int C = 0; C < Generator.GridWidth; ++C)
                {
                    GridFloorCell ActiveCell = Generator.GetCell(C, R);
                    if (ActiveCell.Part < 0 || ActiveCell.Part >= Generator.ListPartsInfo.Count)
                    {
                        continue;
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

            SetStart();
        }

        public Vector3 GetCellCenter(int Column, int Row)
        {
            return new Vector3(Column * CellWidth, 0f, Row * CellDepth);
        }

        /// <summary>
        /// Every piece of a template at a cell: drawn pieces as part models, collision pieces into the floor's collision.
        /// </summary>
        private void PlaceTemplate(GraphicsDevice g, ContentManager Content, string TemplateName, int Column, int Row)
        {
            GridMapTemplate ActiveTemplate = Map.GetTemplate(TemplateName);
            if (ActiveTemplate == null)
            {
                ListMissingPath.Add(BrightSky2Content.ModelsPath + ModelPackPath + " PARTS " + TemplateName);
                return;
            }

            Vector3 CellCenter = GetCellCenter(Column, Row);
            Matrix CellWorld = Matrix.CreateTranslation(CellCenter);
            foreach (GridMapEvent ActiveEvent in ActiveTemplate.ListEvent)
            {
                ListEvent.Add(new GridPlacedEvent(ActiveEvent.EventNumber, ActiveEvent.Local * CellWorld, TemplateName, Column, Row));
            }

            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                if (!ActivePiece.IsShown || !ActivePiece.IsShownAt(ShownHour))
                {
                    continue;
                }

                int PackIndex;
                int ModelType = GetModelType(ActivePiece.ModelName, out PackIndex);
                Matrix World = ActivePiece.Local * CellWorld;

                if (ModelType == GridModelPack.TypeDrawn)
                {
                    string ModelPath = BrightSky2Content.GetInnerPackModelPath(ModelPackPath, Map.ListModelPack[PackIndex], ActivePiece.ModelName);
                    Animated3DModel PieceModel = GetModel(g, Content, ModelPath);
                    if (PieceModel != null)
                    {
                        ListPlacedModel.Add(new PlacedPartModel(PieceModel, World, CellCenter));
                    }
                }
                else if (ModelType == GridModelPack.TypeCollision && ActivePiece.CollisionType == 0)
                {
                    DungeonCollisionMesh Mesh = GetMesh(BrightSky2Content.GetInnerPackMemberPath(ModelPackPath, Map.ListModelPack[PackIndex], ActivePiece.ModelName));
                    if (Mesh != null)
                    {
                        Collision.AddTriangles(Mesh, World, DungeonCollision.NoPiece);
                    }
                }
                else if (ModelType == GridModelPack.TypeCamera)
                {
                    DungeonCollisionMesh Mesh = GetMesh(BrightSky2Content.GetInnerPackMemberPath(ModelPackPath, Map.ListModelPack[PackIndex], ActivePiece.ModelName));
                    if (Mesh != null)
                    {
                        CameraCollision.AddTriangles(Mesh, World, DungeonCollision.NoPiece);
                    }
                }
            }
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
                if (!ActivePiece.IsShown || !ActivePiece.IsShownAt(ShownHour))
                {
                    continue;
                }

                int PackIndex;
                int ModelType = GetModelType(ActivePiece.ModelName, out PackIndex);
                if (ModelType == GridModelPack.TypeDrawn)
                {
                    string ModelPath = BrightSky2Content.GetInnerPackModelPath(ModelPackPath, Map.ListModelPack[PackIndex], ActivePiece.ModelName);
                    if (CheckFile(ModelPath))
                    {
                        ListModelPath.Add(ModelPath);
                        ListModelLocal.Add(ActivePiece.Local);
                    }
                }
                else if (ModelType == GridModelPack.TypeCollision && ActivePiece.CollisionType == 0)
                {
                    DungeonCollisionMesh Mesh = GetMesh(BrightSky2Content.GetInnerPackMemberPath(ModelPackPath, Map.ListModelPack[PackIndex], ActivePiece.ModelName));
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
        /// (a hidden piece shows), in place of the model it had. Returns the piece's new placed model, or null when the part has no such piece.
        /// </summary>
        public PlacedPartModel MovePiece(GridPlacedEvent PlacedEvent, string PieceName, Vector3 Offset)
        {
            GridMapTemplate ActiveTemplate = Map.GetTemplate(PlacedEvent.TemplateName);
            if (ActiveTemplate == null)
            {
                return null;
            }

            GridMapPiece Piece = null;
            foreach (GridMapPiece ActivePiece in ActiveTemplate.ListPiece)
            {
                if (Piece == null && ActivePiece.Name == PieceName)
                {
                    Piece = ActivePiece;
                }
            }

            int PackIndex;
            if (Piece == null || GetModelType(Piece.ModelName, out PackIndex) != GridModelPack.TypeDrawn)
            {
                return null;
            }

            Animated3DModel PieceModel = GetModel(Device, Content, BrightSky2Content.GetInnerPackModelPath(ModelPackPath, Map.ListModelPack[PackIndex], Piece.ModelName));
            if (PieceModel == null)
            {
                return null;
            }

            Vector3 CellCenter = GetCellCenter(PlacedEvent.Column, PlacedEvent.Row);
            for (int P = ListPlacedModel.Count - 1; P >= 0; --P)
            {
                if (ListPlacedModel[P].Model == PieceModel && ListPlacedModel[P].CellCenter == CellCenter)
                {
                    ListPlacedModel.RemoveAt(P);
                }
            }

            PlacedPartModel NewModel = new PlacedPartModel(PieceModel, Piece.Local * Matrix.CreateTranslation(CellCenter + Offset), CellCenter);
            ListPlacedModel.Add(NewModel);
            return NewModel;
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
            StartPosition = GetCellCenter(Column, Row) + new Vector3(StartEventX * Cosine, 0f, -StartEventX * Sine);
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

            PartModel = new Animated3DModel(g, Content, ModelRoot.Load(ModelPath), BrightSkyModelMetadata.Instance, null);
            DicModelByPath.Add(ModelPath, PartModel);
            return PartModel;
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
        private static string ReadText(string FilePath)
        {
            return Encoding.Latin1.GetString(File.ReadAllBytes(FilePath));
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, Vector3 ViewCenter)
        {
            foreach (PlacedPartModel ActivePlacedModel in ListPlacedModel)
            {
                Vector3 Difference = ActivePlacedModel.CellCenter - ViewCenter;
                if (Difference.X * Difference.X + Difference.Z * Difference.Z > DrawDistance * DrawDistance)
                {
                    continue;
                }

                ActivePlacedModel.Model.Draw(g, gameTime, ModelEffect, View, Projection, ActivePlacedModel.World);
            }
        }
    }
}
