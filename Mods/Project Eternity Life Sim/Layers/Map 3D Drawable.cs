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

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class Map3DDrawable : ILayerHolderDrawable
    {
        protected Point MapSize
        {
            get
            {
                return Map.MapSize;
            }
        }

        const float CameraHeight = 200;
        const float CameraDistance = 300;
        const float CameraYaw = 0.2f;
        const float RealDistance = 255;

        private LifeSimMap Map;

        private Effect MapEffect;
        private Effect ColorEffect;
        private BasicEffect PolygonEffect;
        private Camera3D Camera;
        private Texture2D sprCursor;
        private Tile3D Cursor;
        private List<Tile3D> ListEditorCursorFace;
        private List<Tile3D> ListAllTile;
        private readonly List<Structure> ListNearStructure;
        private readonly List<PieceGroup> ListNearPieces;

        private Dictionary<int, Tile3DHolder> DicTileBorderPerPlayer;
        private Dictionary<int, Tile3DHolder> DicTileShadowPerPlayer;
        private Dictionary<int, Tile3DHolder> DicTile3DByTileset;
        private Dictionary<int, Dictionary<int, Tile3DHolder>> DicTile3DByLayerByTileset;
        private Dictionary<int, Tile3DHolder> DicHiddenTile3DByTileset;
        private List<DrawableTile> ListIgnoredTerrain;

        private Dictionary<Vector4, List<Tile3D>> DicDrawablePointPerColor;
        private List<Tile3D> ListPathArrow;
        private Dictionary<string, Vector3> DicDamageNumberByPosition;

        public Map3DDrawable(LifeSimMap Map, LayerHolderLifeSim LayerManager, GraphicsDevice g)
        {
            ListNearStructure = new List<Structure>();
            ListNearPieces = new List<PieceGroup>();
            DicHiddenTile3DByTileset = new Dictionary<int, Tile3DHolder>();
            ListIgnoredTerrain = new List<DrawableTile>();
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

                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, AspectRatio, 1, 10000);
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
                /*
                float Z = LayerManager.ListLayer[0].ArrayTerrain[0, 0].WorldPosition.Z;
                DrawableTile ActiveTerrain = LayerManager.ListLayer[0].ArrayTile[0, 0];
                Terrain3D ActiveTerrain3D = ActiveTerrain.Terrain3DInfo;
                Cursor = ActiveTerrain3D.CreateTile3D(0, Point.Zero,
                    0, 0, 0, 0, Map.TileSize, Map.TileSize, new List<Texture2D>() { sprCursor }, Z, Z, Z, Z, 0)[0];*/
            }

            DicDrawablePointPerColor = new Dictionary<Vector4, List<Tile3D>>();
            ListPathArrow = new List<Tile3D>();
            DicDamageNumberByPosition = new Dictionary<string, Vector3>();

            if (Map.IsEditor)
            {
                Map.CursorPosition.X = Map.MapSize.X / 2 * Map.TileSize.X;
                Map.CursorPosition.Y = Map.MapSize.Y / 2 * Map.TileSize.Y;
                Map.CursorPosition.Z = (LayerManager.ListLayer.Count - 1) / 2;
            }
        }

        private void CreateMap(LifeSimMap Map, LayerHolderLifeSim LayerManager)
        {
            ListAllTile = new List<Tile3D>();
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

            SubmitChunkPhysics();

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
        }

        protected void CreateMap(LifeSimMap Map, MapLayer Owner, int LayerIndex)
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

                    List<Tile3D> ListNew3DTile = ActiveTerrain3D.CreateTile3D(ActiveTerrain.TilesetIndex, ActiveTerrain.Origin.Location, X * Map.TileSize.X, Y * Map.TileSize.Y, Z, MinZ, Map.TileSize, Map.TileSize, Map.ListTileSet, ZFront, ZBack, ZLeft, ZRight, 0);

                    if (ListIgnoredTerrain.Contains(ActiveTerrain))
                    {
                        foreach (Tile3D ActiveTile in ListNew3DTile)
                        {
                            ListAllTile.Add(ActiveTile);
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
                            ListAllTile.Add(ActiveTile);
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

        private bool ConsiderTerrain(Terrain3D.TerrainStyles TerrainInfo)
        {
            return TerrainInfo != Terrain3D.TerrainStyles.Invisible && TerrainInfo != Terrain3D.TerrainStyles.SlopeBackToFront && TerrainInfo != Terrain3D.TerrainStyles.SlopeFrontToBack
                && TerrainInfo != Terrain3D.TerrainStyles.SlopeLeftToRight && TerrainInfo != Terrain3D.TerrainStyles.SlopeRightToLeft;
        }

        public void Update(GameTime gameTime)
        {
            RefreshCursor();

            DicDrawablePointPerColor.Clear();
            ListPathArrow.Clear();
            DicDamageNumberByPosition.Clear();
            if (Map.IsEditor)
            {
                Create3DCursor();
            }

            Vector3 Shift = ChunkOrigin.Near(Map.Chunk);
            foreach (PlayerCharacter ActiveCharacter in Map.ListCharacter)
            {
                if (ActiveCharacter.SceneHold != null)
                {
                    continue;
                }

                if (!ActiveCharacter.Movement.DungeonPose)
                {
                    ActiveCharacter.Animation.PlayClipForBodyState(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }

                if (ActiveCharacter.Animation.BodyModel != null && !ActiveCharacter.Movement.DungeonPose)
                {
                    if (ActiveCharacter.Animation.BodySprings != null)
                    {
                        ActiveCharacter.Animation.BodySprings.World = ActiveCharacter.Rendering.GetBodyWorld(Shift);
                        ActiveCharacter.Animation.BodySprings.Seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
                    }

                    ActiveCharacter.Animation.BodyModel.Update(gameTime);
                    if (ActiveCharacter.Animation.FightOwnsPose)
                    {
                        ActiveCharacter.Movement.ShieldMovement.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                        ActiveCharacter.Animation.SecondWeapon.PoseBody(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                        ActiveCharacter.Animation.GrappleHold.PoseGrip(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                        ActiveCharacter.Animation.PoseFace(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                        continue;
                    }

                    ActiveCharacter.Animation.PoseParkourAnimation();
                    if (ActiveCharacter.Movement.Parkour != null && ActiveCharacter.Movement.Parkour.IsActive && !ActiveCharacter.Movement.TraversalEquipment.Preparing
                        && ActiveCharacter.Movement.Parkour.Kind == Traversal.LedgeClimb)
                    {
                        ParkourLedgeFeet.Apply(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    }
                    ActiveCharacter.Movement.Locomotion.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Movement.Sneak.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds), Shift, null);
                    ActiveCharacter.Movement.Jumping.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Movement.OneHandedMovement.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Movement.TwoHandedMovement.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Movement.ShieldMovement.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Animation.SecondWeapon.PoseBody(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    ActiveCharacter.Movement.TraversalEquipment.PoseBody(ActiveCharacter, Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                    FootPlant.Apply(ActiveCharacter, Shift);
                    if (ActiveCharacter.Animation.BodySprings != null)
                    {
                        ActiveCharacter.Animation.BodySprings.Pose(ActiveCharacter.Animation.BodyModel);
                    }

                    ActiveCharacter.Animation.PoseFace(Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds));
                }

                if (ActiveCharacter.Unit3DModel != null)
                {
                    ActiveCharacter.Unit3DModel.Update(gameTime);
                }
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

                if (Map.Camera3DOverride != null && !Map.IsEditor)
                {
                    World = NewWorld * Map.Camera3DOverride.View;
                }
                else
                {
                    World = NewWorld * Camera.View;
                }

                worldInverse = Matrix.Invert(World);

                ActiveTileSet.Value.Effect3D.Parameters["World"].SetValue(Matrix.Transpose(NewWorld));
                ActiveTileSet.Value.Effect3D.Parameters["WorldInverseTranspose"].SetValue(worldInverse);
            }
        }

        public void SetCamera(Camera3D Camera)
        {
            this.Camera = Camera;
        }

        void BoostLights()
        {
            float Boost = WeatherDraw.Light;
            Tint(MapEffect, Boost);
            Tint(DicTile3DByTileset, Boost);
            Tint(DicHiddenTile3DByTileset, Boost);
            if (DicTile3DByLayerByTileset == null)
            {
                return;
            }

            foreach (KeyValuePair<int, Dictionary<int, Tile3DHolder>> LayerTilesets in DicTile3DByLayerByTileset)
            {
                Tint(LayerTilesets.Value, Boost);
            }
        }

        static void Tint(Dictionary<int, Tile3DHolder> Tiles, float Boost)
        {
            if (Tiles == null)
            {
                return;
            }

            foreach (KeyValuePair<int, Tile3DHolder> TilesetEntry in Tiles)
            {
                if (TilesetEntry.Value != null)
                {
                    Tint(TilesetEntry.Value.Effect3D, Boost);
                }
            }
        }

        static void Tint(Effect Effect, float Boost)
        {
            if (Effect == null)
            {
                return;
            }

            Effect.Parameters["DirLight0Direction"].SetValue(-SkyDraw.KeyDirection);
            Effect.Parameters["DirLight0DiffuseColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["DirLight0SpecularColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["DirLight1Direction"].SetValue(-SkyDraw.FillDirection);
            Effect.Parameters["DirLight1DiffuseColor"].SetValue(SkyDraw.FillColor);
            Effect.Parameters["DirLight2Direction"].SetValue(SkyDraw.FillDirection);
            Effect.Parameters["DirLight2DiffuseColor"].SetValue(SkyDraw.FillColor * 0.35f);
            Effect.Parameters["DirLight2SpecularColor"].SetValue(SkyDraw.FillColor * 0.2f);
            EffectParameter Emissive = Effect.Parameters["EmissiveColor"];
            if (Emissive != null)
            {
                Emissive.SetValue(SkyDraw.SkyAmbient);
            }
        }

    }
}
