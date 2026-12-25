using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Vehicle;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Rendering;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Map3DDrawable : ILayerHolderDrawable
    {

        const float CameraHeight = 700;
        const float CameraDistance = 500;
        const float TileModelSize = 39.3701f;
        const float CreatureOffsetInNativeUnits = 8;
        const float CreatureVisibleRadiusInTiles = 3;
        // From the top of a sprite to the middle of its enchantment icon.
        const float SpriteEnchantGapInTiles = 0.16f;
        const float SameColumnWidth = 1;

        private SorcererStreetMap Map;

        private Effect MapEffect;
        private Effect ColorEffect;
        private BasicEffect PolygonEffect;
        private Texture2D sprCursor;
        private Tile3D CreatureMarker;
        private List<Tile3D> ListEditorCursorFace;

        private Dictionary<Texture2D, Tile3DHolder> DicTileBorder;
        private List<Tile3DHolder> ListTileBorderHolder;
        private List<DrawableTile> ListIgnoredTerrain;

        private Dictionary<Vector4, List<Tile3D>> DicDrawablePointPerColor;
        private List<Tile3D> ListPathArrow;
        private Dictionary<string, Vector3> DicDamageNumberByPosition;
        private Dictionary<string, SceneryModel> DicTileModelByPath;
        private Dictionary<string, Animated3DModel> DicCreatureModelByPath;
        private List<PlacedTileModel> ListPlacedTileModel;
        private Dictionary<TerrainSorcererStreet, PlacedTileModel> DicPlacedArrowByPathSwitch;
        private SceneryModelDrawBatch TileModelBatch;
        private AlphaTestEffect TileModelEffect;
        private bool IsBoardRebuildPending;

        protected Point MapSize
        {
            get
            {
                return Map.MapSize;
            }
        }
        private Camera3D Camera => Map.Camera3D;

        public Map3DDrawable(SorcererStreetMap Map, LayerHolderSorcererStreet LayerManager, GraphicsDevice g)
        {
            ListIgnoredTerrain = new List<DrawableTile>();
            DicTileModelByPath = new Dictionary<string, SceneryModel>();
            DicCreatureModelByPath = new Dictionary<string, Animated3DModel>();
            ListPlacedTileModel = new List<PlacedTileModel>();
            DicPlacedArrowByPathSwitch = new Dictionary<TerrainSorcererStreet, PlacedTileModel>();
            DicTileBorder = new Dictionary<Texture2D, Tile3DHolder>();
            ListTileBorderHolder = new List<Tile3DHolder>();
            this.Map = Map;
            sprCursor = Map.sprCursor;
            CreatureMarker = Terrain3D.CreateTile3D(0, new Vector3(-Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0),
                new Vector3(-Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), Map.TileSize, Point.Zero, Map.TileSize.X, Map.TileSize.Y, 0);
            ListEditorCursorFace = new List<Tile3D>();

            DicDrawablePointPerColor = new Dictionary<Vector4, List<Tile3D>>();
            ListPathArrow = new List<Tile3D>();
            DicDamageNumberByPosition = new Dictionary<string, Vector3>();

            if (!Map.IsServer)
            {
                MapEffect = Map.Content.Load<Effect>("Shaders/Default Shader 3D Flat Linear");
                ColorEffect = Map.Content.Load<Effect>("Shaders/Color Only");
                ColorEffect.Parameters["t0"].SetValue(GameScreen.sprPixel);

                PolygonEffect = new BasicEffect(g);
                TileModelBatch = new SceneryModelDrawBatch(g);
                TileModelEffect = new AlphaTestEffect(g);

                PolygonEffect.TextureEnabled = true;

                float aspectRatio = g.Viewport.Width / (float)g.Viewport.Height;

                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, aspectRatio, 1, 10000);
                PolygonEffect.Projection = Projection;

                PolygonEffect.World = Matrix.Identity;
                PolygonEffect.View = Matrix.Identity;

                MapEffect.Parameters["TextureAlpha"].SetValue(1f);
                MapEffect.Parameters["World"].SetValue(Matrix.Transpose(PolygonEffect.World));

                Matrix worldInverse = Matrix.Invert(PolygonEffect.World);

                MapEffect.Parameters["WorldInverseTranspose"].SetValue(worldInverse);

                CreateMap(Map, LayerManager);
            }

            if (Map.IsEditor)
            {
                Map.CursorPosition.X = Map.MapSize.X / 2;
                Map.CursorPosition.Y = Map.MapSize.Y / 2;
                Map.CursorPosition.Z = (LayerManager.ListLayer.Count - 1) / 2;
            }
        }

        private void CreateMap(SorcererStreetMap Map, LayerHolderSorcererStreet LayerManager)
        {
            foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
            {
                BorderHolder.Unload();
            }

            DicTileBorder.Clear();
            ListTileBorderHolder.Clear();

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                CreateMap(Map, LayerManager.ListLayer[L], L);
            }

            foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
            {
                BorderHolder.Finish(GameScreen.GraphicsDevice);
            }

            CreateTileModels(Map, LayerManager);
        }

        private void CreateTileModels(SorcererStreetMap Map, LayerHolderSorcererStreet LayerManager)
        {
            ListPlacedTileModel.Clear();
            DicPlacedArrowByPathSwitch.Clear();

            float TileModelScale = Map.TileSize.X / TileModelSize;

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                MapLayer ActiveLayer = LayerManager.ListLayer[L];
                if (!ActiveLayer.IsVisible)
                {
                    continue;
                }

                for (int X = 0; X < Map.MapSize.X; ++X)
                {
                    for (int Y = 0; Y < Map.MapSize.Y; ++Y)
                    {
                        TerrainSorcererStreet ActiveTerrain = ActiveLayer.ArrayTerrain[X, Y];
                        if (ActiveTerrain.TerrainTypeIndex == 0)
                        {
                            continue;
                        }

                        float TerrainHeight = (ActiveTerrain.Height + L) * Map.LayerHeight;
                        Matrix World = Matrix.CreateScale(TileModelScale) * Matrix.CreateTranslation(X * Map.TileSize.X + Map.TileSize.X / 2f, TerrainHeight, Y * Map.TileSize.Y + Map.TileSize.Y / 2f);

                        float Opacity = 1f;
                        if (ListIgnoredTerrain.Contains(ActiveLayer.ArrayTile[X, Y]))
                        {
                            Opacity = 0.5f;
                        }

                        string TilesetName = Map.ListTilesetPreset[ActiveLayer.ArrayTile[X, Y].TilesetIndex].RelativePath;
                        foreach (string TileModelPath in Map.TerrainHolder.GetTileModelPaths(TilesetName, Map.TerrainHolder.ListTerrainType[ActiveTerrain.TerrainTypeIndex]))
                        {
                            ListPlacedTileModel.Add(new PlacedTileModel(GetTileModel(Map, TileModelPath), World, Opacity, L));
                        }

                        if (ActiveTerrain.GetOpenDirection(Map) != UnitMapComponent.DirectionNone)
                        {
                            DicPlacedArrowByPathSwitch.Add(ActiveTerrain, new PlacedTileModel(GetTileModel(Map, PathSwitchTerrain.ArrowModelPath), World, Opacity, L));
                        }
                    }
                }
            }
        }

        private SceneryModel GetTileModel(SorcererStreetMap Map, string TileModelPath)
        {
            SceneryModel TileModel;
            if (DicTileModelByPath.TryGetValue(TileModelPath, out TileModel))
            {
                return TileModel;
            }

            TileModel = new SceneryModel(GameScreen.GraphicsDevice, ContentPaths.GetReadPath("Content/" + TileModelPath), Map.GetModelLighting());
            DicTileModelByPath.Add(TileModelPath, TileModel);
            return TileModel;
        }

        public void PreloadCreatureModels()
        {
            List<SorcererStreetUnit> ListCreaturePiece = new List<SorcererStreetUnit>();
            foreach (Player BookOwner in Map.ListPlayer)
            {
                for (int C = 0; C < BookOwner.ListCardInDeck.Count; C++)
                {
                    CreatureCard BookCreature = BookOwner.GetCreatureInDeck(C);
                    if (BookCreature != null)
                    {
                        ListCreaturePiece.Add(BookCreature.GamePiece);
                    }
                }
            }

            // Every file starts being read before the first model is made, so the processors decode them side by side.
            ModelLibrary CreatureLibrary = new ModelLibrary();
            foreach (SorcererStreetUnit CreaturePiece in ListCreaturePiece)
            {
                CreatureLibrary.Read(CreaturePiece.GltfPath);
            }

            foreach (SorcererStreetUnit CreaturePiece in ListCreaturePiece)
            {
                if (!DicCreatureModelByPath.ContainsKey(CreaturePiece.GltfPath))
                {
                    DicCreatureModelByPath.Add(CreaturePiece.GltfPath, SorcererStreetGltf.LoadBoardModel(Map.Content, CreatureLibrary.Read(CreaturePiece.GltfPath)));
                }
                BindCreatureModel(CreaturePiece);
            }
        }

        public void BindCreatureModel(SorcererStreetUnit CreaturePiece)
        {
            Animated3DModel CreatureModel;
            if (!DicCreatureModelByPath.TryGetValue(CreaturePiece.GltfPath, out CreatureModel))
            {
                CreatureModel = SorcererStreetGltf.LoadBoardModel(Map.Content, CreaturePiece.GltfPath);
                DicCreatureModelByPath.Add(CreaturePiece.GltfPath, CreatureModel);
            }

            if (CreaturePiece.UnitGltfModel != CreatureModel)
            {
                CreaturePiece.SetCreatureBoardModel(CreatureModel);
            }
        }

        protected void CreateMap(SorcererStreetMap Map, MapLayer Owner, int LayerIndex)
        {
            foreach (SubMapLayer ActiveSubLayer in Owner.ListSubLayer)
            {
                CreateMap(Map, ActiveSubLayer, LayerIndex);
            }

            for (int X = Map.MapSize.X - 1; X >= 0; --X)
            {
                for (int Y = Map.MapSize.Y - 1; Y >= 0; --Y)
                {
                    DrawableTile ActiveTile = Owner.ArrayTile[X, Y];
                    if (ActiveTile.Terrain3DInfo.TerrainStyle == Terrain3D.TerrainStyles.Invisible || ListIgnoredTerrain.Contains(ActiveTile))
                    {
                        continue;
                    }

                    TerrainSorcererStreet ActiveTerrain = Owner.ArrayTerrain[X, Y];
                    AddLandBorder(ActiveTerrain, X, Y, (ActiveTerrain.Height + LayerIndex) * Map.LayerHeight + 0.05f);
                }
            }
        }

        private void Create3DCursor()
        {
            ListEditorCursorFace.Clear();

            int X = (int)Map.CursorPositionVisible.X;
            int Y = (int)Map.CursorPositionVisible.Y;
            float ZTop = Map.CursorTerrain.WorldPosition.Z + 1 * Map.LayerHeight + 0.3f;
            float ZBottom = Map.CursorTerrain.WorldPosition.Z + 0.3f;
            Terrain3D Cursor = new Terrain3D();
            Cursor.TerrainStyle = Terrain3D.TerrainStyles.Cube;
            Cursor.FrontFace = new DrawableTile();
            Cursor.FrontFace.TilesetIndex = 0;
            Cursor.FrontFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.BackFace = new DrawableTile();
            Cursor.BackFace.TilesetIndex = 0;
            Cursor.BackFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.LeftFace = new DrawableTile();
            Cursor.LeftFace.TilesetIndex = 0;
            Cursor.LeftFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);
            Cursor.RightFace = new DrawableTile();
            Cursor.RightFace.TilesetIndex = 0;
            Cursor.RightFace.Origin = new Rectangle(0, 0, Map.TileSize.X, Map.TileSize.Y);

            ListEditorCursorFace = Cursor.CreateTile3D(0, Point.Zero,
                X, Y, ZTop, ZBottom, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, ZBottom, ZBottom, ZBottom, ZBottom, 0);
            ListEditorCursorFace.Add(Cursor.CreateTile3D(0, Point.Zero,
                X, Y, ZBottom, ZBottom, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, ZBottom, ZBottom, ZBottom, ZBottom, 0)[0]);
        }

        private void AddLandBorder(TerrainSorcererStreet Land, int X, int Y, float Height)
        {
            Texture2D BorderTexture = GetLandBorderTexture(Land);
            Tile3DHolder BorderHolder;
            if (!DicTileBorder.TryGetValue(BorderTexture, out BorderHolder))
            {
                BorderHolder = new Tile3DHolder(MapEffect, BorderTexture);
                DicTileBorder.Add(BorderTexture, BorderHolder);
                ListTileBorderHolder.Add(BorderHolder);
            }

            float OuterOffset = 0.3f;
            float InnerOffet = 1.5f;

            Vector3 TopLeftOuter = new Vector3(X * Map.TileSize.X + OuterOffset, Height, Y * Map.TileSize.Y + OuterOffset);
            Vector3 TopRightOuter = new Vector3(X * Map.TileSize.X + Map.TileSize.X - OuterOffset, Height, Y * Map.TileSize.Y + OuterOffset);
            Vector3 BottomLeftOuter = new Vector3(X * Map.TileSize.X + OuterOffset, Height, Y * Map.TileSize.Y + Map.TileSize.Y - OuterOffset);
            Vector3 BottomRightOuter = new Vector3(X * Map.TileSize.X + Map.TileSize.X - OuterOffset, Height, Y * Map.TileSize.Y + Map.TileSize.Y - OuterOffset);

            Vector3 TopLeftInner = new Vector3(TopLeftOuter.X + InnerOffet * 2, TopLeftOuter.Y, TopLeftOuter.Z + InnerOffet * 2);
            Vector3 TopRightInner = new Vector3(TopRightOuter.X - InnerOffet * 2, TopRightOuter.Y, TopRightOuter.Z + InnerOffet * 2);
            Vector3 BottomLeftInner = new Vector3(BottomLeftOuter.X + InnerOffet * 2, BottomLeftOuter.Y, BottomLeftOuter.Z - InnerOffet * 2);
            Vector3 BottomRightInner = new Vector3(BottomRightOuter.X - InnerOffet * 2, BottomRightOuter.Y, BottomRightOuter.Z - InnerOffet * 2);

            //Up
            AddBorderQuad(BorderHolder, new Vector3[]
            {
                TopLeftOuter, TopRightOuter, TopLeftInner, TopRightInner},
                new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }
             );

            //Left
            AddBorderQuad(BorderHolder, new Vector3[]
            {
                BottomLeftOuter, TopLeftOuter, BottomLeftInner, TopLeftInner},
                new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }
             );

            //Right
            AddBorderQuad(BorderHolder, new Vector3[]
            {
                TopRightOuter, BottomRightOuter, TopRightInner, BottomRightInner},
                new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }
             );

            //Down
            AddBorderQuad(BorderHolder, new Vector3[]
            {
                BottomRightOuter, BottomLeftOuter, BottomRightInner, BottomLeftInner},
                new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }
             );
        }

        private static void AddBorderQuad(Tile3DHolder Holder, Vector3[] ArrayVertex, Vector2[] ArrayUV)
        {
            Vector3 Normal = new Vector3(0f, 1f, 0f);
            VertexPositionNormalTexture[] ArrayFinalVertex = new VertexPositionNormalTexture[4];
            ArrayFinalVertex[0] = new VertexPositionNormalTexture(ArrayVertex[0], Normal, ArrayUV[0]);
            ArrayFinalVertex[1] = new VertexPositionNormalTexture(ArrayVertex[1], Normal, ArrayUV[1]);
            ArrayFinalVertex[2] = new VertexPositionNormalTexture(ArrayVertex[2], Normal, ArrayUV[2]);
            ArrayFinalVertex[3] = new VertexPositionNormalTexture(ArrayVertex[3], Normal, ArrayUV[3]);

            short[] ArrayIndex = new short[6];
            ArrayIndex[0] = 0;
            ArrayIndex[1] = 1;
            ArrayIndex[2] = 3;
            ArrayIndex[3] = 0;
            ArrayIndex[4] = 3;
            ArrayIndex[5] = 2;
            Holder.AddTile(new Tile3D(0, ArrayFinalVertex, ArrayIndex));
        }

        private Texture2D GetLandBorderTexture(TerrainSorcererStreet Land)
        {
            if (Land.PlayerOwner == null)
            {
                return Map.sprTileBorderDefault;
            }

            int Level = Land.LandLevel;
            if (Level < 1)
            {
                Level = 1;
            }
            if (Level > 5)
            {
                Level = 5;
            }

            Texture2D[] ArrayBorder = Map.ArrayTileBorderRed;

            Color OwnerColor = Land.PlayerOwner.Color;

            if (OwnerColor == Color.Blue)
            {
                ArrayBorder = Map.ArrayTileBorderBlue;
            }
            else if (OwnerColor == Color.Lime)
            {
                ArrayBorder = Map.ArrayTileBorderGreen;
            }
            else if (OwnerColor == Color.Yellow)
            {
                ArrayBorder = Map.ArrayTileBorderYellow;
            }

            return ArrayBorder[Level - 1];
        }

        public void SetCamera(Camera3D Camera)
        {
        }

        public void Update(GameTime gameTime)
        {
            if (!Map.IsAPlatform && !Map.IsServer)
            {
                Vector3 ActivePlayerPosition = GetActivePlayerPosition();
                SetTarget(new Vector3(ActivePlayerPosition.X, ActivePlayerPosition.Z, ActivePlayerPosition.Y));
                Camera.Update(gameTime);
            }

            DicDrawablePointPerColor.Clear();
            ListPathArrow.Clear();
            DicDamageNumberByPosition.Clear();
            if (Map.IsEditor)
            {
                Create3DCursor();
            }

            foreach (Player ActivePlayer in Map.ListPlayer)
            {
                if (ActivePlayer.Inventory == null || ActivePlayer.GamePiece == null)
                {
                    continue;
                }

                if (ActivePlayer.GamePiece.UnitGltfModel != null)
                {
                    ActivePlayer.GamePiece.UnitGltfModel.Update(gameTime);
                }
            }

            foreach (SceneryModel ActiveTileModel in DicTileModelByPath.Values)
            {
                ActiveTileModel.Update(gameTime);
            }

            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                CreatureCard DefendingCreature = DefendingTerrain.DefendingCreature;
                bool ControlledBySpell = Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last() is ActionPanelSpellAnimation SpellPanel && SpellPanel.ControlsAnimation(DefendingCreature);
                if (!ControlledBySpell && DefendingCreature.GamePiece.BoardAnimation != null)
                {
                    DefendingCreature.GamePiece.BoardAnimation.Update(gameTime);
                }
            }
        }

        private Vector3 GetActivePlayerPosition()
        {
            if (Map.ActivePlatform != null)
            {
                return ((SorcererStreetMap)Map.ActivePlatform.Map).ListPlayer[Map.ActivePlayerIndex].GamePiece.Position;
            }

            if (Map.ListPlayer.Count == 0)
            {
                return Map.CursorPosition;
            }

            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            if (Map.ActiveTransportAnimation != null && Map.ActiveTransportAnimation.ActivePlayer == ActivePlayer)
            {
                return Map.ActiveTransportAnimation.DisplayPosition;
            }

            if (Map.MovementAnimation.Contains(ActivePlayer.GamePiece))
            {
                return Map.MovementAnimation.GetPosition(ActivePlayer.GamePiece);
            }

            return ActivePlayer.GamePiece.Position;
        }

        /// <summary>
        /// Flat figures are drawn looking right, so one on the right of the active player turns back towards that player.
        /// </summary>
        private bool IsRightOfActivePlayer(SorcererStreetUnit Piece, Matrix View)
        {
            Vector3 Distance = Piece.Position - GetActivePlayerPosition();
            return Vector3.TransformNormal(new Vector3(Distance.X, Distance.Z, Distance.Y), View).X > SameColumnWidth;
        }

        public void SetTarget(Vector3 Target)
        {
            float YawRotation = MathHelper.ToRadians(Map.Camera3DYawAngle);
            float PitchRotation = MathHelper.ToRadians(Map.Camera3DPitchAngle);
            float RollRotation = 0;

            Matrix FinalMatrix = Matrix.CreateTranslation(0, Map.Camera3DDistance, 0) * Matrix.CreateFromYawPitchRoll(YawRotation, PitchRotation, RollRotation);
            Camera.CameraPosition3D = FinalMatrix.Translation + Target;

            Camera.LookAtTarget = Target;
            Camera.View = Matrix.CreateLookAt(Camera.CameraPosition3D, Target, Vector3.Up);
        }

        private void UpdateCamera()
        {
            if (KeyboardHelper.KeyPressed(Keys.Q))
            {
                float NextZ = Map.CursorPosition.Z;

                if (KeyboardHelper.KeyHold(Keys.LeftAlt))
                {
                    NextZ += 1f;
                }
                else
                {
                    do
                    {
                        NextZ += 1f;
                    }
                    while (NextZ < Map.LayerManager.ListLayer.Count
                        && Map.LayerManager.ListLayer[(int)NextZ].ArrayTerrain[(int)Map.CursorPosition.X, (int)Map.CursorPosition.Y].TerrainTypeIndex == UnitStats.TerrainVoidIndex);

                    if (NextZ >= Map.LayerManager.ListLayer.Count)
                    {
                        NextZ = Map.CursorPosition.Z + 1f;
                    }
                }

                if (NextZ >= Map.LayerManager.ListLayer.Count)
                {
                    NextZ = Map.LayerManager.ListLayer.Count - 1;
                }

                Map.CursorPosition.Z = NextZ;
            }
            else if (KeyboardHelper.KeyPressed(Keys.E))
            {
                float NextZ = Map.CursorPosition.Z;

                if (KeyboardHelper.KeyHold(Keys.LeftAlt))
                {
                    NextZ -= 1f;
                }
                else
                {
                    do
                    {
                        NextZ -= 1f;
                    }
                    while (NextZ >= 0
                        && Map.LayerManager.ListLayer[(int)NextZ].ArrayTerrain[(int)Map.CursorPosition.X, (int)Map.CursorPosition.Y].TerrainTypeIndex == UnitStats.TerrainVoidIndex);

                    if (NextZ < 0)
                    {
                        NextZ = Map.CursorPosition.Z - 1f;
                    }
                }

                if (NextZ < 0)
                {
                    NextZ = 0;
                }

                Map.CursorPosition.Z = NextZ;
            }
        }

        public void SetWorld(Matrix NewWorld)
        {
            PolygonEffect.World = NewWorld;

            Matrix worldInverse = Matrix.Invert(NewWorld);

            MapEffect.Parameters["World"].SetValue(Matrix.Transpose(NewWorld));

            MapEffect.Parameters["WorldInverseTranspose"].SetValue(worldInverse);
        }

        private bool IsCursorHiddenByWall()
        {
            int CursorX = (int)Map.CursorPosition.X;
            int CursorLayer = (int)Map.CursorPosition.Z;
            for (int Y = (int)Map.CursorPosition.Y; Y < Map.MapSize.Y; ++Y)
            {
                if (CursorLayer < Map.LayerManager.ListLayer.Count && Map.LayerManager.ListLayer[CursorLayer].ArrayTerrain[CursorX, Y].TerrainTypeIndex == UnitStats.TerrainWallIndex)
                {
                    return true;
                }
                ++CursorLayer;
            }

            return false;
        }

        public Point GetVisiblePosition(Vector3 Position)
        {
            Point BaseMenuPosition;

            Vector3 Visible3DPosition = new Vector3(Position.X * Map.TileSize.X, Position.Z * Map.LayerHeight, Position.Y * Map.TileSize.Y);

            if (Map.ActivePlatform !=null)
            {
                Vector3 PlatformCursorPosition = Map.ActivePlatform.Map.CursorTerrain.WorldPosition;
                Visible3DPosition = new Vector3(PlatformCursorPosition.X, PlatformCursorPosition.Z, PlatformCursorPosition.Y);
            }

            Vector3 Position2D = GetScreenPosition(Visible3DPosition, PolygonEffect.View);

            BaseMenuPosition.X = (int)Position2D.X;
            BaseMenuPosition.Y = (int)Position2D.Y;

            return BaseMenuPosition;
        }

        private Vector3 GetScreenPosition(Vector3 WorldPosition, Matrix View)
        {
            Viewport ScreenViewport = new Viewport(0, 0, Constants.Width, Constants.Height);
            return ScreenViewport.Project(WorldPosition, PolygonEffect.Projection, View, Matrix.Identity);
        }

        public Vector3 Get3DPositionFromMouse(int MouseX, int MouseY)
        {
            return Vector3.Zero;
        }

        public void AddDrawablePoints(List<MovementAlgorithmTile> ListPoint, Color PointColor)
        {
            List<Tile3D> ListDrawablePoint3D = new List<Tile3D>(ListPoint.Count);

            foreach (MovementAlgorithmTile ActivePoint in ListPoint)
            {
                ListDrawablePoint3D.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition, Point.Zero, ActivePoint.Owner.TileSize, ActivePoint.Owner.TileSize, 0));
            }

            DicDrawablePointPerColor.Add(new Vector4(PointColor.R / 255f, PointColor.G / 255f, PointColor.B / 255f, PointColor.A / 255f), ListDrawablePoint3D);
        }

        public void AddDrawablePath(List<MovementAlgorithmTile> ListPoint)
        {
            for (int P = 1; P < ListPoint.Count; P++)
            {
                MovementAlgorithmTile ActivePoint = ListPoint[P];
                MovementAlgorithmTile Previous = ListPoint[P - 1];
                MovementAlgorithmTile Next = null;
                if (P + 1 < ListPoint.Count)
                {
                    Next = ListPoint[P + 1];
                }

                ListPathArrow.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition, GetCursorTextureOffset(Previous, ActivePoint, Next), ActivePoint.Owner.TileSize, new Point(Map.sprCursorPath.Width, Map.sprCursorPath.Height), 0));
            }
        }

        public void AddDamageNumber(string Damage, Vector3 Position)
        {
            DicDamageNumberByPosition.Add(Damage, Position);
        }

        private Point GetCursorTextureOffset(MovementAlgorithmTile Previous, MovementAlgorithmTile Current, MovementAlgorithmTile Next)
        {
            int TextureSize = Map.sprCursorPath.Height;

            Point TextureOffset = Point.Zero;
            if (Next == null)
            {
                if (Previous != null && Previous.WorldPosition.X < Current.WorldPosition.X)//Right
                {
                    TextureOffset.X = TextureSize * 3;
                }
                else if (Previous != null && Previous.WorldPosition.X > Current.WorldPosition.X)//Left
                {
                    TextureOffset.X = TextureSize * 4;
                }
                else if (Previous != null && Previous.WorldPosition.Y < Current.WorldPosition.Y)//Down
                {
                    TextureOffset.X = TextureSize * 5;
                }
                else if (Previous != null && Previous.WorldPosition.Y > Current.WorldPosition.Y)//Up
                {
                    TextureOffset.X = TextureSize * 2;
                }
            }
            else if (Current.WorldPosition.X < Next.WorldPosition.X)//Going Right
            {
                if (Previous != null && Previous.WorldPosition.Y < Current.WorldPosition.Y)//Down Right
                {
                    TextureOffset.X = TextureSize * 9;
                }
                else if (Previous != null && Previous.WorldPosition.Y > Current.WorldPosition.Y)//Up Right
                {
                    TextureOffset.X = TextureSize * 8;
                }
                else
                {
                    TextureOffset.X = TextureSize * 1;
                }
            }
            else if (Current.WorldPosition.X > Next.WorldPosition.X)//Going Left
            {
                if (Previous != null && Previous.WorldPosition.Y < Current.WorldPosition.Y)//Down Left
                {
                    TextureOffset.X = TextureSize * 7;
                }
                else if (Previous != null && Previous.WorldPosition.Y > Current.WorldPosition.Y)//Up Left
                {
                    TextureOffset.X = TextureSize * 6;
                }
                else
                {
                    TextureOffset.X = TextureSize * 1;
                }
            }
            else if (Current.WorldPosition.Y < Next.WorldPosition.Y)//Going Down
            {
                if (Previous != null && Previous.WorldPosition.X < Current.WorldPosition.X)//Right Down
                {
                    TextureOffset.X = TextureSize * 6;
                }
                else if (Previous != null && Previous.WorldPosition.X > Current.WorldPosition.X)//Left Down
                {
                    TextureOffset.X = TextureSize * 8;
                }
                else
                {
                    TextureOffset.X = TextureSize * 0;
                }
            }
            else if (Current.WorldPosition.Y > Next.WorldPosition.Y)//Going Up
            {
                if (Previous != null && Previous.WorldPosition.X < Current.WorldPosition.X)//Right Up
                {
                    TextureOffset.X = TextureSize * 7;
                }
                else if (Previous != null && Previous.WorldPosition.X > Current.WorldPosition.X)//Left Up
                {
                    TextureOffset.X = TextureSize * 9;
                }
                else
                {
                    TextureOffset.X = TextureSize * 0;
                }
            }

            return TextureOffset;
        }

        public void Reset()
        {
            IsBoardRebuildPending = true;
        }

        public void UpdateTileLighting()
        {
            foreach (SceneryModel ActiveTileModel in DicTileModelByPath.Values)
            {
                ActiveTileModel.UpdateLighting();
            }
        }

        public void Unload()
        {
            if (!Map.IsServer)
            {
                PolygonEffect.Dispose();
                TileModelBatch.Dispose();
                TileModelEffect.Dispose();

                foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
                {
                    BorderHolder.Unload();
                }

                foreach (SceneryModel TileModel in DicTileModelByPath.Values)
                {
                    TileModel.Dispose();
                }

                foreach (Animated3DModel CreatureModel in DicCreatureModelByPath.Values)
                {
                    CreatureModel.Dispose();
                }
            }
        }

        public void CursorMoved()
        {
            FilterTerrainObscuringUnits();
        }

        public void UnitMoved(int PlayerIndex)
        {
        }

        public void UnitKilled(int PlayerIndex)
        {
        }

        private void FilterTerrainObscuringUnits()
        {
            ListIgnoredTerrain.Clear();

            foreach (Player ActivePlayer in Map.ListPlayer)
            {
                foreach (TerrainSorcererStreet OccupiedTerritory in ActivePlayer.ListSummonedCreature)
                {
                    if (OccupiedTerritory.LayerIndex + 1 < Map.LayerManager.ListLayer.Count)
                    {
                        MapLayer ActiveLayer = Map.LayerManager.ListLayer[(int)OccupiedTerritory.LayerIndex + 1];
                        int PosX = (int)OccupiedTerritory.GridPosition.X;
                        int PosY = (int)OccupiedTerritory.GridPosition.Y;
                        Terrain UpperTerrain = ActiveLayer.ArrayTerrain[PosX, PosY];
                        DrawableTile UpperTile = ActiveLayer.ArrayTile[PosX, PosY];

                        if (UpperTerrain.TerrainTypeIndex > 0 || UpperTile.Terrain3DInfo.TerrainStyle != Terrain3D.TerrainStyles.Invisible && !ListIgnoredTerrain.Contains(UpperTile))
                        {
                            ListIgnoredTerrain.Add(UpperTile);
                            FloodFill(new Vector3(UpperTerrain.GridPosition.X, UpperTerrain.GridPosition.Y, UpperTerrain.LayerIndex), UpperTerrain.TerrainTypeIndex);
                        }
                    }
                }
            }

            CreateMap(Map, Map.LayerManager);
        }

        private void FloodFill(Vector3 StartingPosition, byte TargetTerrainIndex)
        {
            int Z = (int)StartingPosition.Z;

            Stack<Vector3> ListTerrainPositionToHide = new Stack<Vector3>();

            ListTerrainPositionToHide.Push(StartingPosition);
            while (ListTerrainPositionToHide.Count != 0)
            {
                Vector3 ActivePosition = ListTerrainPositionToHide.Pop();
                int PosX = (int)ActivePosition.X;
                int PosY = (int)ActivePosition.Y;

                int ActiveY = PosY;
                MapLayer ActiveLayer = Map.LayerManager.ListLayer[Z];
                Terrain ActiveTerrain = ActiveLayer.ArrayTerrain[PosX, PosY];
                DrawableTile ActiveTile = ActiveLayer.ArrayTile[PosX, PosY];

                while (ActiveY >= 0 && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                {
                    if (--ActiveY >= 0)
                    {
                        ActiveTerrain = Map.LayerManager.ListLayer[Z].ArrayTerrain[PosX, ActiveY];
                    }
                }

                ActiveY++;
                bool spanLeft = false;
                bool spanRight = false;

                while (ActiveY < Map.MapSize.Y && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex)
                {
                    ActiveTile = ActiveLayer.ArrayTile[PosX, ActiveY];
                    ListIgnoredTerrain.Add(ActiveTile);

                    if (PosX - 1 >= 0)
                    {
                        ActiveTerrain = ActiveLayer.ArrayTerrain[PosX - 1, PosY];
                        ActiveTile = ActiveLayer.ArrayTile[PosX - 1, PosY];

                        if (!spanLeft && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            ListTerrainPositionToHide.Push(new Vector3(PosX - 1, ActiveY, Z));
                            spanLeft = true;
                        }
                        else if (spanLeft && PosX - 1 == 0 && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            spanLeft = false;

                        }
                    }

                    if (PosX + 1 < Map.MapSize.X)
                    {
                        ActiveTerrain = ActiveLayer.ArrayTerrain[PosX + 1, PosY];
                        ActiveTile = ActiveLayer.ArrayTile[PosX + 1, PosY];

                        if (!spanRight && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            ListTerrainPositionToHide.Push(new Vector3(PosX + 1, ActiveY, Z));
                            spanRight = true;
                        }
                        else if (spanRight && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            spanRight = false;
                        }
                    }

                    ActiveY++;
                }
            }
        }

        public static float GetBoardModelScale(SorcererStreetMap Map, float BoardScale)
        {
            return BoardScale * Map.GetNativeToBoardScale() / SorcererStreetGltf.ScaleVersusXnb;
        }

        public static Matrix GetCreatureWorld(SorcererStreetMap Map, CreatureCard Creature, float Scale)
        {
            Vector3 Position = GetCreatureBoardPosition(Map, Creature);
            return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
        }

        public static Vector3 GetCreatureBoardPosition(SorcererStreetMap Map, CreatureCard Creature)
        {
            float BoardOffset = CreatureOffsetInNativeUnits * Map.GetNativeToBoardScale();
            return Creature.GamePiece.Position + new Vector3(BoardOffset, BoardOffset, 0);
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (IsBoardRebuildPending)
            {
                IsBoardRebuildPending = false;
                CreateMap(Map, Map.LayerManager);
            }

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            Camera3D DrawCamera = Map.Camera3D;
            if (Map.Camera3DOverride != null)
            {
                DrawCamera = Map.Camera3DOverride;
            }
            Matrix View = DrawCamera.View;
            SetWorld(Map.World);
            Matrix World = PolygonEffect.World;
            PolygonEffect.Projection = DrawCamera.Projection;
            PolygonEffect.View = View;
            Matrix ViewProjection = View * PolygonEffect.Projection;
            Matrix WorldViewProjection = World * ViewProjection;
            ColorEffect.Parameters["ViewProjection"].SetValue(ViewProjection);

            DrawMap(g, View, WorldViewProjection);

            DrawTileModels(View);

            DrawLandMarkers(g);

            DrawVehicles(g, View);

            DrawDrawablePoints(g);

            if ((Map.ActivePlatform == null && !Map.IsAPlatform) || Map.IsPlatformActive)
            {
                g.GraphicsDevice.DepthStencilState = DepthStencilState.None;
                PolygonEffect.Texture = sprCursor;
                PolygonEffect.CurrentTechnique.Passes[0].Apply();

                if (Map.IsEditor)
                {
                    g.GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                    foreach (Tile3D CursorFace in ListEditorCursorFace)
                    {
                        CursorFace.Draw(g.GraphicsDevice);
                    }
                    g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
                }
            }

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            foreach (BoardMutator ActiveMutator in Map.ListActiveMutator)
            {
                ActiveMutator.DrawBoardModels(View, PolygonEffect.Projection);
            }

            DrawPlayers(g, View);

            DrawCreatures(g, View);

            DrawDelayedAttacks(g);

            DrawPERAttacks(g, View);

            DrawEnchants(g, View);
            Map.RelocationLandChanges.Draw(g.GraphicsDevice, View, PolygonEffect.Projection);
            Map.LandEffects.Draw(g.GraphicsDevice, View, PolygonEffect.Projection);

            if (Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last() is ActionPanelSpellAnimation SpellPanel)
            {
                SpellPanel.DrawEffect(View, PolygonEffect.Projection);
            }
            if (Map.ActiveShrineEventAnimation != null)
            {
                Map.ActiveShrineEventAnimation.DrawEffect(g.GraphicsDevice, View, PolygonEffect.Projection);
            }

            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;

            g.End();
            g.Begin();

            DrawDamageNumbers(g, View);
        }

        private void DrawMap(CustomSpriteBatch g, Matrix View, Matrix WorldViewProjection)
        {
            Vector3 CameraPosition = Map.Camera3D.CameraPosition3D;
            if (Map.Camera3DOverride != null)
            {
                CameraPosition = Map.Camera3DOverride.CameraPosition3D;
            }

            if (Map.ShowLayerIndex == -1)
            {
                int MaxLayerIndex = Map.LayerManager.ListLayer.Count;
                if (!Map.IsEditor && IsCursorHiddenByWall())
                {
                    MaxLayerIndex = (int)Map.CursorPosition.Z + 1;
                }

                for (int L = 0; L < MaxLayerIndex; L++)
                {
                    DrawItems(g, View, Map.LayerManager.ListLayer[L], false);
                }
            }
            else
            {
                DrawItems(g, View, Map.LayerManager.ListLayer[Map.ShowLayerIndex], false);
            }

            Map.DrawWeatherBehindSquares(g.GraphicsDevice);

            foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
            {
                BorderHolder.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                BorderHolder.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                BorderHolder.Draw(g.GraphicsDevice);
            }
        }

        private void DrawLandMarkers(CustomSpriteBatch g)
        {
            g.GraphicsDevice.DepthStencilState = DepthStencilState.None;
            Matrix PreviousWorld = PolygonEffect.World;
            PolygonEffect.Texture = Map.sprActiveCreatureCursor;
            foreach (TerrainSorcererStreet Territory in Map.ListHighlightedTerrain)
            {
                if (Territory.DefendingCreature == null || Territory.TerrainTypeIndex == 0)
                {
                    continue;
                }

                Vector3 Center = Map.GetFinalPosition(Territory.WorldPosition + new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0.3f));
                Vector3 RenderCenter = new Vector3(Center.X, Center.Z, Center.Y);
                PolygonEffect.World = Matrix.CreateRotationY(MenuHelper.GetCreatureMarkerRotation()) * Matrix.CreateTranslation(RenderCenter) * PreviousWorld;
                PolygonEffect.CurrentTechnique.Passes[0].Apply();
                CreatureMarker.Draw(g.GraphicsDevice);
            }
            PolygonEffect.World = PreviousWorld;
            Map.DirectionArrows.Draw(g.GraphicsDevice, PolygonEffect);
        }

        private void DrawTileModels(Matrix View)
        {
            TileModelBatch.Begin(View, PolygonEffect.Projection);

            foreach (PlacedTileModel ActivePlacedTileModel in ListPlacedTileModel)
            {
                if (Map.ShowLayerIndex == -1 || ActivePlacedTileModel.LayerIndex == Map.ShowLayerIndex)
                {
                    TileModelBatch.Add(ActivePlacedTileModel.Model, TileModelEffect, ActivePlacedTileModel.World * Map.World, ActivePlacedTileModel.Opacity);
                }
            }

            foreach (KeyValuePair<TerrainSorcererStreet, PlacedTileModel> PlacedArrow in DicPlacedArrowByPathSwitch)
            {
                PlacedTileModel ArrowModel = PlacedArrow.Value;
                if (Map.ShowLayerIndex == -1 || ArrowModel.LayerIndex == Map.ShowLayerIndex)
                {
                    Matrix ArrowRotation = Matrix.CreateRotationY(MathHelper.ToRadians(PlacedArrow.Key.GetOpenDirection(Map)));
                    TileModelBatch.Add(ArrowModel.Model, TileModelEffect, ArrowRotation * ArrowModel.World * Map.World, ArrowModel.Opacity);
                }
            }

            TileModelBatch.Draw();
        }

        public void DrawItems(CustomSpriteBatch g, Matrix View, MapLayer Owner, bool IsSubLayer)
        {
            if (!Owner.IsVisible)
            {
                return;
            }

            if (IsSubLayer)
            {
                return;
            }

            g.GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;

            for (int P = 0; P < Owner.ListProp.Count; ++P)
            {
                Owner.ListProp[P].Projection = PolygonEffect.Projection;
                Owner.ListProp[P].Draw3D(GameScreen.GraphicsDevice, View, g);
            }

            for (int P = 0; P < Owner.ListAttackPickup.Count; ++P)
            {
                Owner.ListAttackPickup[P].Attack3D.SetViewMatrix(View);
                Owner.ListAttackPickup[P].Attack3D.SetProjectionMatrix(PolygonEffect.Projection);
                float TerrainZ = Owner.ArrayTerrain[(int)Owner.ListAttackPickup[P].Position.X, (int)Owner.ListAttackPickup[P].Position.Y].WorldPosition.Z;

                Owner.ListAttackPickup[P].Attack3D.SetPosition((Owner.ListAttackPickup[P].Position.X + 0.5f) * Map.TileSize.X, TerrainZ * Map.LayerHeight, (Owner.ListAttackPickup[P].Position.Y + 0.5f) * Map.TileSize.Y);
            }

            for (int P = 0; P < Owner.ListAttackPickup.Count; ++P)
            {
                Owner.ListAttackPickup[P].Attack3D.Draw(GameScreen.GraphicsDevice);
            }

            for (int I = 0; I < Owner.ListHoldableItem.Count; ++I)
            {
                Owner.ListHoldableItem[I].Item3D.SetViewMatrix(View);
                Owner.ListHoldableItem[I].Item3D.SetProjectionMatrix(PolygonEffect.Projection);
                float TerrainZ = Owner.ArrayTerrain[(int)Owner.ListHoldableItem[I].Position.X, (int)Owner.ListHoldableItem[I].Position.Y].WorldPosition.Z;

                Owner.ListHoldableItem[I].Item3D.SetPosition((Owner.ListHoldableItem[I].Position.X + 0.5f) * Map.TileSize.X, TerrainZ * Map.LayerHeight, (Owner.ListHoldableItem[I].Position.Y + 0.5f) * Map.TileSize.Y);
            }

            for (int I = 0; I < Owner.ListHoldableItem.Count; ++I)
            {
                Owner.ListHoldableItem[I].Item3D.Draw(GameScreen.GraphicsDevice);
            }
        }

        private void DrawPlayers(CustomSpriteBatch g, Matrix View)
        {
            foreach (Player DrawnPlayer in Map.ListPlayer)
            {
                //If it's dead, don't draw it unless it's an event unit.
                if (DrawnPlayer.GamePiece == null)
                {
                    continue;
                }

                DrawPlayer(g, View, DrawnPlayer, Map.PlayerMovements.GetDisplayOffset(DrawnPlayer), Map.PlayerMovements.GetDisplayScale(DrawnPlayer));
            }
        }

        private void DrawPlayer(CustomSpriteBatch g, Matrix View, Player ActivePlayer, Vector3 Offset, float Scale)
        {
            if (Map.MovementAnimation.Contains(ActivePlayer.GamePiece))
            {
                Vector3 CurrentPosition = Map.MovementAnimation.GetPosition(ActivePlayer.GamePiece) + Offset;
                if (ActivePlayer.GamePiece.ItemHeld != null)
                {
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetViewMatrix(View);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetProjectionMatrix(PolygonEffect.Projection);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetPosition(CurrentPosition.X * Map.TileSize.X, (CurrentPosition.Z + 1f) * Map.LayerHeight, (CurrentPosition.Y - 0.5f) * Map.TileSize.Y);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.Draw(GameScreen.GraphicsDevice);
                }

                if (ActivePlayer.GamePiece.UnitGltfModel != null)
                {
                    DrawPlayerBody(g, View, ActivePlayer, CurrentPosition, new Vector3(Scale), true);
                }
                else
                {
                    ActivePlayer.GamePiece.Unit3DSprite.SetViewMatrix(View);
                    ActivePlayer.GamePiece.Unit3DSprite.SetProjectionMatrix(PolygonEffect.Projection);
                    ActivePlayer.GamePiece.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 0.5f * Map.LayerHeight, CurrentPosition.Y);
                    ActivePlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(true);
                    ActivePlayer.GamePiece.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }
            else
            {
                Color UnitColor;
                if (Constants.UnitRepresentationState == Constants.UnitRepresentationStates.Colored)
                {
                    UnitColor = ActivePlayer.Color;
                }
                else
                {
                    UnitColor = Color.White;
                }

                Vector3 CurrentPosition = ActivePlayer.GamePiece.Position + Offset;
                Vector3 BodyScale = new Vector3(Scale);
                bool Walking = false;
                ActionPanelTransportAnimation Transport = Map.ActiveTransportAnimation;
                if (Transport != null && Transport.ActivePlayer == ActivePlayer)
                {
                    CurrentPosition = Transport.DisplayPosition;
                    BodyScale *= Transport.DisplayScale;
                    Walking = Transport.CrossingBridge;
                    if (BodyScale == Vector3.Zero)
                    {
                        return;
                    }
                }

                if (ActivePlayer.GamePiece.ItemHeld != null)
                {
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetViewMatrix(View);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetProjectionMatrix(PolygonEffect.Projection);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetPosition(CurrentPosition.X, CurrentPosition.Z + 1f * Map.LayerHeight, CurrentPosition.Y - 0.5f * Map.TileSize.Y);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.Draw(GameScreen.GraphicsDevice);
                }

                if (ActivePlayer.GamePiece.UnitGltfModel != null)
                {
                    DrawPlayerBody(g, View, ActivePlayer, CurrentPosition, BodyScale, Walking);
                }
                else
                {
                    ActivePlayer.GamePiece.Unit3DSprite.SetViewMatrix(View);
                    ActivePlayer.GamePiece.Unit3DSprite.SetProjectionMatrix(PolygonEffect.Projection);
                    ActivePlayer.GamePiece.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 0.5f * Map.LayerHeight, CurrentPosition.Y);
                    ActivePlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(false);
                    ActivePlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Scale"].SetValue(BodyScale.X);
                    ActivePlayer.GamePiece.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }
        }

        private void DrawPlayerBody(CustomSpriteBatch g, Matrix View, Player ActivePlayer, Vector3 Position, Vector3 Scale, bool Walking)
        {
            Matrix RotationMatrix = Matrix.Identity;
            PlayerSpellReaction SpellReaction = ActivePlayer.GamePiece.SpellReaction;
            if (SpellReaction != null)
            {
                RotationMatrix = Matrix.CreateRotationY(MathHelper.ToRadians(Map.Camera3DYawAngle));
            }
            else if (ActivePlayer.GamePiece.Direction == UnitMapComponent.DirectionRight)
            {
                RotationMatrix = Matrix.CreateRotationY(MathHelper.ToRadians(90));
            }
            else if (ActivePlayer.GamePiece.Direction == UnitMapComponent.DirectionUp)
            {
                RotationMatrix = Matrix.CreateRotationY(MathHelper.ToRadians(180));
            }
            else if (ActivePlayer.GamePiece.Direction == UnitMapComponent.DirectionLeft)
            {
                RotationMatrix = Matrix.CreateRotationY(MathHelper.ToRadians(270));
            }

            foreach (PlatformRotation ActiveRotation in Map.ListPlatformRotation)
            {
                if (ActiveRotation.TurningPlatform.HasSquareUnder(ActivePlayer.GamePiece.Position))
                {
                    RotationMatrix *= Matrix.CreateRotationY(ActiveRotation.GetTurnedYaw());
                }
            }

            Matrix Place = Matrix.CreateScale(GetBoardModelScale(Map, ActivePlayer.Inventory.Character.Character.BoardScale) * Scale) * RotationMatrix * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
            if (ActivePlayer.GamePiece.UnitGltfModel != null)
            {
                int AnimationIndex = 0;
                if (Walking)
                {
                    AnimationIndex = 1;
                }
                Animated3DModel PlayerModel = ActivePlayer.GamePiece.UnitGltfModel;
                PlayerModel.PlayAnimation(AnimationIndex);
                if (SpellReaction != null && SpellReaction.AnimationIndex >= 0)
                {
                    double BoardAnimationSeconds = PlayerModel.AnimationSeconds;
                    PlayerModel.PlayAnimation(SpellReaction.AnimationIndex);
                    PlayerModel.SetAnimationSeconds(SpellReaction.Seconds);
                    SorcererStreetGltf.Draw(PlayerModel, View, PolygonEffect.Projection, SorcererStreetGltf.Board(Place));
                    PlayerModel.PlayAnimation(AnimationIndex);
                    PlayerModel.SetAnimationSeconds(BoardAnimationSeconds);
                }
                else
                {
                    SorcererStreetGltf.Draw(PlayerModel, View, PolygonEffect.Projection, SorcererStreetGltf.Board(Place));
                }
            }
        }

        private void DrawCreatures(CustomSpriteBatch g, Matrix View)
        {
            BoundingFrustum CameraFrustum = new BoundingFrustum(View * PolygonEffect.Projection);
            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                Vector3 SpellScale = Vector3.One;
                if (Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last() is ActionPanelSpellAnimation SpellPanel)
                {
                    SpellScale = SpellPanel.GetCreatureScale(DefendingTerrain.DefendingCreature);
                }

                SorcererStreetUnit Piece = DefendingTerrain.DefendingCreature.GamePiece;
                Vector3 VisibleScale = Map.CreatureActions.GetScale(DefendingTerrain.DefendingCreature) * SpellScale;
                Matrix World = Matrix.CreateScale(VisibleScale) * GetCreatureWorld(Map, DefendingTerrain.DefendingCreature, GetBoardModelScale(Map, DefendingTerrain.DefendingCreature.BoardScale));
                BindCreatureModel(Piece);
                if (VisibleScale.X == 0 || VisibleScale.Y == 0 || VisibleScale.Z == 0)
                {
                    continue;
                }

                if (!CameraFrustum.Intersects(new BoundingSphere(World.Translation, CreatureVisibleRadiusInTiles * Map.TileSize.X)))
                {
                    continue;
                }

                if (DefendingTerrain.DefendingCreature.IsFatigued)
                {
                    Piece.DrawDarkenedBoardModel(View, PolygonEffect.Projection, SorcererStreetGltf.Board(World), IsRightOfActivePlayer(Piece, View));
                }
                else
                {
                    Piece.DrawBoardModel(View, PolygonEffect.Projection, SorcererStreetGltf.Board(World), IsRightOfActivePlayer(Piece, View));
                }
            }

            g.End();
            g.GraphicsDevice.DepthStencilState = DepthStencilState.None;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.Begin();
            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                Vector3 CurrentPosition = DefendingTerrain.DefendingCreature.GamePiece.Position;
                TerrainSorcererStreet ActiveTerrain = Map.GetTerrain(CurrentPosition);
                CurrentPosition = ActiveTerrain.WorldPosition;
                Vector3 Visible3DPosition = new Vector3(CurrentPosition.X + 0.7f * Map.TileSize.X, DefendingTerrain.DefendingCreature.GamePiece.Z + 1, CurrentPosition.Y + 0.7f * Map.TileSize.Y);
                Vector3 Position2D = GetScreenPosition(Visible3DPosition, View);
                g.DrawString(Map.fntNonDemoDamage, ActiveTerrain.CurrentToll.ToString(), new Vector2(Position2D.X, Position2D.Y), Color.White);
            }
        }

        private void DrawDrawablePoints(CustomSpriteBatch g)
        {
            ColorEffect.CurrentTechnique.Passes[0].Apply();

            foreach (KeyValuePair<Vector4, List<Tile3D>> DrawablePointPerColor in DicDrawablePointPerColor)
            {
                ColorEffect.Parameters["Color"].SetValue(DrawablePointPerColor.Key);

                ColorEffect.CurrentTechnique.Passes[0].Apply();

                foreach (Tile3D DrawablePoint in DrawablePointPerColor.Value)
                {
                    DrawablePoint.Draw(g.GraphicsDevice);
                }
            }

            PolygonEffect.Texture = Map.sprCursorPath;
            PolygonEffect.CurrentTechnique.Passes[0].Apply();

            foreach (Tile3D PathArrow in ListPathArrow)
            {
                PathArrow.Draw(g.GraphicsDevice);
            }
        }

        private void DrawDelayedAttacks(CustomSpriteBatch g)
        {
        }

        private void DrawPERAttacks(CustomSpriteBatch g, Matrix View)
        {
        }

        private void DrawEnchants(CustomSpriteBatch g, Matrix View)
        {
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player ActivePlayer = Map.ListPlayer[P];
                //If it's dead, don't draw it unless it's an event unit.
                if (ActivePlayer.GamePiece == null)
                {
                    continue;
                }

                Vector3 CurrentPosition = ActivePlayer.GamePiece.Position;
                if (Map.MovementAnimation.Contains(ActivePlayer.GamePiece))
                {
                    CurrentPosition = Map.MovementAnimation.GetPosition(ActivePlayer.GamePiece);
                }

                CurrentPosition += Map.PlayerMovements.GetDisplayOffset(ActivePlayer);
                if (ActivePlayer.Enchant != null && ActivePlayer.Enchant.sprIcon != null)
                {
                    ActivePlayer.Enchant.Unit3DSprite.SetViewMatrix(View);
                    ActivePlayer.Enchant.Unit3DSprite.SetProjectionMatrix(PolygonEffect.Projection);
                    ActivePlayer.Enchant.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 1.5f * Map.LayerHeight, CurrentPosition.Y);
                    ActivePlayer.Enchant.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }

            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                if (DefendingTerrain.DefendingCreature.Enchant != null && DefendingTerrain.DefendingCreature.Enchant.sprIcon != null)
                {
                    Vector3 IconPosition = GetCreatureEnchantPosition(DefendingTerrain.DefendingCreature, View);
                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetViewMatrix(View);
                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetProjectionMatrix(PolygonEffect.Projection);
                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetPosition(IconPosition.X, IconPosition.Y, IconPosition.Z);
                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }

            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet EnchantedLand in ActiveLayer.ArrayTerrain)
                {
                    if (EnchantedLand.Enchant != null && EnchantedLand.Enchant.sprIcon != null)
                    {
                        DrawLandEnchant(EnchantedLand, View);
                    }
                }
            }
        }

        /// <summary>
        /// A sprite leans back with the camera, so its icon follows the camera's own up direction to stay right over its head.
        /// </summary>
        private Vector3 GetCreatureEnchantPosition(CreatureCard EnchantedCreature, Matrix View)
        {
            Vector3 BoardPosition = GetCreatureBoardPosition(Map, EnchantedCreature);
            Vector3 FootPosition = new Vector3(BoardPosition.X, BoardPosition.Z, BoardPosition.Y);
            Animated3DModel CreatureModel = EnchantedCreature.GamePiece.UnitGltfModel;
            if (CreatureModel == null || !CreatureModel.IsSprite())
            {
                return FootPosition + new Vector3(0f, 1.5f * Map.LayerHeight, 0f);
            }

            float SpriteHeight = CreatureModel.Top * GetBoardModelScale(Map, EnchantedCreature.BoardScale) * SorcererStreetGltf.ScaleVersusXnb;

            return FootPosition + Matrix.Invert(View).Up * (SpriteHeight + SpriteEnchantGapInTiles * Map.TileSize.X);
        }

        private void DrawLandEnchant(TerrainSorcererStreet EnchantedLand, Matrix View)
        {
            Vector3 LandCenter = Map.GetTerritoryCenter(EnchantedLand);
            EnchantedLand.Enchant.Unit3DSprite.SetViewMatrix(View);
            EnchantedLand.Enchant.Unit3DSprite.SetProjectionMatrix(PolygonEffect.Projection);
            EnchantedLand.Enchant.Unit3DSprite.SetPosition(LandCenter.X, LandCenter.Z + 1.5f * Map.LayerHeight, LandCenter.Y);
            EnchantedLand.Enchant.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
        }

        private void DrawDamageNumbers(CustomSpriteBatch g, Matrix View)
        {
            foreach (KeyValuePair<string, Vector3> DamageNumber in DicDamageNumberByPosition)
            {
                Vector3 Visible3DPosition = new Vector3(DamageNumber.Value.X, DamageNumber.Value.Z * Map.LayerHeight, DamageNumber.Value.Y);
                Vector3 Position = new Vector3(Visible3DPosition.X * Map.TileSize.X, Visible3DPosition.Y + 16, Visible3DPosition.Z * Map.TileSize.Y);

                Vector3 Position2D = GetScreenPosition(Position, View);
                g.DrawString(Map.fntNonDemoDamage, DamageNumber.Key, new Vector2(Position2D.X, Position2D.Y), Color.White);
            }
        }

        private void DrawVehicles(CustomSpriteBatch g, Matrix View)
        {
            foreach (Vehicle ActiveVehicle in Map.ListVehicle)
            {
                PolygonEffect.World = ActiveVehicle.World;
                PolygonEffect.Texture = ActiveVehicle.sprVehicle;
                PolygonEffect.CurrentTechnique.Passes[0].Apply();

                ActiveVehicle.DrawVehicle(g.GraphicsDevice, View, PolygonEffect.Projection);
            }

            PolygonEffect.World = Map.World;
        }

        public void EndDraw(CustomSpriteBatch g)
        {
        }
    }
}
