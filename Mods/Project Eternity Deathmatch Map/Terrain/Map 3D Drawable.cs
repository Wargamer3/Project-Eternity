using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Vehicle;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class Map3DDrawable : ILayerHolderDrawable
    {
        protected Point MapSize { get { return Map.MapSize; } }

        const float CameraHeight = 200;
        const float CameraDistance = 300;
        const float CameraYaw = 0.2f;
        const float RealDistance = 255;
        public const float ViewDistance = 40000;//Every model and sprite of the map must use the same one, their depth is compared.

        private DeathmatchMap Map;

        private Effect MapEffect;
        private Effect ColorEffect;
        private BasicEffect PolygonEffect;
        private Camera3D Camera => Map.Camera3D;
        private Texture2D sprCursor;
        private Tile3D Cursor;
        private bool IsCursorOnMap;
        private List<Tile3D> ListEditorCursorFace;

        private Dictionary<int, Tile3DHolder> DicTileBorderPerPlayer;
        private Dictionary<int, Tile3DHolder> DicTileShadowPerPlayer;
        private Dictionary<int, Tile3DHolder> DicTile3DByTileset;
        private Dictionary<int, Dictionary<int, Tile3DHolder>> DicTile3DByLayerByTileset;
        private Dictionary<int, Tile3DHolder> DicHiddenTile3DByTileset = new Dictionary<int, Tile3DHolder>();
        private List<DrawableTile> ListIgnoredTerrain = new List<DrawableTile>();

        private Dictionary<Vector4, List<Tile3D>> DicDrawablePointPerColor;
        private List<Tile3D> ListDrawableArrowPerColor;
        private Dictionary<string, Vector3> DicDamageNumberByPosition;

        public Map3DDrawable(DeathmatchMap Map, LayerHolderDeathmatch LayerManager, GraphicsDevice g)
        {
            this.Map = Map;
            sprCursor = Map.sprCursor;
            ListEditorCursorFace = new List<Tile3D>();

            if (!Map.IsServer)
            {
                MapEffect = Map.Content.Load<Effect>("Shaders/Default Shader 3D 2");
                ColorEffect = Map.Content.Load<Effect>("Shaders/Color Only");
                ColorEffect.Parameters["t0"].SetValue(GameScreen.sprPixel);

                PolygonEffect = new BasicEffect(g);

                PolygonEffect.TextureEnabled = true;
                PolygonEffect.EnableDefaultLighting();

                float AspectRatio = g.Viewport.Width / (float)g.Viewport.Height;

                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4,
                                                                        AspectRatio,
                                                                        1, ViewDistance);
                PolygonEffect.Projection = Projection;

                PolygonEffect.World = Matrix.Identity;
                PolygonEffect.View = Matrix.Identity;

                MapEffect.Parameters["TextureAlpha"].SetValue(1);
                MapEffect.Parameters["World"].SetValue(Matrix.Transpose(PolygonEffect.World));

                Matrix worldInverse = Matrix.Invert(PolygonEffect.World);

                MapEffect.Parameters["WorldInverseTranspose"].SetValue(worldInverse);

                // Key light.
                MapEffect.Parameters["DirLight0Direction"].SetValue(new Vector3(-0.5265408f, -0.5735765f, -0.6275069f));
                MapEffect.Parameters["DirLight0DiffuseColor"].SetValue(new Vector3(1, 0.9607844f, 0.8078432f));
                MapEffect.Parameters["DirLight0SpecularColor"].SetValue(new Vector3(1, 0.9607844f, 0.8078432f));

                // Fill light.
                MapEffect.Parameters["DirLight1Direction"].SetValue(new Vector3(0.7198464f, 0.3420201f, 0.6040227f));
                MapEffect.Parameters["DirLight1DiffuseColor"].SetValue(new Vector3(0.9647059f, 0.7607844f, 0.4078432f));
                MapEffect.Parameters["DirLight1SpecularColor"].SetValue(Vector3.Zero);

                // Back light.
                MapEffect.Parameters["DirLight2Direction"].SetValue(new Vector3(0.4545195f, -0.7660444f, 0.4545195f));
                MapEffect.Parameters["DirLight2DiffuseColor"].SetValue(new Vector3(0.3231373f, 0.3607844f, 0.3937255f));
                MapEffect.Parameters["DirLight2SpecularColor"].SetValue(new Vector3(0.3231373f, 0.3607844f, 0.3937255f));

                Vector3 diffuseColor = Vector3.One;
                Vector3 emissiveColor = Vector3.Zero;
                Vector3 ambientLightColor = new Vector3(0.05333332f, 0.09882354f, 0.1819608f);
                Vector4 diffuse = new Vector4();
                Vector3 emissive = new Vector3();
                float alpha = 1;
                diffuse.X = diffuseColor.X * alpha;
                diffuse.Y = diffuseColor.Y * alpha;
                diffuse.Z = diffuseColor.Z * alpha;
                diffuse.W = alpha;

                emissive.X = (emissiveColor.X + ambientLightColor.X * diffuseColor.X) * alpha;
                emissive.Y = (emissiveColor.Y + ambientLightColor.Y * diffuseColor.Y) * alpha;
                emissive.Z = (emissiveColor.Z + ambientLightColor.Z * diffuseColor.Z) * alpha;

                MapEffect.Parameters["DiffuseColor"].SetValue(diffuse);
                MapEffect.Parameters["EmissiveColor"].SetValue(emissive);
                MapEffect.Parameters["SpecularColor"].SetValue(Vector3.One);
                MapEffect.Parameters["SpecularPower"].SetValue(64);

                MapEffect.Parameters["FogLimits"].SetValue(new Vector2(1200, 2000));
                MapEffect.Parameters["FogColor"].SetValue(new Vector3(0.0f, 0.0f, 0.0f));

                CreateMap(Map, LayerManager);

                float Z = LayerManager.ListLayer[0].ArrayTerrain[0, 0].WorldPosition.Z;
                DrawableTile ActiveTerrain = LayerManager.ListLayer[0].ArrayTile[0, 0];
                Terrain3D ActiveTerrain3D = ActiveTerrain.Terrain3DInfo;
                Cursor = ActiveTerrain3D.CreateTile3D(0, Point.Zero,
                    0, 0, 0, 0, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, Z, Z, Z, Z, 0)[0];
            }

            DicDrawablePointPerColor = new Dictionary<Vector4, List<Tile3D>>();
            ListDrawableArrowPerColor = new List<Tile3D>();
            DicDamageNumberByPosition = new Dictionary<string, Vector3>();

            if (Map.IsEditor)
            {
                Map.CursorPosition.X = Map.MapSize.X / 2 * Map.TileSize.X;
                Map.CursorPosition.Y = Map.MapSize.Y / 2 * Map.TileSize.Y;
                Map.CursorPosition.Z = (LayerManager.ListLayer.Count - 1) / 2;
            }
        }

        private void CreateMap(DeathmatchMap Map, LayerHolderDeathmatch LayerManager)
        {
            DicTileBorderPerPlayer = new Dictionary<int, Tile3DHolder>();
            DicTileShadowPerPlayer = new Dictionary<int, Tile3DHolder>();
            DicTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            DicHiddenTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            DicTile3DByLayerByTileset = new Dictionary<int, Dictionary<int, Tile3DHolder>>();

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

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                if (Map.ListPlayer[P].ListSquad.Count > 0)
                {
                    CreateUnitBorderAndShadow(P);
                }
            }
        }

        protected void CreateMap(DeathmatchMap Map, MapLayer Owner, int LayerIndex)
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

                    float Z = GetTileZ(Owner, X, Y);
                    float MinZ = Z - Owner.ArrayTerrain[X, Y].Height * Map.LayerHeight;
                    float ZFront = MinZ;
                    float ZBack = MinZ;
                    float ZRight = MinZ;
                    float ZLeft = MinZ;
                    if (Y + 1 < Map.MapSize.Y && ConsiderTerrain(Owner.ArrayTile[X, Y + 1].Terrain3DInfo.TerrainStyle))
                    {
                        ZFront = GetTileZ(Owner, X, Y + 1);
                    }
                    if (Y - 1 >= 0 && ConsiderTerrain(Owner.ArrayTile[X, Y - 1].Terrain3DInfo.TerrainStyle))
                    {
                        ZBack = GetTileZ(Owner, X, Y - 1);
                    }
                    if (X - 1 >= 0 && ConsiderTerrain(Owner.ArrayTile[X - 1, Y].Terrain3DInfo.TerrainStyle))
                    {
                        ZLeft = GetTileZ(Owner, X - 1, Y);
                    }
                    if (X + 1 < Map.MapSize.X && ConsiderTerrain(Owner.ArrayTile[X + 1, Y].Terrain3DInfo.TerrainStyle))
                    {
                        ZRight = GetTileZ(Owner, X + 1, Y);
                    }

                    List<Tile3D> ListNew3DTile = ActiveTerrain3D.CreateTile3D(ActiveTerrain.TilesetIndex, ActiveTerrain.Origin.Location,
                                            X * Map.TileSize.X, Y * Map.TileSize.Y, Z, MinZ,
                                            Map.TileSize, Map.TileSize, Map.ListTileSet, ZFront, ZBack, ZLeft, ZRight, 0);

                    if (ListIgnoredTerrain.Contains(ActiveTerrain))
                    {
                        foreach (Tile3D ActiveTile in ListNew3DTile)
                        {
                            if (!DicHiddenTile3DByTileset.ContainsKey(ActiveTile.TilesetIndex))
                            {
                                Tile3DHolder NewTile3DHolder = new Tile3DHolder(MapEffect, Map.ListTileSet[ActiveTile.TilesetIndex]);
                                NewTile3DHolder.Effect3D.Parameters["TextureAlpha"].SetValue(0.5f);
                                DicHiddenTile3DByTileset.Add(ActiveTile.TilesetIndex, NewTile3DHolder);
                            }

                            if (!DicTile3DByLayerByTileset[LayerIndex].ContainsKey(ActiveTile.TilesetIndex))
                            {
                                DicTile3DByLayerByTileset[LayerIndex].Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, Map.ListTileSet[ActiveTile.TilesetIndex]));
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
                                DicTile3DByTileset.Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, Map.ListTileSet[ActiveTile.TilesetIndex]));
                            }

                            if (!DicTile3DByLayerByTileset[LayerIndex].ContainsKey(ActiveTile.TilesetIndex))
                            {
                                DicTile3DByLayerByTileset[LayerIndex].Add(ActiveTile.TilesetIndex, new Tile3DHolder(MapEffect, Map.ListTileSet[ActiveTile.TilesetIndex]));
                            }

                            DicTile3DByTileset[ActiveTile.TilesetIndex].AddTile(ActiveTile);
                            DicTile3DByLayerByTileset[LayerIndex][ActiveTile.TilesetIndex].AddTile(ActiveTile);
                        }
                    }
                }
            }

            for (int L = 0; L < Owner.ListSubLayer.Count; L++)
            {
                CreateMap(Map, Owner.ListSubLayer[L], LayerIndex);
            }
        }

        /// <summary>
        /// The tiles are built where the map is before it becomes a platform, its World moves them.
        /// </summary>
        private float GetTileZ(MapLayer Owner, int GridX, int GridY)
        {
            return Owner.ArrayTerrain[GridX, GridY].WorldPosition.Z - Map.World.Translation.Y;
        }

        private bool ConsiderTerrain(Terrain3D.TerrainStyles TerrainInfo)
        {
            return TerrainInfo != Terrain3D.TerrainStyles.Invisible
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeBackToFront
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeFrontToBack
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeLeftToRight
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeRightToLeft;
        }

        private void Create3DCursor()
        {
            ListEditorCursorFace.Clear();

            int X = (int)Map.CursorPositionVisible.X;
            int Y = (int)Map.CursorPositionVisible.Y;
            float ZTop = (Map.CursorPosition.Z + 1) * Map.LayerHeight + 0.3f;
            float ZBottom = Map.CursorPosition.Z * Map.LayerHeight + 0.3f;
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

        public void Update(GameTime gameTime)
        {
            if (!Map.IsAPlatform && !Map.IsServer)
            {
                DeathmatchMap CursorMap = Map.GetMapAtPosition(Map.CursorPosition);
                Terrain CursorTerrain = Map.GetTerrain(Map.CursorPosition);

                //The cursor can cross the space between two platforms.
                IsCursorOnMap = CursorTerrain != null;
                if (IsCursorOnMap)
                {
                    Vector3 VisibleGridPosition = CursorMap.ConvertToGridPosition(Map.CursorPositionVisible);
                    Terrain VisibleTerrain = CursorMap.GetTerrainAtGridPosition((int)VisibleGridPosition.X, (int)VisibleGridPosition.Y, CursorTerrain.LayerIndex);
                    if (VisibleTerrain == null)
                    {
                        VisibleTerrain = CursorTerrain;
                    }

                    Cursor = Map.CreateTile3D(0, VisibleTerrain.WorldPosition + new Vector3(0, 0, 0.3f), Point.Zero, Map.TileSize, Map.TileSize, 0);
                }

                SetTarget(GetRenderPosition(CursorMap, new Vector3(Map.CursorPositionVisible.X, Map.CursorPositionVisible.Y, Map.CursorPosition.Z)));
                Camera.Update(gameTime);
            }

            DicDrawablePointPerColor.Clear();
            ListDrawableArrowPerColor.Clear();
            DicDamageNumberByPosition.Clear();
            if (Map.IsEditor)
            {
                Create3DCursor();
            }

            if (Map.IsAPlatform)
            {
                return;
            }

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                //If the selected unit have the order to move, draw the possible positions it can go to.
                foreach (Squad ActiveSquad in Map.ListPlayer[P].ListSquad)
                {
                    //If it's dead, don't draw it unless it's an event unit.
                    if ((ActiveSquad.CurrentLeader == null && !ActiveSquad.IsEventSquad)
                        || ActiveSquad.IsDead || ActiveSquad.CurrentLeader.Unit3DModel == null)
                        continue;

                    ActiveSquad.CurrentLeader.Unit3DModel.Update(gameTime);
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

            Camera.View = Matrix.CreateLookAt(Camera.CameraPosition3D, Target, Vector3.Up);
        }

        /// <summary>
        /// Where something that stands on the map is drawn, once the scenery that carries the map has moved it.
        /// </summary>
        private Vector3 GetRenderPosition(DeathmatchMap OwnerMap, Vector3 WorldPosition)
        {
            return Vector3.Transform(new Vector3(WorldPosition.X, WorldPosition.Z, WorldPosition.Y), OwnerMap.CarriedMovement);
        }

        private Matrix GetViewAtPosition(Matrix CameraView, Vector3 WorldPosition)
        {
            return Map.GetMapAtPosition(WorldPosition).CarriedMovement * CameraView;
        }

        public void SetWorld(Matrix NewWorld)
        {
            Matrix worldInverse = Matrix.Invert(NewWorld);

            MapEffect.Parameters["World"].SetValue(Matrix.Transpose(NewWorld));

            MapEffect.Parameters["WorldInverseTranspose"].SetValue(worldInverse);

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
            {
                Matrix World;

                if (Map.Camera3DOverride != null && !Map.IsEditor)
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

        public void SetCamera(Camera3D Camera)
        {
        }

        private bool IsCursorHiddenByWall()
        {
            Terrain CursorTerrain = Map.GetTerrain(Map.CursorPosition);
            if (CursorTerrain == null || CursorTerrain.Owner != Map)
            {
                return false;
            }

            int CursorX = CursorTerrain.GridPosition.X;
            int CursorLayer = (int)Map.ConvertToGridPosition(Map.CursorPosition).Z;
            for (int Y = CursorTerrain.GridPosition.Y; Y < Map.MapSize.Y; ++Y)
            {
                if (CursorLayer < Map.LayerManager.ListLayer.Count && Map.LayerManager.ListLayer[CursorLayer].ArrayTerrain[CursorX, Y].TerrainTypeIndex == UnitStats.TerrainWallIndex)
                {
                    return true;
                }
                ++CursorLayer;
            }

            return false;
        }

        public Point GetVisiblePosition(Vector3 WorldPosition)
        {
            Point BaseMenuPosition;

            Vector3 Visible3DPosition = GetRenderPosition(Map.GetMapAtPosition(WorldPosition), WorldPosition);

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
                if (ActivePoint.Owner != Map)
                {
                    continue;
                }

                ListDrawablePoint3D.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition + new Vector3(0, 0, 0.1f), Point.Zero, ActivePoint.Owner.TileSize, ActivePoint.Owner.TileSize, 0));
            }

            DicDrawablePointPerColor.Add(new Vector4(PointColor.R / 255f, PointColor.G / 255f, PointColor.B / 255f, PointColor.A / 255f), ListDrawablePoint3D);
        }

        public void AddDrawablePath(List<MovementAlgorithmTile> ListPoint)
        {
            for (int P = 1; P < ListPoint.Count; P++)
            {
                MovementAlgorithmTile ActivePoint = ListPoint[P];
                if (ActivePoint.Owner != Map)
                {
                    continue;
                }

                MovementAlgorithmTile Previous = ListPoint[P - 1];
                MovementAlgorithmTile Next = null;
                if (P + 1 < ListPoint.Count)
                {
                    Next = ListPoint[P + 1];
                }

                ListDrawableArrowPerColor.Add(Map.CreateTile3D(0, ActivePoint.WorldPosition + new Vector3(0, 0, 0.15f), MovementAlgorithm.GetMovementArrowTextureOffset(Previous, ActivePoint, Next), ActivePoint.Owner.TileSize, ActivePoint.Owner.TileSize, 0));
            }
        }

        public void AddDamageNumber(string Damage, Vector3 Position)
        {
            DicDamageNumberByPosition.Add(Damage, Position);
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
            CreateUnitBorderAndShadow(PlayerIndex);
        }

        public void UnitKilled(int PlayerIndex)
        {
            CreateUnitBorderAndShadow(PlayerIndex);
        }

        private void CreateUnitBorderAndShadow(int PlayerIndex)
        {
            if (!DicTileBorderPerPlayer.ContainsKey(PlayerIndex))
            {
                Color PlayerColor = Map.ListPlayer[PlayerIndex].Color;

                if (PlayerColor == Color.Red)
                {
                    Tile3DHolder NewTile3DHolder = new Tile3DHolder(MapEffect, Map.sprTileBorderRed);
                    NewTile3DHolder.Effect3D.Parameters["TextureAlpha"].SetValue(0.5f);
                    DicTileBorderPerPlayer.Add(PlayerIndex, NewTile3DHolder);
                }
                else
                {
                    Tile3DHolder NewTile3DHolder = new Tile3DHolder(MapEffect, Map.sprTileBorderBlue);
                    NewTile3DHolder.Effect3D.Parameters["TextureAlpha"].SetValue(0.5f);
                    DicTileBorderPerPlayer.Add(PlayerIndex, NewTile3DHolder);
                }
            }

            DicTileBorderPerPlayer[PlayerIndex].Clear();

            bool BorderCreated = false;
            foreach (Squad ActiveSquad in Map.ListPlayer[PlayerIndex].ListSquad)
            {
                Terrain ActiveTerrain = Map.GetTerrain(ActiveSquad.Position);
                if (ActiveTerrain == null || ActiveTerrain.Owner != Map)
                {
                    continue;
                }

                Vector3 SquareCorner = ActiveTerrain.WorldPosition;
                Tile3D BorderTile = Map.CreateTile3D(0, SquareCorner + new Vector3(0, 0, 0.05f), Point.Zero, Map.TileSize, Map.TileSize, 0);

                DicTileBorderPerPlayer[PlayerIndex].AddTile(BorderTile);
                BorderCreated = true;
            }

            if (BorderCreated)
            {
                foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTileBorderPerPlayer)
                {
                    ActiveTileSet.Value.Finish(GameScreen.GraphicsDevice);
                }
            }
            else
            {
                DicTileBorderPerPlayer.Remove(PlayerIndex);
            }

            if (!DicTileShadowPerPlayer.ContainsKey(PlayerIndex))
            {
                Tile3DHolder NewTile3DHolder = new Tile3DHolder(MapEffect, Map.sprUnitHover);
                NewTile3DHolder.Effect3D.Parameters["TextureAlpha"].SetValue(0.5f);

                DicTileShadowPerPlayer.Add(PlayerIndex, NewTile3DHolder);
            }

            DicTileShadowPerPlayer[PlayerIndex].Clear();

            bool ShadowCreated = false;
            foreach (Squad ActiveSquad in Map.ListPlayer[PlayerIndex].ListSquad)
            {
                if (ActiveSquad.IsOnGround)
                {
                    continue;
                }

                Terrain ActiveTerrain = Map.GetTerrain(ActiveSquad.Position);
                if (ActiveTerrain == null || ActiveTerrain.Owner != Map)
                {
                    continue;
                }

                Vector3 SquareCorner = ActiveTerrain.WorldPosition;
                Tile3D BorderTile = Map.CreateTile3D(0, SquareCorner + new Vector3(0, 0, 0.05f), Point.Zero, Map.TileSize, Map.TileSize, 0);
                DicTileShadowPerPlayer[PlayerIndex].AddTile(BorderTile);
                ShadowCreated = true;
            }

            if (ShadowCreated)
            {
                foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTileShadowPerPlayer)
                {
                    ActiveTileSet.Value.Finish(GameScreen.GraphicsDevice);
                }
            }
            else
            {
                DicTileShadowPerPlayer.Remove(PlayerIndex);
            }
        }

        private void FilterTerrainObscuringUnits()
        {
            ListIgnoredTerrain.Clear();

            foreach (Player ActivePlayer in Map.ListPlayer)
            {
                foreach (Squad ActiveSquad in ActivePlayer.ListSquad)
                {
                    Terrain SquadTerrain = Map.GetTerrain(ActiveSquad.Position);
                    if (SquadTerrain == null || SquadTerrain.Owner != Map)
                    {
                        continue;
                    }

                    if (SquadTerrain.LayerIndex + 1 < Map.LayerManager.ListLayer.Count)
                    {
                        MapLayer ActiveLayer = Map.LayerManager.ListLayer[SquadTerrain.LayerIndex + 1];
                        int PosX = SquadTerrain.GridPosition.X;
                        int PosY = SquadTerrain.GridPosition.Y;
                        Terrain UpperTerrain = ActiveLayer.ArrayTerrain[PosX, PosY];
                        DrawableTile UpperTile = ActiveLayer.ArrayTile[PosX, PosY];
                        TerrainType UpperTerrainType = Map.TerrainRestrictions.ListTerrainType[UpperTerrain.TerrainTypeIndex];

                        if (UpperTerrainType.ListRestriction.Count > 0 || UpperTile.Terrain3DInfo.TerrainStyle != Terrain3D.TerrainStyles.Invisible
                            && !ListIgnoredTerrain.Contains(UpperTile))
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
                        ActiveTerrain = ActiveLayer.ArrayTerrain[PosX, ActiveY];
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

        public void BeginDraw(CustomSpriteBatch g)
        {
        }

        public void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            Matrix CameraView = Map.Camera3D.View;
            Vector3 CameraPosition = Map.Camera3D.CameraPosition3D;

            if (Map.Camera3DOverride != null && !Map.IsEditor)
            {
                CameraView = Map.Camera3DOverride.View;
                CameraPosition = Map.Camera3DOverride.CameraPosition3D;
            }

            Matrix View = Map.CarriedMovement * CameraView;
            PolygonEffect.View = View;
            Matrix ViewProjection = View * PolygonEffect.Projection;
            Matrix WorldViewProjection = Map.World * ViewProjection;
            ColorEffect.Parameters["ViewProjection"].SetValue(ViewProjection);

            bool DrawUpperLayers = !IsCursorHiddenByWall();

            DrawMap(g, View, WorldViewProjection, DrawUpperLayers);

            DrawDrawablePoints(g);

            if (!Map.IsAPlatform)
            {
                DrawVehicles(g, View);

                PolygonEffect.View = GetViewAtPosition(CameraView, Map.CursorPosition);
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
                else if (IsCursorOnMap)
                {
                    Cursor.Draw(g.GraphicsDevice);
                }

                PolygonEffect.View = View;

                g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                DrawSquads(g, CameraView, DrawUpperLayers);

                DrawDelayedAttacks(g, CameraView);

                DrawPERAttacks(g, CameraView);

                ColorEffect.Parameters["ViewProjection"].SetValue(ViewProjection);
            }

            foreach (Tile3DHolder ActivePlayerBorder in DicTileBorderPerPlayer.Values)
            {
                ActivePlayerBorder.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActivePlayerBorder.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                ActivePlayerBorder.Draw(g.GraphicsDevice);
            }

            foreach (Tile3DHolder ActivePlayerBorder in DicTileShadowPerPlayer.Values)
            {
                ActivePlayerBorder.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActivePlayerBorder.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                ActivePlayerBorder.Draw(g.GraphicsDevice);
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

            if (!Map.IsAPlatform)
            {
                DrawDamageNumbers(g, View);
            }
        }

        private void DrawMap(CustomSpriteBatch g, Matrix View, Matrix WorldViewProjection, bool DrawUpperLayers)
        {
            Vector3 CameraPosition = Map.Camera3D.CameraPosition3D;
            if (Map.Camera3DOverride != null && !Map.IsEditor)
            {
                CameraPosition = Map.Camera3DOverride.CameraPosition3D;
            }

            if (Map.ShowLayerIndex == -1)
            {
                if (DrawUpperLayers || Map.IsEditor)
                {
                    foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
                    {
                        ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                        ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                        ActiveTileSet.Value.Draw(g.GraphicsDevice);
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
                        MaxLayerIndex = (int)Map.ConvertToGridPosition(Map.CursorPosition).Z + 1;
                    }

                    for (int L = 0; L < MaxLayerIndex; L++)
                    {
                        foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByLayerByTileset[L])
                        {
                            ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(WorldViewProjection);
                            ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                            ActiveTileSet.Value.Draw(g.GraphicsDevice);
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

            for (int P = 0; P < Owner.ListProp.Count; ++P)
            {
                Vector3 PropWorldPosition = GetItemWorldPosition(Owner, Owner.ListProp[P].Position);

                if (Owner.ListProp[P].Unit3D != null)
                {
                    Owner.ListProp[P].Unit3D.SetProjectionMatrix(PolygonEffect.Projection);
                    Owner.ListProp[P].Unit3D.SetPosition(PropWorldPosition.X, PropWorldPosition.Z + Map.LayerHeight / 2, PropWorldPosition.Y);
                }
                Owner.ListProp[P].Draw3D(GameScreen.GraphicsDevice,View, g);
            }

            for (int P = 0; P < Owner.ListAttackPickup.Count; ++P)
            {
                Owner.ListAttackPickup[P].Attack3D.SetViewMatrix(View);
                Owner.ListAttackPickup[P].Attack3D.SetProjectionMatrix(PolygonEffect.Projection);
                Vector3 PickupWorldPosition = GetItemWorldPosition(Owner, Owner.ListAttackPickup[P].Position);
                Owner.ListAttackPickup[P].Attack3D.SetPosition(PickupWorldPosition.X, PickupWorldPosition.Z, PickupWorldPosition.Y);
            }

            for (int P = 0; P < Owner.ListAttackPickup.Count; ++P)
            {
                Owner.ListAttackPickup[P].Attack3D.Draw(GameScreen.GraphicsDevice);
            }

            for (int I = 0; I < Owner.ListHoldableItem.Count; ++I)
            {
                Owner.ListHoldableItem[I].Item3D.SetViewMatrix(View);
                Owner.ListHoldableItem[I].Item3D.SetProjectionMatrix(PolygonEffect.Projection);
                Vector3 ItemWorldPosition = GetItemWorldPosition(Owner, Owner.ListHoldableItem[I].Position);
                Owner.ListHoldableItem[I].Item3D.SetPosition(ItemWorldPosition.X, ItemWorldPosition.Z, ItemWorldPosition.Y);
            }

            for (int I = 0; I < Owner.ListHoldableItem.Count; ++I)
            {
                Owner.ListHoldableItem[I].Item3D.Draw(GameScreen.GraphicsDevice);
            }
        }

        /// <summary>
        /// The Position of what lies on a layer is in tiles.
        /// </summary>
        private Vector3 GetItemWorldPosition(MapLayer Owner, Vector3 GridPosition)
        {
            return Map.GetCenterWorldPosition(Owner.ArrayTerrain[(int)GridPosition.X, (int)GridPosition.Y]);
        }

        private void DrawSquads(CustomSpriteBatch g, Matrix CameraView, bool DrawUpperLayers)
        {
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                //If the selected unit have the order to move, draw the possible positions it can go to.
                foreach (Squad ActiveSquad in Map.ListPlayer[P].ListSquad)
                {
                    //If it's dead, don't draw it unless it's an event unit.
                    if ((ActiveSquad.CurrentLeader == null && !ActiveSquad.IsEventSquad)
                        || ActiveSquad.IsDead
                        || (!DrawUpperLayers && ActiveSquad.Z > Map.CursorPosition.Z && Map.GetMapAtPosition(ActiveSquad.Position) == Map))
                        continue;

                    if (Map.MovementAnimation.Contains(ActiveSquad))
                    {
                        //The squad is already at the end of its path for the rules, only its picture walks.
                        Vector3 FinalPosition = ActiveSquad.Position;
                        ActiveSquad.SetPosition(Map.MovementAnimation.GetPosition(ActiveSquad));

                        if (ActiveSquad.CurrentLeader.Unit3DModel == null)
                        {
                            ActiveSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(true);
                        }
                        else
                        {
                            ActiveSquad.CurrentLeader.Unit3DModel.PlayAnimation("Walking");
                        }

                        ActiveSquad.Draw3DOnMap(GameScreen.GraphicsDevice, GetViewAtPosition(CameraView, ActiveSquad.Position), PolygonEffect.Projection);
                        ActiveSquad.SetPosition(FinalPosition);
                    }
                    else
                    {
                        Color UnitColor;
                        if (Constants.UnitRepresentationState == Constants.UnitRepresentationStates.Colored)
                            UnitColor = Map.ListPlayer[P].Color;
                        else
                            UnitColor = Color.White;

                        if (ActiveSquad.CurrentLeader.Unit3DModel == null)
                        {
                            ActiveSquad.CurrentLeader.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(!ActiveSquad.CanMove && P == Map.ActivePlayerIndex);
                        }
                        else
                        {
                            ActiveSquad.CurrentLeader.Unit3DModel.PlayAnimation("Idle");
                        }

                        ActiveSquad.Draw3DOnMap(GameScreen.GraphicsDevice, GetViewAtPosition(CameraView, ActiveSquad.Position), PolygonEffect.Projection);
                    }
                }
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

        private void DrawDelayedAttacks(CustomSpriteBatch g, Matrix CameraView)
        {
            int BorderX = (int)(Map.TileSize.X * 0.1);
            int BorderY = (int)(Map.TileSize.Y * 0.1);
            Point BorderSize = new Point((int)(Map.TileSize.X * 0.8), (int)(Map.TileSize.Y * 0.8));

            foreach (DelayedAttack ActiveAttack in Map.ListDelayedAttack)
            {
                if (ActiveAttack.ListAttackPosition.Count == 0)
                {
                    continue;
                }

                if (ActiveAttack.DrawableAttackPosition3D == null)
                {
                    ActiveAttack.DrawableAttackPosition3D = new Tile3DHolder(ColorEffect, GameScreen.sprPixel);
                    ActiveAttack.DrawableAttackPosition3D.Effect3D.Parameters["Color"].SetValue(Color.FromNonPremultiplied(139, 0, 0, 190).ToVector4());
                    foreach (MovementAlgorithmTile ActivePosition in ActiveAttack.ListAttackPosition)
                    {
                        Tile3D AttackTile = Map.CreateTile3D(0, ActivePosition.WorldPosition + new Vector3(BorderX, BorderY, 0.3f), Point.Zero, BorderSize, Map.TileSize, 0);
                        ActiveAttack.DrawableAttackPosition3D.AddTile(AttackTile);
                    }

                    ActiveAttack.DrawableAttackPosition3D.Finish(GameScreen.GraphicsDevice);

                    if (ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius > 0)
                    {
                        ActiveAttack.DrawableAttackExplosionPosition3D = new Tile3DHolder(ColorEffect, GameScreen.sprPixel);
                        ActiveAttack.DrawableAttackExplosionPosition3D.Effect3D.Parameters["Color"].SetValue(Color.FromNonPremultiplied(139, 0, 0, 140).ToVector4());
                        foreach (MovementAlgorithmTile ActivePosition in ActiveAttack.ListAttackPosition)
                        {
                            for (float OffsetX = -ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius; OffsetX < ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius; ++OffsetX)
                            {
                                for (float OffsetY = -ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius; OffsetY < ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius; ++OffsetY)
                                {
                                    if (Math.Abs(OffsetX) + Math.Abs(OffsetY) < ActiveAttack.ActiveAttack.ExplosionOption.ExplosionRadius)
                                    {
                                        Vector3 TileWorldPosition = ActivePosition.WorldPosition + Map.ConvertToWorldDistance(new Vector3(OffsetX, OffsetY, 0));
                                        if (!Map.IsInsideMap(TileWorldPosition))
                                        {
                                            continue;
                                        }

                                        Tile3D AttackTile = Map.CreateTile3D(0, TileWorldPosition + new Vector3(BorderX, BorderY, 0.3f), Point.Zero, BorderSize, Map.TileSize, 0);
                                        ActiveAttack.DrawableAttackExplosionPosition3D.AddTile(AttackTile);
                                    }
                                }
                            }
                        }
                        ActiveAttack.DrawableAttackExplosionPosition3D.Finish(GameScreen.GraphicsDevice);
                    }
                }

                Matrix ViewProjection = GetViewAtPosition(CameraView, ActiveAttack.ListAttackPosition[0].WorldPosition) * PolygonEffect.Projection;
                ActiveAttack.DrawableAttackPosition3D.Effect3D.Parameters["ViewProjection"].SetValue(ViewProjection);

                ActiveAttack.DrawableAttackPosition3D.Draw(g.GraphicsDevice);

                if (ActiveAttack.DrawableAttackExplosionPosition3D != null)
                {
                    ActiveAttack.DrawableAttackExplosionPosition3D.Effect3D.Parameters["ViewProjection"].SetValue(ViewProjection);

                    ActiveAttack.DrawableAttackExplosionPosition3D.Draw(g.GraphicsDevice);
                }
            }
        }

        private void DrawPERAttacks(CustomSpriteBatch g, Matrix CameraView)
        {
            foreach (PERAttack ActiveAttack in Map.ListPERAttack)
            {
                Vector3 CurrentPosition = ActiveAttack.Position;
                Matrix View = GetViewAtPosition(CameraView, CurrentPosition);

                if (ActiveAttack.Map3DComponent != null)
                {
                    ActiveAttack.Map3DComponent.SetViewMatrix(View);
                    ActiveAttack.Map3DComponent.SetProjectionMatrix(PolygonEffect.Projection);
                    ActiveAttack.Map3DComponent.Draw(g.GraphicsDevice);
                }
                else if (ActiveAttack.Unit3DModel != null)
                {
                    ActiveAttack.Unit3DModel.Draw(View, PolygonEffect.Projection, Matrix.CreateTranslation(CurrentPosition.X, CurrentPosition.Z, CurrentPosition.Y));
                }
            }
        }

        private void DrawDamageNumbers(CustomSpriteBatch g, Matrix View)
        {
            foreach (KeyValuePair<string, Vector3> ActiveAttack in DicDamageNumberByPosition)
            {
                Vector3 Visible3DPosition = GetRenderPosition(Map.GetMapAtPosition(ActiveAttack.Value), ActiveAttack.Value + new Vector3(0, 0, Map.LayerHeight / 2));

                Vector3 Position2D = g.GraphicsDevice.Viewport.Project(Visible3DPosition, PolygonEffect.Projection, View, Matrix.Identity);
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

            PolygonEffect.World = Matrix.Identity;
        }

        public void EndDraw(CustomSpriteBatch g)
        {
        }
    }
}
