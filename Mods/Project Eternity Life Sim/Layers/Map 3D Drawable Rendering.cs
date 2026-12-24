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
    public partial class Map3DDrawable
    {
        public void BeginDraw(CustomSpriteBatch g)
        {
        }

        public void DrawCursor(CustomSpriteBatch g)
        {
            EnsureCursorTexture();
            if (Camera == null || PolygonEffect == null || sprCursor == null || Map.IsEditor)
            {
                return;
            }

            if ((Map.ActivePlatform != null || Map.IsAPlatform) && !Map.IsPlatformActive)
            {
                return;
            }

            RefreshCursor();
            if (Cursor == null)
            {
                return;
            }

            GraphicsDevice Device = g.GraphicsDevice;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            Viewport Pane = Device.Viewport;
            if (Pane.Height > 0)
            {
                PolygonEffect.Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Pane.Width / (float)Pane.Height, 1f, 10000f);
            }

            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            Matrix View = Camera.View;
            if (Map.Camera3DOverride != null)
            {
                View = Map.Camera3DOverride.View;
            }

            PolygonEffect.World = Matrix.CreateTranslation(ChunkOrigin.Near(Map.Chunk));
            PolygonEffect.View = View;
            PolygonEffect.Texture = sprCursor;
            PolygonEffect.CurrentTechnique.Passes[0].Apply();
            Cursor.Draw(Device);
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
        }

        public void DrawWater(CustomSpriteBatch g)
        {
            if (g == null || Camera == null || Map == null)
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            if (Pane.Height <= 0)
            {
                return;
            }

            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Pane.Width / (float)Pane.Height, 1f, 10000f);
            Matrix View = Camera.View;
            Vector3 CameraPosition = WorldAnchor.Render(Camera.CameraPosition3D);
            if (Map.Camera3DOverride != null && !Map.IsEditor)
            {
                View = Map.Camera3DOverride.View;
                CameraPosition = WorldAnchor.Render(Map.Camera3DOverride.CameraPosition3D);
            }

            IList<WaterVolume> ListVolumes;
            if (Map.Chunk != null && Map.Chunk.Water != null)
            {
                ListVolumes = Map.Chunk.Water;
            }
            else
            {
                ListVolumes = Map.Water;
            }
            WaterTracks Tracks;
            if (Map.Chunk == null)
            {
                Tracks = null;
            }
            else
            {
                Tracks = Map.Chunk.Tracks;
            }
            HeightField Ground;
            if (Map.Chunk == null)
            {
                Ground = null;
            }
            else
            {
                Ground = Map.Chunk.Heights;
            }
            WaterDraw.All(g.GraphicsDevice, Map.Content, ListVolumes, null, Tracks, View, Projection, ChunkOrigin.Near(Map.Chunk), CameraPosition, Ground, Map.Chunk);
        }

        public void Draw(CustomSpriteBatch g)
        {
            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            Viewport Pane = g.GraphicsDevice.Viewport;
            if (PolygonEffect != null && Pane.Height > 0 && Camera != null)
            {
                float AspectRatio = Pane.Width / (float)Pane.Height;
                PolygonEffect.Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, AspectRatio, 1f, 10000f);
            }
            if (Camera == null || PolygonEffect == null)
            {
                return;
            }

            Matrix View = Camera.View;
            Matrix World = PolygonEffect.World;
            Vector3 CameraPosition = WorldAnchor.Render(Camera.CameraPosition3D);

            if (Map.Camera3DOverride != null && !Map.IsEditor)
            {
                View = Map.Camera3DOverride.View;
                CameraPosition = WorldAnchor.Render(Map.Camera3DOverride.CameraPosition3D);
            }
            PolygonEffect.View = View;
            BoostLights();
            Matrix ViewProjection = View * PolygonEffect.Projection;
            Matrix WorldViewProjection = World * ViewProjection;
            ColorEffect.Parameters["ViewProjection"].SetValue(ViewProjection);

            bool DrawUpperLayers = !IsCursorHiddenByWall();
            RenderCostFrame Costs = LifeSimRenderResources.Get(g.GraphicsDevice).Costs;

            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);
            HeightDraw.Draw(g.GraphicsDevice, Map.Chunk, View, PolygonEffect.Projection);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Trees);
            ForestScatter.Draw(g.GraphicsDevice, Map.Chunk, View, PolygonEffect.Projection);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Trees);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Grass);
            GrassDraw.All(g.GraphicsDevice, Map.Chunk, View, PolygonEffect.Projection, CameraPosition);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Grass);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Landmarks);
            LandmarkDraw.Draw(g.GraphicsDevice, Map.Chunk, View, PolygonEffect.Projection);
            MeshChunk.Draw(g.GraphicsDevice, Map.Chunk, View, PolygonEffect.Projection);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Landmarks);
            // The grid's own map layers, vehicles, points and editor cursor count with the ground.
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);
            DrawMap(g, View, WorldViewProjection, DrawUpperLayers);

            DrawVehicles(g, View);

            DrawDrawablePoints(g);

            if (Map.IsEditor && Map.ShowCursor && ((Map.ActivePlatform == null && !Map.IsAPlatform) || Map.IsPlatformActive))
            {
                RefreshCursor();
                PolygonEffect.World = World;
                PolygonEffect.View = View;
                PolygonEffect.Texture = sprCursor;
                PolygonEffect.CurrentTechnique.Passes[0].Apply();
                g.GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                foreach (Tile3D CursorFace in ListEditorCursorFace)
                {
                    CursorFace.Draw(g.GraphicsDevice);
                }

                g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            }

            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);
            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            g.GraphicsDevice.RasterizerState = RasterizerState.CullCounterClockwise;
            bool Watching = Camera != null && Vector3.DistanceSquared(Camera.LookAtTarget, Camera.CameraPosition3D) > 4f;
            MapInfo PieceChunk;

            if (Map.Chunk != null)
            {
                PieceChunk = Map.Chunk;
            }
            else
            {
                PieceChunk = Map.StandaloneInfo;
            }
            GraphicsDevice GraphicsDeviceBeforeSelection = g.GraphicsDevice;

            List<FurnitureItem> ListFurnitureBeforeSelection = Map.Furniture;

            List<BuildingItem> ListBuildingsBeforeSelection = Map.Buildings;

            Matrix ProjectionBeforeSelection = PolygonEffect.Projection;

            int ShownFloorBeforeSelection = Map.ShownFloor;

            bool HideFloorsAboveBeforeSelection = Map.HideFloorsAbove;

            Vector3 SelectedVector3BeforeSelection = ChunkOrigin.Near(PieceChunk);

            HeightField HeightsBeforeSelection = PieceChunk.Heights;

            Vector3 SelectedFocus2;

            if (Watching)
            {
                SelectedFocus2 = WorldAnchor.Render(Camera.LookAtTarget);
            }
            else
            {
                SelectedFocus2 = Vector3.Zero;
            }

            PieceSight Sight = PlacedBoxDraw.SightOf(View, ProjectionBeforeSelection, ShownFloorBeforeSelection, HideFloorsAboveBeforeSelection, SelectedFocus2, Watching);
            Sight.Visibility = Map.SceneVisibility;
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Pieces);
            Costs.BeginChunkGroup(g.GraphicsDevice, "Ground props ", PieceChunk, RenderCostFrame.Categories.Pieces, "Pieces");
            PlacedBoxDraw.AimPaths(ListBuildingsBeforeSelection);
            PlacedBoxDraw.Pieces(GraphicsDeviceBeforeSelection, ListFurnitureBeforeSelection, ListBuildingsBeforeSelection, SelectedVector3BeforeSelection, HeightsBeforeSelection, Sight);
            DroppedWeaponDraw.Draw(g.GraphicsDevice, PieceChunk, SelectedVector3BeforeSelection, Sight);
            FreedWeaponDraw.Draw(g.GraphicsDevice, PieceChunk, SelectedVector3BeforeSelection, Sight);
            Costs.EndPieceGroup(g.GraphicsDevice);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Pieces);
            if (PieceChunk.Structures != null)
            {
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Structures);
                ListNearPieces.Clear();
                StructureWorld.Near(PieceChunk, 0f, ListNearStructure, ListNearPieces);
                // Near lists the chunk's loose pieces first, then one group for each structure in ListNearStructure, in its order.
                for (int P = 1; P < ListNearPieces.Count; P++)
                {
                    PieceGroup ActiveGroup = ListNearPieces[P];
                    if (ReferenceEquals(ActiveGroup.Furniture, PieceChunk.LooseFurniture) && ReferenceEquals(ActiveGroup.Buildings, PieceChunk.LooseBuildings))
                    {
                        continue;
                    }

                    if (ActiveGroup.Furniture.Count == 0 && ActiveGroup.Buildings.Count == 0)
                    {
                        continue;
                    }

                    Vector3 StructureShift = ChunkOrigin.Near(PieceChunk) - new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    Costs.BeginStructureGroup(g.GraphicsDevice, ListNearStructure[P - 1], RenderCostFrame.Categories.Structures, "Pieces");
                    PlacedBoxDraw.AimPaths(ActiveGroup.Buildings);
                    PlacedBoxDraw.Pieces(g.GraphicsDevice, ActiveGroup.Furniture, ActiveGroup.Buildings, StructureShift, PieceChunk.Heights, Sight);
                    Costs.EndPieceGroup(g.GraphicsDevice);
                }

                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Structures);
            }
            IList<WaterVolume> ListVolumes;
            if (Map.Chunk != null && Map.Chunk.Water != null)
            {
                ListVolumes = Map.Chunk.Water;
            }
            else
            {
                ListVolumes = Map.Water;
            }
            WaterTracks Tracks;
            if (Map.Chunk == null)
            {
                Tracks = null;
            }
            else
            {
                Tracks = Map.Chunk.Tracks;
            }
            HeightField Ground;
            if (Map.Chunk == null)
            {
                Ground = null;
            }
            else
            {
                Ground = Map.Chunk.Heights;
            }
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
            WaterDraw.All(g.GraphicsDevice, Map.Content, ListVolumes, null, Tracks, View, PolygonEffect.Projection, ChunkOrigin.Near(Map.Chunk), CameraPosition, Ground, Map.Chunk);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.People);
            DrawPlayers(g, View, DrawUpperLayers);

            DrawDelayedAttacks(g, ViewProjection);

            DrawPERAttacks(g, View);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.People);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);

            foreach (Tile3DHolder ActivePlayerBorder in DicTileBorderPerPlayer.Values)
            {
                ActivePlayerBorder.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActivePlayerBorder.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                ActivePlayerBorder.Draw(g.GraphicsDevice);
            }

            foreach (Tile3DHolder ActivePlayerShadow in DicTileShadowPerPlayer.Values)
            {
                ActivePlayerShadow.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActivePlayerShadow.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);
                ActivePlayerShadow.Draw(g.GraphicsDevice);
            }

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicHiddenTile3DByTileset)
            {
                ActiveTileSet.Value.Effect3D.Parameters["WorldViewProj"].SetValue(ViewProjection);
                ActiveTileSet.Value.Effect3D.Parameters["CameraPosition"].SetValue(CameraPosition);

                ActiveTileSet.Value.Draw(g.GraphicsDevice);
            }

            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Ground);
            g.GraphicsDevice.DepthStencilState = DepthStencilState.Default;

            g.End();
            g.Begin();

            DrawDamageNumbers(g, View);
        }

        private void DrawMap(CustomSpriteBatch g, Matrix View, Matrix WorldViewProjection, bool DrawUpperLayers)
        {
            Vector3 CameraPosition = WorldAnchor.Render(Camera.CameraPosition3D);
            if (Map.Camera3DOverride != null && !Map.IsEditor)
            {
                CameraPosition = WorldAnchor.Render(Map.Camera3DOverride.CameraPosition3D);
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
                        MaxLayerIndex = (int)Map.CursorPosition.Z + 1;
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
                float TerrainZ = Owner.ArrayTerrain[(int)Owner.ListProp[P].Position.X, (int)Owner.ListProp[P].Position.Y].WorldPosition.Z;

                if (Owner.ListProp[P].Unit3D != null)
                {
                    Owner.ListProp[P].Unit3D.SetPosition((Owner.ListProp[P].Position.X + 0.5f) * Map.TileSize.X, (TerrainZ + 0.5f) * Map.LayerHeight, (Owner.ListProp[P].Position.Y + 0.5f) * Map.TileSize.Y);
                }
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

        private void DrawPlayers(CustomSpriteBatch g, Matrix View, bool DrawUpperLayers)
        {
            for (int P = 0; P < Map.ListCharacter.Count; P++)
            {
                PlayerCharacter ActiveCharacter = Map.ListCharacter[P];
                if (ActiveCharacter.Combat.HiddenFromBattle)
                {
                    continue;
                }
        
        
                if (Map.HideFloorsAbove && BuildFloor.Index(ActiveCharacter.Position.Z) > Map.ShownFloor)
                {
                    continue;
                }
        
        
                Color UnitColor;
                if (Constants.UnitRepresentationState == Constants.UnitRepresentationStates.Colored)
                {
                    UnitColor = Map.ListCharacter[P].Color;
                }
                else
                {
                    UnitColor = Color.White;
                }
        
        
                if (ActiveCharacter.Animation.BodyModel == null && ActiveCharacter.Unit3DSprite == null && ActiveCharacter.Unit3DModel == null)
                {
                    continue;
                }
        
        
                Vector3 Shift = ChunkOrigin.Near(Map.Chunk);
                if (ActiveCharacter.Unit3DSprite != null)
                {
                    ActiveCharacter.Unit3DSprite.SetViewMatrix(View);
        
                    ActiveCharacter.Unit3DSprite.SetPosition(ActiveCharacter.Position.X + Shift.X, ActiveCharacter.Position.Z + 16f + Shift.Y, ActiveCharacter.Position.Y + Shift.Z);
        
                    ActiveCharacter.Unit3DSprite.UnitEffect3D.Parameters["World"].SetValue(Matrix.Identity);
                    ActiveCharacter.Unit3DSprite.UnitEffect3D.Parameters["Greyscale"].SetValue(false);
                    ActiveCharacter.Unit3DSprite.UnitEffect3D.Parameters["Scale"].SetValue(0.35f);
                }
        
        
                ActiveCharacter.Rendering.Draw3DOnMap(GameScreen.GraphicsDevice, View, PolygonEffect.Projection, Shift, true);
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

        private void DrawDelayedAttacks(CustomSpriteBatch g, Matrix ViewProjection)
        {
        }

        private void DrawPERAttacks(CustomSpriteBatch g, Matrix View)
        {
        }

        private void DrawDamageNumbers(CustomSpriteBatch g, Matrix View)
        {
            foreach (KeyValuePair<string, Vector3> DamageNumber in DicDamageNumberByPosition)
            {
                Vector3 Visible3DPosition = new Vector3(DamageNumber.Value.X, DamageNumber.Value.Z * Map.LayerHeight, DamageNumber.Value.Y);
                Vector3 Position = new Vector3(Visible3DPosition.X * Map.TileSize.X, Visible3DPosition.Y + 16, Visible3DPosition.Z * Map.TileSize.Y);

                Vector3 Position2D = g.GraphicsDevice.Viewport.Project(Position, PolygonEffect.Projection, View, Matrix.Identity);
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
