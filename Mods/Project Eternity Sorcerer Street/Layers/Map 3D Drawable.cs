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
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class Map3DDrawable : ILayerHolderDrawable
    {

        const float CameraHeight = 700;
        const float CameraDistance = 500;

        private SorcererStreetMap Map;

        private Effect MapEffect;
        private Effect ColorEffect;
        private BasicEffect PolygonEffect;
        private Texture2D sprCursor;
        private Tile3D Cursor;
        private Tile3D CreatureMarker;
        private List<Tile3D> ListEditorCursorFace;

        private Dictionary<Texture2D, Tile3DHolder> DicTileBorder;
        private List<Tile3DHolder> ListTileBorderHolder;
        private Dictionary<int, Tile3DHolder> DicTile3DByTileset;
        private Dictionary<int, Dictionary<int, Tile3DHolder>> DicTile3DByLayerByTileset;
        private Dictionary<int, Tile3DHolder> DicHiddenTile3DByTileset;
        private List<DrawableTile> ListIgnoredTerrain;

        private Dictionary<Vector4, List<Tile3D>> DicDrawablePointPerColor;
        private List<Tile3D> ListDrawableArrowPerColor;
        private Dictionary<string, Vector3> DicDamageNumberByPosition;
        private List<Texture2D> ListTileset;

        List<Player> ListAlreadyDrawnPlayer;
        List<Player> ListNearbyPlayer;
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
            DicHiddenTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            ListIgnoredTerrain = new List<DrawableTile>();
            ListAlreadyDrawnPlayer = new List<Player>();
            ListNearbyPlayer = new List<Player>();
            this.Map = Map;
            ListTileset = new List<Texture2D>() { Map.sprTileset };
            for (int T = 1; T < Map.ListTileSet.Count; ++T)
            {
                ListTileset.Add(Map.ListTileSet[T]);
            }

            sprCursor = Map.sprCursor;
            // Tile construction accepts map X/Y ground coordinates and Z height, then converts to render coordinates.
            CreatureMarker = Terrain3D.CreateTile3D(0, new Vector3(-Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, Map.TileSize.Y / 2f, 0),
                new Vector3(-Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), new Vector3(Map.TileSize.X / 2f, -Map.TileSize.Y / 2f, 0), Map.TileSize, Point.Zero, Map.TileSize.X, Map.TileSize.Y, 0);
            ListEditorCursorFace = new List<Tile3D>();

            DicDrawablePointPerColor = new Dictionary<Vector4, List<Tile3D>>();
            ListDrawableArrowPerColor = new List<Tile3D>();
            DicDamageNumberByPosition = new Dictionary<string, Vector3>();

            if (!Map.IsServer)
            {
                MapEffect = Map.Content.Load<Effect>("Shaders/Default Shader 3D Flat Linear");
                ColorEffect = Map.Content.Load<Effect>("Shaders/Color Only");
                ColorEffect.Parameters["t0"].SetValue(GameScreen.sprPixel);

                PolygonEffect = new BasicEffect(g);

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
            DicTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            DicHiddenTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            DicTile3DByLayerByTileset = new Dictionary<int, Dictionary<int, Tile3DHolder>>();
            DicTileBorder = new Dictionary<Texture2D, Tile3DHolder>();
            ListTileBorderHolder = new List<Tile3DHolder>();

            for (int L = 0; L < LayerManager.ListLayer.Count; L++)
            {
                CreateMap(Map, LayerManager.ListLayer[L], L);
            }

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
            {
                ActiveTileSet.Value.Finish(GameScreen.GraphicsDevice);
            }

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicHiddenTile3DByTileset)
            {
                ActiveTileSet.Value.Finish(GameScreen.GraphicsDevice);
            }

            foreach (KeyValuePair<int, Dictionary<int, Tile3DHolder>> ActiveLayer in DicTile3DByLayerByTileset)
            {
                foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in ActiveLayer.Value)
                {
                    ActiveTileSet.Value.Finish(GameScreen.GraphicsDevice);
                }
            }

            foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
            {
                BorderHolder.Finish(GameScreen.GraphicsDevice);
            }
        }

        protected void CreateMap(SorcererStreetMap Map, MapLayer Owner, int LayerIndex)
        {
            foreach (SubMapLayer ActiveSubLayer in Owner.ListSubLayer)
            {
                CreateMap(Map, ActiveSubLayer, LayerIndex);
            }

            if (!DicTile3DByLayerByTileset.ContainsKey(LayerIndex))
            {
                DicTile3DByLayerByTileset.Add(LayerIndex, new Dictionary<int, Tile3DHolder>());
            }

            for (int X = Map.MapSize.X - 1; X >= 0; --X)
            {
                for (int Y = Map.MapSize.Y - 1; Y >= 0; --Y)
                {
                    DrawableTile ActiveTerrain = Owner.ArrayTile[X, Y];
                    Terrain3D ActiveTerrain3D = ActiveTerrain.Terrain3DInfo;
                    if (ActiveTerrain3D.TerrainStyle == Terrain3D.TerrainStyles.Invisible)
                    {
                        continue;
                    }

                    float Z = Owner.ArrayTerrain[X, Y].WorldPosition.Z;
                    float MinZ = Z - Owner.ArrayTerrain[X, Y].Height * Map.LayerHeight;
                    float ZFront = MinZ;
                    float ZBack = MinZ;
                    float ZRight = MinZ;
                    float ZLeft = MinZ;
                    if (Y + 1 < Map.MapSize.Y && ConsiderTerrain(Owner.ArrayTile[X, Y + 1].Terrain3DInfo.TerrainStyle))
                    {
                        ZFront = Owner.ArrayTerrain[X, Y + 1].WorldPosition.Z;
                    }
                    if (Y - 1 >= 0 && ConsiderTerrain(Owner.ArrayTile[X, Y - 1].Terrain3DInfo.TerrainStyle))
                    {
                        ZBack = Owner.ArrayTerrain[X, Y - 1].WorldPosition.Z;
                    }
                    if (X - 1 >= 0 && ConsiderTerrain(Owner.ArrayTile[X - 1, Y].Terrain3DInfo.TerrainStyle))
                    {
                        ZLeft = Owner.ArrayTerrain[X - 1, Y].WorldPosition.Z;
                    }
                    if (X + 1 < Map.MapSize.X && ConsiderTerrain(Owner.ArrayTile[X + 1, Y].Terrain3DInfo.TerrainStyle))
                    {
                        ZRight = Owner.ArrayTerrain[X + 1, Y].WorldPosition.Z;
                    }

                    Point Location = ActiveTerrain.Origin.Location;
                    Point TextureSize = Map.TileSize;

                    List<Tile3D> ListNew3DTile;

                    if (ActiveTerrain.TilesetIndex == 0 || Owner.ArrayTerrain[X, Y].TerrainTypeIndex > 0)
                    {
                        TextureSize = new Point(128, 128);

                        switch (Map.TerrainHolder.ListTerrainType[Owner.ArrayTerrain[X, Y].TerrainTypeIndex])
                        {
                            case TerrainSorcererStreet.FireElement:
                                Location = new Point(0, 0);
                                break;

                            case TerrainSorcererStreet.WaterElement:
                                Location = new Point(128 * 3, 0);
                                break;

                            case TerrainSorcererStreet.EarthElement:
                                Location = new Point(128 * 1, 0);
                                break;

                            case TerrainSorcererStreet.AirElement:
                                Location = new Point(128 * 2, 0);
                                break;

                            case TerrainSorcererStreet.NorthTower:
                                Location = new Point(0, 128);
                                break;

                            case TerrainSorcererStreet.SouthTower:
                                Location = new Point(128, 128);
                                break;

                            case TerrainSorcererStreet.EastTower:
                                Location = new Point(128 * 2, 128);
                                break;

                            case TerrainSorcererStreet.WestTower:
                                Location = new Point(128 * 3, 128);
                                break;

                            case TerrainSorcererStreet.Castle:
                                Location = new Point(128 * 4, 128);
                                break;

                            case TerrainSorcererStreet.Temple:
                            case TerrainSorcererStreet.Shrine:
                            case TerrainSorcererStreet.Fountain:
                                Location = new Point(128 * 5, 128);
                                break;

                            case TerrainSorcererStreet.FortuneTeller:
                                Location = new Point(128 * 6, 128);
                                break;
                        }

                        ListNew3DTile = ActiveTerrain3D.CreateTile3D(0, Location, X * Map.TileSize.X, Y * Map.TileSize.Y, Z, MinZ, Map.TileSize, TextureSize, ListTileset, ZFront, ZBack, ZLeft, ZRight, 0);
                    }
                    else
                    {
                        ListNew3DTile = ActiveTerrain3D.CreateTile3D(ActiveTerrain.TilesetIndex, Location, X * Map.TileSize.X, Y * Map.TileSize.Y, Z, MinZ, Map.TileSize, TextureSize, ListTileset, ZFront, ZBack, ZLeft, ZRight, 0);
                    }


                    Tile3D TopTile = ListNew3DTile[0];
                    if (TopTile.ArrayVertex.Length == 4)
                    {
                        float TextureWidth = Map.TileSize.X / (float)Map.sprTileset.Width / 4;
                        float TextureHeight = Map.TileSize.Y / (float)Map.sprTileset.Height / 4;

                        TopTile.ArrayVertex[0] = new VertexPositionNormalTexture(TopTile.ArrayVertex[0].Position, TopTile.ArrayVertex[0].Normal, new Vector2(TopTile.ArrayVertex[0].TextureCoordinate.X - TextureWidth, TopTile.ArrayVertex[0].TextureCoordinate.Y - TextureHeight));
                        TopTile.ArrayVertex[1] = new VertexPositionNormalTexture(TopTile.ArrayVertex[1].Position, TopTile.ArrayVertex[1].Normal, new Vector2(TopTile.ArrayVertex[1].TextureCoordinate.X + TextureWidth, TopTile.ArrayVertex[1].TextureCoordinate.Y - TextureHeight));
                        TopTile.ArrayVertex[2] = new VertexPositionNormalTexture(TopTile.ArrayVertex[2].Position, TopTile.ArrayVertex[2].Normal, new Vector2(TopTile.ArrayVertex[2].TextureCoordinate.X - TextureWidth, TopTile.ArrayVertex[2].TextureCoordinate.Y + TextureHeight));
                        TopTile.ArrayVertex[3] = new VertexPositionNormalTexture(TopTile.ArrayVertex[3].Position, TopTile.ArrayVertex[3].Normal, new Vector2(TopTile.ArrayVertex[3].TextureCoordinate.X + TextureWidth, TopTile.ArrayVertex[3].TextureCoordinate.Y + TextureHeight));
                    }

                    if (ListIgnoredTerrain.Contains(ActiveTerrain))
                    {
                        foreach (Tile3D ActiveTile in ListNew3DTile)
                        {
                            if (!DicHiddenTile3DByTileset.ContainsKey(ActiveTile.TilesetIndex))
                            {
                                Tile3DHolder NewTile3DHolder = new Tile3DHolder(MapEffect, ListTileset[ActiveTile.TilesetIndex]);
                                NewTile3DHolder.Effect3D.Parameters["TextureAlpha"].SetValue(0.5f);

                                DicHiddenTile3DByTileset.Add(ActiveTile.TilesetIndex, NewTile3DHolder);
                            }

                            if (!DicTile3DByLayerByTileset[LayerIndex].ContainsKey(ActiveTile.TilesetIndex))
                            {
                                DicTile3DByLayerByTileset[LayerIndex].Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, ListTileset[ActiveTile.TilesetIndex]));
                            }

                            DicHiddenTile3DByTileset[ActiveTile.TilesetIndex].AddTile(ActiveTile);
                            DicTile3DByLayerByTileset[LayerIndex][ActiveTile.TilesetIndex].AddTile(ActiveTile);
                        }
                    }
                    else
                    {
                        foreach (Tile3D ActiveTile in ListNew3DTile)
                        {
                            if (!DicTile3DByTileset.ContainsKey(ActiveTile.TilesetIndex))
                            {
                                DicTile3DByTileset.Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, ListTileset[ActiveTile.TilesetIndex]));
                            }

                            if (!DicTile3DByLayerByTileset[LayerIndex].ContainsKey(ActiveTile.TilesetIndex))
                            {
                                DicTile3DByLayerByTileset[LayerIndex].Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, ListTileset[ActiveTile.TilesetIndex]));
                            }

                            DicTile3DByTileset[ActiveTile.TilesetIndex].AddTile(ActiveTile);
                            DicTile3DByLayerByTileset[LayerIndex][ActiveTile.TilesetIndex].AddTile(ActiveTile);
                        }

                        AddLandBorder(Owner.ArrayTerrain[X, Y], X, Y, Z + 0.05f);
                    }
                }
            }

            for (int L = 0; L < Owner.ListSubLayer.Count; L++)
            {
                CreateMap(Map, Owner.ListSubLayer[L], LayerIndex);
            }
        }

        private bool ConsiderTerrain(Terrain3D.TerrainStyles TerrainInfo)
        {
            return TerrainInfo != Terrain3D.TerrainStyles.Invisible && TerrainInfo != Terrain3D.TerrainStyles.SlopeBackToFront && TerrainInfo != Terrain3D.TerrainStyles.SlopeFrontToBack
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeLeftToRight && TerrainInfo != Terrain3D.TerrainStyles.SlopeRightToLeft;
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
            if (Map.ActivePlatform == null && (!Map.IsAPlatform || Map.IsPlatformActive) && !Map.IsServer)
            {
                int X = (int)Map.CursorPositionVisible.X / Map.TileSize.X;
                int Y = (int)Map.CursorPositionVisible.Y / Map.TileSize.Y;
                float Z = Map.LayerManager.ListLayer[(int)Map.CursorPosition.Z].ArrayTerrain[X, Y].WorldPosition.Z + 0.3f;
                DrawableTile ActiveTerrain = Map.LayerManager.ListLayer[(int)Map.CursorPosition.Z].ArrayTile[X, Y];
                Terrain3D ActiveTerrain3D = ActiveTerrain.Terrain3DInfo;
                Cursor = ActiveTerrain3D.CreateTile3D(0, Point.Zero, X, Y, Z, Map.CursorPosition.Z + 0.3f, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, Z, Z, Z, Z, 0)[0];
            }

            if (!Map.IsAPlatform && !Map.IsServer)
            {
                Vector3 ActivePlayerPosition = Map.CursorPosition;
                if (Map.ActivePlatform != null)
                {
                    ActivePlayerPosition = ((SorcererStreetMap)Map.ActivePlatform.Map).ListPlayer[Map.ActivePlayerIndex].GamePiece.Position;
                }
                else if (Map.ListPlayer.Count > 0)
                {
                    if (Map.MovementAnimation.Contains(Map.ListPlayer[Map.ActivePlayerIndex].GamePiece))
                    {
                        ActivePlayerPosition = Map.MovementAnimation.GetPosition(Map.ListPlayer[Map.ActivePlayerIndex].GamePiece);
                    }
                    else
                    {
                        ActivePlayerPosition = Map.ListPlayer[Map.ActivePlayerIndex].GamePiece.Position;
                    }
                }

                SetTarget(new Vector3(ActivePlayerPosition.X, ActivePlayerPosition.Z, ActivePlayerPosition.Y));
                Camera.Update(gameTime);
            }

            DicDrawablePointPerColor.Clear();
            ListDrawableArrowPerColor.Clear();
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

                ActivePlayer.GamePiece.EnsureGltf(Map.Content);
                if (ActivePlayer.GamePiece.UnitGltfModel != null)
                {
                    ActivePlayer.GamePiece.UnitGltfModel.Update(gameTime);
                }
                else if (ActivePlayer.GamePiece.Unit3DModel != null)
                {
                    ActivePlayer.GamePiece.Unit3DModel.Update(gameTime);
                }
            }

            foreach (TerrainSorcererStreet ActiveTerrain in Map.ListSummonedCreature)
            {
                bool ControlledBySpell = Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last()is ActionPanelSpellPresentation SpellPanel
                    && SpellPanel.ControlsAnimation(ActiveTerrain.DefendingCreature);
                ActiveTerrain.DefendingCreature.GamePiece.UpdateArrival(gameTime);
                ActiveTerrain.DefendingCreature.GamePiece.EnsureGltf(Map.Content);
                if (!ControlledBySpell && ActiveTerrain.DefendingCreature.GamePiece.UnitGltfModel != null)
                {
                    ActiveTerrain.DefendingCreature.GamePiece.UnitGltfModel.Update(gameTime);
                }
            }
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

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
            {
                Matrix World;

                if (Map.Camera3DOverride != null)
                {
                    World = NewWorld * Map.Camera3DOverride.View;
                }
                else
                {
                    World = NewWorld * Map.Camera3D.View;
                }

                worldInverse = Matrix.Invert(World);

                ActiveTileSet.Value.Effect3D.Parameters["World"].SetValue(Matrix.Transpose(NewWorld));
                ActiveTileSet.Value.Effect3D.Parameters["WorldInverseTranspose"].SetValue(worldInverse);
            }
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
                Visible3DPosition = new Vector3(Map.ActivePlatform.Map.CursorTerrain.WorldPosition.X * Map.ActivePlatform.Map.TileSize.X, Map.ActivePlatform.Map.CursorTerrain.WorldPosition.Z * Map.LayerHeight, Map.ActivePlatform.Map.CursorTerrain.WorldPosition.Y * Map.ActivePlatform.Map.TileSize.Y);
            }

            Vector3 Position2D = GameScreen.GraphicsDevice.Viewport.Project(Visible3DPosition, PolygonEffect.Projection, PolygonEffect.View, Matrix.Identity);

            BaseMenuPosition.X = (int)Position2D.X;
            BaseMenuPosition.Y = (int)Position2D.Y;

            return BaseMenuPosition;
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

                ListDrawableArrowPerColor.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition, GetCursorTextureOffset(Previous, ActivePoint, Next), ActivePoint.Owner.TileSize, new Point(Map.sprCursorPath.Width, Map.sprCursorPath.Height), 0));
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
            CreateMap(Map, Map.LayerManager);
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
                foreach (TerrainSorcererStreet ActiveSquad in ActivePlayer.ListSummonedCreature)
                {
                    if (ActiveSquad.LayerIndex + 1 < Map.LayerManager.ListLayer.Count)
                    {
                        MapLayer ActiveLayer = Map.LayerManager.ListLayer[(int)ActiveSquad.LayerIndex + 1];
                        int PosX = (int)ActiveSquad.GridPosition.X;
                        int PosY = (int)ActiveSquad.GridPosition.Y;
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

        private static List<Player> FindPlayersOnGrid(SorcererStreetMap Map, Vector3 WorldPosition)
        {
            Vector3 GridPosition = Map.ConvertToGridPosition(WorldPosition);
            int GridX = (int)GridPosition.X;
            int GridY = (int)GridPosition.Y;
            int LayerIndex = (int)GridPosition.Z;
            List<Player> ListPlayerFound = new List<Player>();

            foreach (Player ActivePlayer in Map.ListPlayer)
            {
                if (ActivePlayer.TeamIndex < 0)
                {
                    continue;
                }
                Vector3 PlayerGridPosition = Map.ConvertToGridPosition(ActivePlayer.GamePiece.Position);
                if (PlayerGridPosition.X == GridX && PlayerGridPosition.Y == GridY && PlayerGridPosition.Z == LayerIndex)
                {
                    ListPlayerFound.Add(ActivePlayer);
                }
            }

            return ListPlayerFound;
        }

        internal static Matrix GetCreatureWorld(SorcererStreetMap Map, CreatureCard Creature, float Scale = 0.2f)
        {
            Vector3 Position = Creature.GamePiece.Position;
            if (FindPlayersOnGrid(Map, Position).Count > 0)
            {
                Position.X += Map.TileSize.X / 2;
                Position.Y += Map.TileSize.Y / 2;
                Scale *= 0.5f;
            }
            return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
        }

        public void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            Camera3D DrawCamera = Map.Camera3D;
            if (Map.Camera3DOverride != null)
            {
                DrawCamera = Map.Camera3DOverride;
            }
            Matrix View = DrawCamera.View;
            Matrix World = PolygonEffect.World;
            Vector3 CameraPosition = DrawCamera.CameraPosition3D;
            PolygonEffect.Projection = DrawCamera.Projection;
            PolygonEffect.View = View;
            Matrix ViewProjection = View * PolygonEffect.Projection;
            Matrix WorldViewProjection = World * ViewProjection;
            ColorEffect.Parameters["ViewProjection"].SetValue(ViewProjection);

            DrawMap(g, View, WorldViewProjection);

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
            DrawPlayers(g, View);

            DrawCreatures(g, View);

            DrawDelayedAttacks(g);

            DrawPERAttacks(g, View);

            DrawEnchants(g, View);
            Map.DrawRelocationLandChanges(g.GraphicsDevice, View, PolygonEffect.Projection);

            if (Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last() is ActionPanelSpellPresentation SpellPresentation)
            {
                SpellPresentation.DrawEffect(View, PolygonEffect.Projection);
            }

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicHiddenTile3DByTileset)
            {
                ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                ActiveTileSet.Value.Draw(g.GraphicsDevice);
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
                bool DrawUpperLayers = !IsCursorHiddenByWall();

                if (DrawUpperLayers || Map.IsEditor)
                {
                    if (Map.IsEditor && Map.Show3DObjects)
                    {
                        foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
                        {
                            ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                            ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                            ActiveTileSet.Value.Draw(g.GraphicsDevice);
                        }
                    }

                    for (int L = 0; L < Map.LayerManager.ListLayer.Count; L++)
                    {
                        DrawItems(g, View, Map.LayerManager.ListLayer[L], false);
                    }
                }
                else
                {
                    int MaxLayerIndex = Map.LayerManager.ListLayer.Count;
                    if (!DrawUpperLayers)
                    {
                        MaxLayerIndex = (int)Map.CursorPosition.Z + 1;
                    }

                    for (int L = 0; L < MaxLayerIndex; L++)
                    {
                        if (Map.IsEditor)
                        {
                            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByLayerByTileset[L])
                            {
                                ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                                ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                                ActiveTileSet.Value.Draw(g.GraphicsDevice);
                            }
                        }

                        DrawItems(g, View, Map.LayerManager.ListLayer[L], false);
                    }
                }
            }
            else
            {
                foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByLayerByTileset[Map.ShowLayerIndex])
                {
                    ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                    ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                    ActiveTileSet.Value.Draw(g.GraphicsDevice);
                }

                DrawItems(g, View, Map.LayerManager.ListLayer[Map.ShowLayerIndex], false);
            }

            foreach (Tile3DHolder BorderHolder in ListTileBorderHolder)
            {
                BorderHolder.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                BorderHolder.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                BorderHolder.Draw(g.GraphicsDevice);
            }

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
                Owner.ListProp[P].Draw3D(GameScreen.GraphicsDevice, View, g);
            }

            for (int P = 0; P < Owner.ListAttackPickup.Count; ++P)
            {
                Owner.ListAttackPickup[P].Attack3D.SetViewMatrix(View);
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
            float DistanceFromPlayerMax = (float)Map.TileSize.X * Map.TileSize.X + Map.TileSize.Y * Map.TileSize.Y;
            float ScaleMin = 0.7f;
            float OffsetMax = 0.75f;
            ListAlreadyDrawnPlayer.Clear();
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player ActivePlayer = Map.ListPlayer[P];
                //If it's dead, don't draw it unless it's an event unit.
                if (ActivePlayer.GamePiece == null)
                {
                    continue;
                }

                if (ListAlreadyDrawnPlayer.Contains(ActivePlayer))
                {
                    continue;
                }

                ListAlreadyDrawnPlayer.Add(ActivePlayer);
                FindNearbyPlayers(ActivePlayer);
                DrawPlayer(g, View, ActivePlayer, Vector3.Zero, 1f);
                Vector3 CurrentPosition = ActivePlayer.GamePiece.Position;
                if (Map.MovementAnimation.Contains(ActivePlayer.GamePiece))
                {
                    CurrentPosition = Map.MovementAnimation.GetPosition(ActivePlayer.GamePiece);
                }

                int NearbyPlayerIndex = 0;
                foreach (Player NearbyPlayer in ListNearbyPlayer)
                {
                    ListAlreadyDrawnPlayer.Add(NearbyPlayer);
                    float Scale = 1f;
                    float DistanceX = NearbyPlayer.GamePiece.X - CurrentPosition.X;
                    float DistanceY = NearbyPlayer.GamePiece.Y - CurrentPosition.Y;
                    float DistanceFromPlayer = (float)DistanceX * DistanceX + DistanceY * DistanceY;
                    float Ratio = DistanceFromPlayer / DistanceFromPlayerMax;
                    float ScaleRatio = (1 - ScaleMin) * Ratio;
                    Scale = ScaleMin + ScaleRatio;
                    float OffsetX = NearbyPlayerIndex % 2;
                    float OffsetY = NearbyPlayerIndex / 2;
                    Vector3 Offset = new Vector3(OffsetX * Map.TileSize.X * OffsetMax - (Map.TileSize.X / 2) * OffsetMax, OffsetY * Map.TileSize.Y * OffsetMax - (Map.TileSize.Y / 2) * OffsetMax, 0);
                    DrawPlayer(g, View, NearbyPlayer, Offset, Scale);
                    ++NearbyPlayerIndex;
                }
            }
        }

        private void DrawPlayer(CustomSpriteBatch g, Matrix View, Player ActivePlayer, Vector3 Offset, float Scale)
        {
            if (Map.MovementAnimation.Contains(ActivePlayer.GamePiece))
            {
                Vector3 CurrentPosition = Map.MovementAnimation.GetPosition(ActivePlayer.GamePiece);
                if (ActivePlayer.GamePiece.ItemHeld != null)
                {
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetViewMatrix(View);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetPosition(CurrentPosition.X * Map.TileSize.X, (CurrentPosition.Z + 1f) * Map.LayerHeight, (CurrentPosition.Y - 0.5f) * Map.TileSize.Y);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.Draw(GameScreen.GraphicsDevice);
                }

                if (ActivePlayer.GamePiece.UnitGltfModel != null || ActivePlayer.GamePiece.Unit3DModel != null)
                {
                    DrawPlayerBody(g, View, ActivePlayer, CurrentPosition, 1f, true);
                }
                else
                {
                    ActivePlayer.GamePiece.Unit3DSprite.SetViewMatrix(View);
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
                if (ActivePlayer.GamePiece.ItemHeld != null)
                {
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetViewMatrix(View);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.SetPosition(CurrentPosition.X, CurrentPosition.Z + 1f * Map.LayerHeight, CurrentPosition.Y - 0.5f * Map.TileSize.Y);
                    ActivePlayer.GamePiece.ItemHeld.Item3D.Draw(GameScreen.GraphicsDevice);
                }

                if (ActivePlayer.GamePiece.UnitGltfModel != null || ActivePlayer.GamePiece.Unit3DModel != null)
                {
                    DrawPlayerBody(g, View, ActivePlayer, CurrentPosition, Scale, false);
                }
                else
                {
                    ActivePlayer.GamePiece.Unit3DSprite.SetViewMatrix(View);
                    ActivePlayer.GamePiece.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 0.5f * Map.LayerHeight, CurrentPosition.Y);
                    ActivePlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(false);
                    ActivePlayer.GamePiece.Unit3DSprite.UnitEffect3D.Parameters["Scale"].SetValue(Scale);
                    ActivePlayer.GamePiece.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }
        }

        private void FindNearbyPlayers(Player ActivePlayer)
        {
            ListNearbyPlayer.Clear();
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player OtherPlayer = Map.ListPlayer[P];
                //If it's dead, don't draw it unless it's an event unit.
                if (OtherPlayer.GamePiece == null || OtherPlayer == ActivePlayer)
                {
                    continue;
                }

                if (Math.Abs(ActivePlayer.GamePiece.Position.X - OtherPlayer.GamePiece.X) < Map.TileSize.X && Math.Abs(ActivePlayer.GamePiece.Position.Y - OtherPlayer.GamePiece.Y) < Map.TileSize.Y
                    && Math.Abs(ActivePlayer.GamePiece.Position.Z - OtherPlayer.GamePiece.Z) < Map.LayerHeight)
                {
                    ListNearbyPlayer.Add(OtherPlayer);
                }
            }
        }

        private void DrawPlayerBody(CustomSpriteBatch g, Matrix View, Player ActivePlayer, Vector3 Position, float Scale, bool Walking)
        {
            Matrix RotationMatrix = Matrix.Identity;
            if (ActivePlayer.GamePiece.Direction == UnitMapComponent.DirectionRight)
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

            Matrix Place = Matrix.CreateScale(0.2f * Scale) * RotationMatrix * Matrix.CreateTranslation(Position.X, Position.Z, Position.Y);
            ActivePlayer.GamePiece.EnsureGltf(Map.Content);
            if (ActivePlayer.GamePiece.UnitGltfModel != null)
            {
                ActivePlayer.GamePiece.UnitGltfModel.PlayAnimation(Walking ? 1 : 0);
                SorcererStreetGltf.Draw(ActivePlayer.GamePiece.UnitGltfModel, View, PolygonEffect.Projection, SorcererStreetGltf.Board(Place));
            }
            else
            {
                ActivePlayer.GamePiece.Unit3DModel.ModelToDraw.PlayAnimation(Walking ? "Walking" : "Idle");
                ActivePlayer.GamePiece.Unit3DModel.Draw3D(g.GraphicsDevice, View, PolygonEffect.Projection, Place);
            }
        }

        private void DrawCreatures(CustomSpriteBatch g, Matrix View)
        {
            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                Vector3 SpellScale = Map.ListActionMenuChoice.HasMainPanel && Map.ListActionMenuChoice.Last()is ActionPanelSpellPresentation SpellPanel ? SpellPanel.GetCreatureScale(
                    DefendingTerrain.DefendingCreature) : Vector3.One;
                SorcererStreetUnit Piece = DefendingTerrain.DefendingCreature.GamePiece;
                Matrix World = Matrix.CreateScale(Piece.ArrivalScale * SpellScale) * GetCreatureWorld(Map, DefendingTerrain.DefendingCreature);
                Piece.EnsureGltf(Map.Content);
                if (DefendingTerrain.DefendingCreature.GamePiece.UnitGltfModel != null)
                {
                    SorcererStreetGltf.Draw(DefendingTerrain.DefendingCreature.GamePiece.UnitGltfModel, View, PolygonEffect.Projection, SorcererStreetGltf.Board(World));
                }
                else
                {
                    DefendingTerrain.DefendingCreature.GamePiece.Unit3DModel.DisableLights();
                    DefendingTerrain.DefendingCreature.GamePiece.Unit3DModel.Draw3D(g.GraphicsDevice, View, PolygonEffect.Projection, World);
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
                Vector3 Position2D = g.GraphicsDevice.Viewport.Project(Visible3DPosition, PolygonEffect.Projection, View, Matrix.Identity);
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

            foreach (Tile3D DrawablePoint in ListDrawableArrowPerColor)
            {
                DrawablePoint.Draw(g.GraphicsDevice);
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

                if (ActivePlayer.Enchant != null && ActivePlayer.Enchant.sprIcon != null)
                {
                    ActivePlayer.Enchant.Unit3DSprite.SetViewMatrix(View);
                    ActivePlayer.Enchant.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 1.5f * Map.LayerHeight, CurrentPosition.Y);
                    ActivePlayer.Enchant.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }

            foreach (TerrainSorcererStreet DefendingTerrain in Map.ListSummonedCreature)
            {
                Vector3 CurrentPosition = DefendingTerrain.DefendingCreature.GamePiece.Position;
                if (DefendingTerrain.DefendingCreature.Enchant != null && DefendingTerrain.DefendingCreature.Enchant.sprIcon != null)
                {
                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetViewMatrix(View);
                    List<Player> ListPlayerOnTerrain = FindPlayersOnGrid(Map, DefendingTerrain.DefendingCreature.GamePiece.Position);
                    if (ListPlayerOnTerrain.Count > 0)
                    {
                        DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetPosition(CurrentPosition.X + Map.TileSize.X / 2, CurrentPosition.Z + 1f * Map.LayerHeight, CurrentPosition.Y + Map.TileSize.Y / 2);
                    }
                    else
                    {
                        DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.SetPosition(CurrentPosition.X, CurrentPosition.Z + 1.5f * Map.LayerHeight, CurrentPosition.Y);
                    }

                    DefendingTerrain.DefendingCreature.Enchant.Unit3DSprite.Draw(GameScreen.GraphicsDevice);
                }
            }
        }

        private void DrawDamageNumbers(CustomSpriteBatch g, Matrix View)
        {
            foreach (KeyValuePair<string, Vector3> ActiveAttack in DicDamageNumberByPosition)
            {
                Vector3 Visible3DPosition = new Vector3(ActiveAttack.Value.X, ActiveAttack.Value.Z * Map.LayerHeight, ActiveAttack.Value.Y);
                Vector3 Position = new Vector3(Visible3DPosition.X * Map.TileSize.X, Visible3DPosition.Y + 16, Visible3DPosition.Z * Map.TileSize.Y);

                Vector3 Position2D = g.GraphicsDevice.Viewport.Project(Position, PolygonEffect.Projection, View, Matrix.Identity);
                g.DrawString(Map.fntNonDemoDamage, ActiveAttack.Key, new Vector2(Position2D.X, Position2D.Y), Color.White);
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
