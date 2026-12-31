using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class NavMapGameManager
    {
        private const string WallPictureFolder = "Animations/Life Sim/Textures/";
        // Over the feet of the people of a chunk, with the wings of the largest.
        private const float PeopleHeadroom = 6f * PracticeMath.UnitsPerMeter;

        readonly List<Map3DDrawable> RenderCursors;
        readonly List<Map3DDrawable> RenderWater;
        readonly List<MapInfo> RenderTerrain;
        readonly List<MapInfo> ListVisibleForest;
        TimeSpan ForestFrameTime;
        readonly List<LifeSimMap> RenderGrids;
        public void DrawChunks(CustomSpriteBatch g, Camera3D Camera, Action<LifeSimMap> Prepare, ZoneDraft Draft = null, PlaySession Viewer = null)
        {
            DrawChunks(g, Camera, Prepare, Draft, Viewer, -1);
        }

        internal void DrawChunks(CustomSpriteBatch g, Camera3D Camera, Action<LifeSimMap> Prepare, ZoneDraft Draft, PlaySession Viewer, int VisibleFloor, SceneVisibility Visibility = null)
        {
            LifeSimRenderResources.SetContent(g.GraphicsDevice, Content);
            if (Camera == null)
            {
                UndergroundView.Reset();
                LandscapeView.Reset();
            }
            else
            {
                UndergroundView.Update(Camera.CameraPosition3D);
                LandscapeView.Update(Camera.CameraPosition3D);
            }

            g.End();
            LifeSimPassTimings PassTimings = LifeSimRenderResources.Get(g.GraphicsDevice).PassTimings;
            PassTimings.Enabled = ShowPassTimings;
            PassTimings.BeginFrame();
            RenderCostFrame Costs = LifeSimRenderResources.Get(g.GraphicsDevice).Costs;
            Costs.BeginFrame();
            Vector3 Look;
            if (Camera != null)
            {
                Look = Matrix.Invert(Camera.View).Translation;
                ViewedFrom = WorldAnchor.Absolute(Look);
            }
            else
            {
                Look = Vector3.Zero;
            }
            if (Camera != null)
            {
                SkyDraw.Light(Clock, this, Look);
                WindowPanes.Follow(Clock);
                if (!UndergroundView.IsInDungeon)
                {
                    PassTimings.BeginPass(LifeSimPassTimings.Passes.SkyClouds);
                    Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                    SkyDraw.PrepareClouds(g.GraphicsDevice, Look);
                    Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                    PassTimings.EndPass();
                }
            }

            TownMass.Prepare(this);
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Shadows);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Shadows);
            LifeSimRenderResources.Get(g.GraphicsDevice).Shadows.Render(g.GraphicsDevice, Viewer, this, Camera);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Shadows);
            PassTimings.EndPass();
            if (Camera != null && WeatherDraw.IsFallingInView(this, Camera, g.GraphicsDevice.Viewport.Bounds))
            {
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Weather);
                PrecipitationShelter.Prepare(g.GraphicsDevice, Camera.CameraPosition3D);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Weather);
            }

            if (Camera != null)
            {
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Reflection);
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
                Viewport ReflectionPane = g.GraphicsDevice.Viewport;
                Matrix ReflectionProjection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, ReflectionPane.Width / (float)Math.Max(1, ReflectionPane.Height), 1f, 10000f);
                WaterReflection.Prepare(g.GraphicsDevice, Viewer, Camera.View, ReflectionProjection, ListUpdatedMap);
                WakeMap.Prepare(g.GraphicsDevice, Camera.View);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
                PassTimings.EndPass();
            }
            SceneShade.Begin(g.GraphicsDevice);
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Lights);
            // The light gathering draws into its maps and atlases; it counts with the effects.
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
            TavernEffects Effects = LifeSimRenderResources.Get(g.GraphicsDevice).TavernEffects;
            if (Camera != null)
            {
                Viewport Pane = g.GraphicsDevice.Viewport;
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Pane.Width / (float)Math.Max(1, Pane.Height), 1f, 10000f);
                // The baked houses go first: the real-time lamp list leaves out the lamps they already hold.
                PassTimings.BeginPass(LifeSimPassTimings.Passes.HouseLight);
                LifeSimRenderResources.Get(g.GraphicsDevice).HouseLight.Gather(g.GraphicsDevice, ListUpdatedMap, Look);
                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.GroundMaps);
                LifeSimRenderResources.Get(g.GraphicsDevice).GroundMaps.Gather(g.GraphicsDevice, ListUpdatedMap, Look);
                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.LampGlow);
                LampGlow.Gather(ListUpdatedMap, Look, Camera.View, Projection, g.GraphicsDevice);
                PassTimings.EndPass();
                Effects.Begin();
            }

            PassTimings.BeginPass(LifeSimPassTimings.Passes.Occlusion);
            Occlusion.Gather(this, Look);
            PassTimings.EndPass();
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
            PassTimings.EndPass();
            g.Begin();

            List<Map3DDrawable> ListCursors = RenderCursors;
            List<Map3DDrawable> ListWaterPass = RenderWater;
            List<MapInfo> ListTerrain = RenderTerrain;
            List<LifeSimMap> ListGrids = RenderGrids;
            ListCursors.Clear();
            ListWaterPass.Clear();
            ListTerrain.Clear();
            ListGrids.Clear();
            LoadedGround.Clear();
            for (int U = 0; U < ListUpdatedMap.Count; U++)
            {
                if (StreamingGround(ListUpdatedMap[U]))
                {
                    LoadedGround.Add(ListUpdatedMap[U]);
                }
            }

            BoundingFrustum Sight = ChunkSight(g, Camera);
            for (int U = 0; U < ListUpdatedMap.Count; U++)
            {
                MapInfo Info = ListUpdatedMap[U];
                if (!ChunkVisible(Info, Sight, Look))
                {
                    continue;
                }

                LifeSimMap Map;
                if (Info.MapMapContainer == null)
                {
                    Map = null;
                }
                else
                {
                    Map = Info.MapMapContainer.ActiveMap as LifeSimMap;
                }
                if (Map == null || Map.LayerManager == null || Map.LayerManager.LayerHolderDrawable == null)
                {
                    ListTerrain.Add(Info);
                    continue;
                }

                Map.ShowCursor = false;
                if (Prepare != null)
                {
                    Prepare(Map);
                }

                bool WantCursor = Map.ShowCursor;
                Map.ShowCursor = false;
                if (Map.LayerManager.LayerHolderDrawable is Map3DDrawable Drawable)
                {
                    Drawable.SetChunkShift(ChunkOrigin.Near(Info));
                    Drawable.SetCamera(Camera);
                    ListWaterPass.Add(Drawable);
                    if (WantCursor)
                    {
                        ListCursors.Add(Drawable);
                    }
                }
                else
                {
                    Map.LayerManager.LayerHolderDrawable.SetCamera(Camera);
                }

                ListGrids.Add(Map);
            }

            ListDrawnStructure.Clear();
            if (Camera != null)
            {
                Vector3? EditorFocus = null;
                if (Visibility != null)
                {
                    EditorFocus = Camera.LookAtTarget;
                }
                Structures.GatherBuildingView(ListTerrain, WorldAnchor.Absolute(Look), WorldStream.BuildingReleaseReach, ListDrawnStructure, EditorFocus);
                if (LandscapeView.HasHorizon() && !UndergroundView.IsInDungeon)
                {
                    LeaveDeepStructuresToHorizon(Camera);
                }
            }
            if (Visibility != null)
            {
                Visibility.IncludeEditedStructures(ListDrawnStructure);
            }
            ListGridChunks.Clear();
            foreach (LifeSimMap Grid in ListGrids)
            {
                ListGridChunks.Add(Grid.Chunk);
            }
            ListGridStructures.Clear();
            Structures.Overlapping(ListGridChunks, 0f, ListGridStructures);
            GridStructures.Clear();
            GridStructures.UnionWith(ListGridStructures);
            DetailedStructures.Clear();
            DetailedStructures.UnionWith(ListDrawnStructure);
            DetailedStructures.UnionWith(GridStructures);
            bool Sheet = Camera != null && LandscapeView.HasHorizon() && !UndergroundView.IsInDungeon;
            if (Sheet)
            {
                g.End();
                PlayerCharacter SelectedWho;

                if (Viewer == null)
                {
                    SelectedWho = null;
                }
                else
                {
                    SelectedWho = Viewer.Controlled;
                }

                PassTimings.BeginPass(LifeSimPassTimings.Passes.Horizon);
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                HorizonSheet.Draw(g.GraphicsDevice, Camera, Clock, this, SelectedWho, DetailedStructures, Visibility);
                PassTimings.EndPass();
                // The near ground may be the horizon's; the decals read its depth before it is cleared.
                if (WorldDecals.Count > 0)
                {
                    SceneShade.CopySheetDepth(g.GraphicsDevice, HorizonSheet.GroundProjection);
                }

                g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                // The towns the horizon drew go back in the depth with the scene's projection, so the trees behind them stay hidden.
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Towns);
                Viewport HorizonPane = g.GraphicsDevice.Viewport;
                Matrix SceneProjection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, HorizonPane.Width / (float)Math.Max(1, HorizonPane.Height), 1f, 10000f);
                LifeSimRenderResources.Get(g.GraphicsDevice).Shadows.DrawFarTownDepth(g.GraphicsDevice, Camera.View, SceneProjection);
                HorizonSheet.DrawGroundDepth(g.GraphicsDevice, Camera.View, SceneProjection, GetFarGroundUnderStructures(Camera.CameraPosition3D));
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                PassTimings.EndPass();
                g.Begin();
            }

            PlayerCharacter SelectedRider;

            if (Viewer == null)
            {
                SelectedRider = null;
            }
            else
            {
                SelectedRider = Viewer.Controlled;
            }

            PlayerCharacter SeeingBody = null;
            if (Viewer != null && Viewer.View == CameraStyle.Eyes)
            {
                SeeingBody = Viewer.Controlled;
            }

            PlayerCharacter BattleViewer = null;
            if (Viewer != null)
            {
                BattleViewer = Viewer.Controlled;
            }

            DrawHeight(g, Camera, ListTerrain, SelectedRider, SeeingBody, BattleViewer, VisibleFloor, Visibility);
            g.End();
            if (!Sheet && !UndergroundView.IsInDungeon)
            {
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Sky);
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                SkyDraw.Draw(g.GraphicsDevice, Camera, Clock, this);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Horizon);
                PassTimings.EndPass();
            }

            g.Begin();
            // Each grid counts its ground, foliage, pieces, water and people in their own categories.
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Grids);
            for (int G = 0; G < ListGrids.Count; G++)
            {
                ListGrids[G].ClearOnDraw = false;
                ListGrids[G].SceneVisibility = Visibility;
                ListGrids[G].Draw(g);
                ListGrids[G].SceneVisibility = null;
                ListGrids[G].ClearOnDraw = true;
            }

            PassTimings.EndPass();
            if (Camera != null && WorldDecals.Count > 0)
            {
                g.End();
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                Viewport DecalPane = g.GraphicsDevice.Viewport;
                Matrix DecalProjection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, DecalPane.Width / (float)Math.Max(1, DecalPane.Height), 1f, 10000f);
                WorldDecals.Draw(g.GraphicsDevice, Camera.View, DecalProjection);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                g.Begin();
            }

            DrawSolidBarrierBoxes(g.GraphicsDevice, Camera);
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Water);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
            for (int W = 0; W < ListWaterPass.Count; W++)
            {
                ListWaterPass[W].DrawWater(g);
            }

            DrawHeightWater(g, Camera, ListTerrain);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Water);
            PassTimings.EndPass();
            if (Camera != null && WorldBursts.Count > 0)
            {
                g.End();
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                Viewport LitPane = g.GraphicsDevice.Viewport;
                Matrix LitProjection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, LitPane.Width / Convert.ToSingle(Math.Max(1, LitPane.Height)), 1f, 10000f);
                BurstLighting.Draw(g.GraphicsDevice, Content, Camera.View, LitProjection);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                g.Begin();
            }

            DrawGroundAreas(g.GraphicsDevice, Camera);
            DrawGroundRings(g.GraphicsDevice, Camera);
            DrawGroundPaths(g.GraphicsDevice, Camera);
            DrawSeeThroughBarrierBoxes(g.GraphicsDevice, Camera);

            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            for (int C = 0; C < ListCursors.Count; C++)
            {
                ListCursors[C].DrawCursor(g);
            }

            if (Draft != null)
            {
                BuildingZoneDraw.All(g.GraphicsDevice, Camera, ListUpdatedMap, Lots.Lots, Draft);
            }
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.EditorPreview);
            if (Camera != null && Effects.End())
            {
                g.End();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Effects);
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                Viewport Pane = g.GraphicsDevice.Viewport;
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Pane.Width / (float)Math.Max(1, Pane.Height), 1f, 10000f);
                LifeSimRenderResources.Get(g.GraphicsDevice).BeginSharedLighting();
                Effects.Draw(g.GraphicsDevice, Camera.View, Projection);
                LifeSimRenderResources.Get(g.GraphicsDevice).EndSharedLighting();
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                PassTimings.EndPass();
                g.Begin();
            }
            if (Camera != null && WorldBursts.Count > 0)
            {
                g.End();
                Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                Viewport BurstPane = g.GraphicsDevice.Viewport;
                Matrix BurstProjection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, BurstPane.Width / (float)Math.Max(1, BurstPane.Height), 1f, 10000f);
                WorldBursts.Draw(g.GraphicsDevice, LifeSimRenderResources.Get(g.GraphicsDevice).Content, Camera.View, BurstProjection);
                Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
                g.Begin();
            }
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Weather);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Weather);
            if (!UndergroundView.IsInDungeon)
            {
                WeatherDraw.All(g, Camera, this);
            }

            g.End();
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Weather);
            PassTimings.EndPass();
            // The screen pass composes the frame from its targets; it counts with the effects.
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Present);
            Costs.BeginCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
            SceneShade.Present(g.GraphicsDevice, Camera, this, ListTerrain);
            Costs.EndCategory(g.GraphicsDevice, RenderCostFrame.Categories.Effects);
            PassTimings.EndPass();
            PassTimings.EndFrame();
            g.Begin();
        }

        // The scene's view ends at a set depth and would cut a structure that reaches past it. The horizon draws such a structure whole.
        void LeaveDeepStructuresToHorizon(Camera3D Camera)
        {
            Vector3 Forward = Matrix.Invert(Camera.View).Forward;
            Vector3 Eye = Camera.CameraPosition3D;
            for (int S = ListDrawnStructure.Count - 1; S >= 0; S--)
            {
                // A structure keeps its height in Z.
                BoundingBox StructureBounds = ListDrawnStructure[S].Bounds;
                Vector3 Center = (StructureBounds.Min + StructureBounds.Max) * 0.5f;
                Vector3 Half = (StructureBounds.Max - StructureBounds.Min) * 0.5f;
                float Middle = Vector3.Dot(new Vector3(Center.X, Center.Z, Center.Y) - Eye, Forward);
                float Reach = Half.X * Math.Abs(Forward.X) + Half.Z * Math.Abs(Forward.Y) + Half.Y * Math.Abs(Forward.Z);
                if (Middle + Reach > ForestCanopy.SceneDepth)
                {
                    ListDrawnStructure.RemoveAt(S);
                }
            }
        }

        // The chunks under the structures the scene draws whose ground the horizon drew. The scene knows nothing of that ground: the foot of a cliff
        // would show through the bank before it.
        List<Point> GetFarGroundUnderStructures(Vector3 Eye)
        {
            List<Point> ListFarChunk = new List<Point>();
            float ChunkSize = WorldStream.Slot.ChunkSize;
            foreach (Structure DrawnStructure in ListDrawnStructure)
            {
                // A structure keeps its height in Z.
                BoundingBox StructureBounds = DrawnStructure.Bounds;
                int LastX = Convert.ToInt32(Math.Floor(StructureBounds.Max.X / ChunkSize));
                int LastZ = Convert.ToInt32(Math.Floor(StructureBounds.Max.Y / ChunkSize));
                for (int Z = Convert.ToInt32(Math.Floor(StructureBounds.Min.Y / ChunkSize)); Z <= LastZ; Z++)
                {
                    for (int X = Convert.ToInt32(Math.Floor(StructureBounds.Min.X / ChunkSize)); X <= LastX; X++)
                    {
                        Point Chunk = new Point(X, Z);
                        if (!ListFarChunk.Contains(Chunk) && !DrawsGroundOf(Chunk, Eye))
                        {
                            ListFarChunk.Add(Chunk);
                        }
                    }
                }
            }

            return ListFarChunk;
        }

        // Whether the scene draws the ground of a chunk itself.
        bool DrawsGroundOf(Point Place, Vector3 Eye)
        {
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Place.X, Place.Y), out MapInfo Chunk))
            {
                return false;
            }

            if (Chunk.Kind != GroundKind.Heightmap)
            {
                return true;
            }

            if (LoadedGround.Contains(Chunk))
            {
                return !HeightDraw.IsLeftToFarGround(Chunk, WorldAnchor.Render(Eye), LandscapeView.HasHorizon());
            }

            return Chunk.BodyReady && StreamingGround(Chunk) && ChunkDistance(Chunk, Eye) < WorldStream.DetailPreviewReach;
        }

        static bool StreamingGround(MapInfo Info)
        {
            if (Info == null || Info.Heights == null || Info.Heights.DrawVertices == null || Info.Heights.DrawVertices.Length == 0)
            {
                return false;
            }

            LifeSimMap Map;
            if (Info.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Info.MapMapContainer.ActiveMap as LifeSimMap;
            }
            return Map == null || Map.LayerManager == null || Map.LayerManager.LayerHolderDrawable == null;
        }

        // SeeingBody is the body the camera looks out of in first person, or null. BattleViewer is the character whose detection of the others shows in a fight.
        void DrawHeight(CustomSpriteBatch g, Camera3D Camera, List<MapInfo> Terrain, PlayerCharacter Rider, PlayerCharacter SeeingBody, PlayerCharacter BattleViewer, int VisibleFloor,
            SceneVisibility Visibility)
        {
            if (g == null || Camera == null)
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            if (Pane.Height <= 0)
            {
                return;
            }

            float Aspect = Pane.Width / (float)Pane.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Matrix View = Camera.View;
            bool Watching = Vector3.DistanceSquared(Camera.LookAtTarget, Camera.CameraPosition3D) > 4f;
            Vector3 Focus;
            if (SeeingBody != null)
            {
                // Through someone's own eyes, no wall stands in the way of what is watched.
                Focus = WorldAnchor.Render(Camera.CameraPosition3D);
            }
            else if (Watching)
            {
                Focus = WorldAnchor.Render(Camera.LookAtTarget);
            }
            else
            {
                Focus = Vector3.Zero;
            }
            GraphicsDevice Device = g.GraphicsDevice;
            ForestDraw Forest = LifeSimRenderResources.Get(Device).Forest;
            ListVisibleForest.Clear();
            ListVisibleForest.AddRange(Terrain);
            bool WithCanopy = Forest.ColorReady(Device);
            foreach (MapInfo PreparedChunk in WorldStream.ByCoord.Values)
            {
                if (!PreparedChunk.BodyReady || !StreamingGround(PreparedChunk) || ChunkDistance(PreparedChunk, Camera.CameraPosition3D) >= WorldStream.DetailPreviewReach)
                {
                    continue;
                }
                if (!LoadedGround.Contains(PreparedChunk))
                {
                    LoadedGround.Add(PreparedChunk);
                }
                if (WithCanopy && PreparedChunk.Scatter != null && !ListVisibleForest.Contains(PreparedChunk) && !Forest.AwaitingDetail(PreparedChunk) && ForestCanopy.HasSavedTrees(PreparedChunk))
                {
                    ListVisibleForest.Add(PreparedChunk);
                }
            }
            LifeSimPassTimings PassTimings = LifeSimRenderResources.Get(Device).PassTimings;
            RenderCostFrame Costs = LifeSimRenderResources.Get(Device).Costs;
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Ground);
            Costs.BeginCategory(Device, RenderCostFrame.Categories.Ground);
            // The paving covers the ground of a dungeon, which would only show as bright joints between the stones.
            if (!UndergroundView.IsInDungeon)
            {
                LandscapeView.DrawIslands(Device, View, Projection);
                HeightDraw.DrawView(Device, LoadedGround, View, Projection, LandscapeView.HasHorizon());
            }

            PassTimings.BeginCpuPass(LifeSimPassTimings.Passes.RideGuide);
            RideGuide.DrawNear(Device, View, Projection, Terrain, Rider);
            PassTimings.EndCpuPass();
            Costs.EndCategory(Device, RenderCostFrame.Categories.Ground);
            PassTimings.EndPass();
            // In a closed cave, the rock hides the surface's trees and grass.
            if (!UndergroundView.IsEnclosed)
            {
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Trees);
                Costs.BeginCategory(Device, RenderCostFrame.Categories.Trees);
                Forest.BeginTriangleCount(Device);
                ForestScatter.Draw(Device, ListVisibleForest, View, Projection, false, WithCanopy);
                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Leaves);
                ForestScatter.Draw(Device, ListVisibleForest, View, Projection, true, WithCanopy);
                Forest.EndTriangleCount();
                Costs.EndCategory(Device, RenderCostFrame.Categories.Trees);
                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Canopy);
                Costs.BeginCategory(Device, RenderCostFrame.Categories.Canopy);
                ForestCanopy.DrawNear(Device, View, Projection);
                Costs.EndCategory(Device, RenderCostFrame.Categories.Canopy);
                PassTimings.EndPass();
                PassTimings.BeginPass(LifeSimPassTimings.Passes.Grass);
                Costs.BeginCategory(Device, RenderCostFrame.Categories.Grass);
                GrassDraw.All(Device, Terrain, View, Projection, WorldAnchor.Render(Camera.CameraPosition3D));
                Costs.EndCategory(Device, RenderCostFrame.Categories.Grass);
                PassTimings.EndPass();
            }
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Landmarks);
            Costs.BeginCategory(Device, RenderCostFrame.Categories.Landmarks);
            for (int T = 0; T < Terrain.Count; T++)
            {
                LandmarkDraw.Draw(Device, Terrain[T], View, Projection);
                MeshChunk.Draw(Device, Terrain[T], View, Projection);
            }

            Costs.EndCategory(Device, RenderCostFrame.Categories.Landmarks);
            PassTimings.EndPass();
            PassTimings.BeginPass(LifeSimPassTimings.Passes.Structures);
            LifeSimRenderResources.Get(Device).BeginSharedLighting();
            DrawStructures(Device, Terrain, View, Projection, Focus, Watching, VisibleFloor, Visibility);
            LifeSimRenderResources.Get(Device).EndSharedLighting();
            PassTimings.EndPass();
            PassTimings.BeginPass(LifeSimPassTimings.Passes.People);
            Costs.BeginCategory(Device, RenderCostFrame.Categories.People);
            Costs.BeginGroup(Device, "Characters", RenderCostFrame.Categories.People, "Characters", null, Vector3.Zero);
            int DrawnCharacters = 0;
            for (int T = 0; T < Terrain.Count; T++)
            {
                DrawnCharacters += DrawPeople(Device, Terrain[T], Camera, View, Projection, SeeingBody, BattleViewer);
            }

            foreach (MapInfo DistantChunk in ListDistantMap)
            {
                DrawnCharacters += DrawPeople(Device, DistantChunk, Camera, View, Projection, SeeingBody, BattleViewer);
            }

            Costs.EndGroup(Device, DrawnCharacters, false);
            Costs.EndCategory(Device, RenderCostFrame.Categories.People);
            PassTimings.EndPass();
        }

        // The people of a chunk. Returns how many it drew.
        static int DrawPeople(GraphicsDevice Device, MapInfo Info, Camera3D Camera, Matrix View, Matrix Projection, PlayerCharacter SeeingBody, PlayerCharacter BattleViewer)
        {
            if (Info.People == null)
            {
                return 0;
            }

            int DrawnCharacters = 0;
            Vector3 Shift = ChunkOrigin.Near(Info);
            for (int P = 0; P < Info.People.Count; P++)
            {
                PlayerCharacter Who = Info.People[P];
                if (Who == null || Who.Combat.HiddenFromBattle)
                {
                    continue;
                }

                float BodyOpacity = BattleSight.GetBodyOpacity(BattleViewer, Who);
                if (SeeingBody == null)
                {
                    BodyOpacity *= ViewClearance.GetBodyOpacity(BattleViewer, Who, Camera);
                }

                Who.Rendering.Draw3DOnMap(Device, View, Projection, Shift, Who != SeeingBody, BodyOpacity);
                DrawnCharacters++;
            }

            return DrawnCharacters;
        }

        // Structures are drawn once from their indexed bounds, including when those bounds cross chunks.
        void DrawStructures(GraphicsDevice Device, List<MapInfo> Terrain, Matrix View, Matrix Projection, Vector3 Focus, bool Watching, int VisibleFloor, SceneVisibility Visibility)
        {
            const float ModelSlack = 32f;
            bool CutsFloors = VisibleFloor >= 0 && HidesViewBlockers;
            PieceSight Sight = PlacedBoxDraw.SightOf(View, Projection, Math.Max(0, VisibleFloor), CutsFloors, Focus, Watching && HidesViewBlockers);
            Sight.ShowsBlockers = !HidesViewBlockers;
            Sight.Visibility = Visibility;
            if (Watching && Visibility == null && WorldStream.DungeonPlaces.IsCutOff(WorldAnchor.Absolute(Sight.Eye), WorldAnchor.Absolute(Focus)))
            {
                Sight.Cutaway = new DungeonCutaway(Sight.Eye, Focus);
            }

            HeightField Ground = null;
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            RenderCostFrame Costs = Resources.Costs;
            Costs.BeginCategory(Device, RenderCostFrame.Categories.Pieces);
            foreach (MapInfo ChunkToDraw in Terrain)
            {
                if (Ground == null)
                {
                    Ground = ChunkToDraw.Heights;
                }
                Costs.BeginChunkGroup(Device, "Ground props ", ChunkToDraw, RenderCostFrame.Categories.Pieces, "Pieces");
                PlacedBoxDraw.AimPaths(ChunkToDraw.LooseBuildings);
                PlacedBoxDraw.Pieces(Device, ChunkToDraw.LooseFurniture, ChunkToDraw.LooseBuildings, ChunkOrigin.Near(ChunkToDraw), ChunkToDraw.Heights, Sight);
                PlacedBoxDraw.ResourceNodes(Device, ChunkToDraw, ChunkOrigin.Near(ChunkToDraw), Sight);
                DroppedWeaponDraw.Draw(Device, ChunkToDraw, ChunkOrigin.Near(ChunkToDraw), Sight);
                FreedWeaponDraw.Draw(Device, ChunkToDraw, ChunkOrigin.Near(ChunkToDraw), Sight);
                Costs.EndPieceGroup(Device);
            }

            Costs.EndCategory(Device, RenderCostFrame.Categories.Pieces);
            if (ListDrawnStructure.Count == 0)
            {
                return;
            }

            Costs.BeginCategory(Device, RenderCostFrame.Categories.Structures);
            RoadRibbon.DrawTileJoints(Device, View, Projection, ListDrawnStructure, Terrain);
            BoundingFrustum Frustum = new BoundingFrustum(View * Projection);
            StructureInteriorVisibility Interiors = Resources.InteriorVisibility;
            Interiors.BeginFrame();
            string NextFurnishing = null;
            // The editor counts what each house costs, one piece at a time.
            if (!Costs.Enabled && Visibility == null)
            {
                Resources.GetPlacedBatch().Begin();
            }

            foreach (Structure ActiveStructure in ListDrawnStructure)
            {
                BoundingBox Bounds = ActiveStructure.Bounds;
                // The waterfalls are drawn after the water they fall into.
                if (GridStructures.Contains(ActiveStructure) || TownMass.IsWaterfall(Device, ActiveStructure))
                {
                    continue;
                }

                if (!ActiveStructure.ShowsPieces())
                {
                    if (Visibility == null || Visibility.ShowsProxy(ActiveStructure))
                    {
                        Costs.BeginStructureGroup(Device, ActiveStructure, RenderCostFrame.Categories.Structures, "Proxy");
                        TownMass.DrawProxy(Device, ActiveStructure, View, Projection);
                        Costs.EndGroup(Device, 0, false);
                    }
                    continue;
                }

                BoundingBox Rendered = new BoundingBox(new Vector3((float)(Bounds.Min.X - WorldAnchor.X) - ModelSlack, Bounds.Min.Z - ModelSlack, (float)(Bounds.Min.Y - WorldAnchor.Z) - ModelSlack), new Vector3((float)(Bounds.Max.X - WorldAnchor.X) + ModelSlack, Bounds.Max.Z + ModelSlack,
                    (float)(Bounds.Max.Y - WorldAnchor.Z) + ModelSlack));
                if (!Frustum.Intersects(Rendered))
                {
                    continue;
                }

                // A house appears whole: its models with its light.
                if (!PlacedBoxDraw.ExteriorModelsReady(Device, ActiveStructure) || Resources.HouseLight.IsReadingLight(ActiveStructure))
                {
                    if (Visibility == null || Visibility.ShowsProxy(ActiveStructure))
                    {
                        Costs.BeginStructureGroup(Device, ActiveStructure, RenderCostFrame.Categories.Structures, "Proxy");
                        TownMass.DrawProxy(Device, ActiveStructure, View, Projection);
                        Costs.EndGroup(Device, 0, false);
                    }
                    continue;
                }
                Vector3 Shift = ChunkOrigin.Near(ActiveStructure.OriginX, ActiveStructure.OriginY);
                List<FurnitureItem> ListFurniture = Interiors.GetShownFurniture(ActiveStructure, Shift, Sight.Eye, Frustum);
                string PendingFurnishing = PlacedBoxDraw.GetPendingFurnishing(Resources, ActiveStructure);
                if (PendingFurnishing != null)
                {
                    ListFurniture = null;
                    if (NextFurnishing == null)
                    {
                        NextFurnishing = PendingFurnishing;
                    }
                }
                Costs.BeginStructureGroup(Device, ActiveStructure, RenderCostFrame.Categories.Structures, "Pieces");
                PlacedBoxDraw.AimPaths(ActiveStructure.Buildings);
                PlacedBoxDraw.Pieces(Device, ListFurniture, ActiveStructure.Buildings, Shift, Ground, ActiveStructure, Sight);
                Costs.EndPieceGroup(Device);
            }
            Resources.GetPlacedBatch().Draw(Resources, View, Projection);
            Interiors.MeasureInteriors(View, Projection);
            Interiors.ForgetOtherStructures(ListDrawnStructure);
            Costs.EndCategory(Device, RenderCostFrame.Categories.Structures);
            if (NextFurnishing != null)
            {
                PlacedBoxDraw.PlacedModelReady(Resources, NextFurnishing);
            }
        }

        void DrawHeightWater(CustomSpriteBatch g, Camera3D Camera, List<MapInfo> Terrain)
        {
            if (g == null || Camera == null || Terrain == null)
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            if (Pane.Height <= 0)
            {
                return;
            }

            float Aspect = Pane.Width / (float)Pane.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Matrix View = Camera.View;
            Vector3 Eye = Matrix.Invert(View).Translation;
            GraphicsDevice Device = g.GraphicsDevice;
            // DrawHeight also draws the loaded ground past the visible chunks. Its beds would cover the far water without their own.
            ListWaterChunk.Clear();
            ListWaterChunk.AddRange(Terrain);
            foreach (MapInfo DrawnGround in LoadedGround)
            {
                if (!ListWaterChunk.Contains(DrawnGround))
                {
                    ListWaterChunk.Add(DrawnGround);
                }
            }

            foreach (MapInfo WaterChunk in ListWaterChunk)
            {
                // The far ground also draws the water of the chunks it stands in for. Drawn here, that water would show through the banks.
                if (HeightDraw.IsLeftToFarGround(WaterChunk, Eye, LandscapeView.HasHorizon()))
                {
                    continue;
                }

                WaterDraw.All(Device, Content, WaterChunk.Water, null, WaterChunk.Tracks, View, Projection, ChunkOrigin.Near(WaterChunk), Eye, WaterChunk.Heights, WaterChunk);
            }

            if (!UndergroundView.IsEnclosed)
            {
                Ocean.Draw(Device, View, Projection, ListWaterChunk);
            }

            TownMass.DrawNearWaterfalls(Device, ListDrawnStructure, View, Projection);
            WaterSpray.Draw(Device, View, Projection);
        }

        public void BeginOverlay(CustomSpriteBatch g)
        {
            g.End();
            GraphicsDevice Device = g.GraphicsDevice;
            Device.DepthStencilState = DepthStencilState.None;
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.Begin();
        }

        public void DrawCursorColumn(CustomSpriteBatch g, Camera3D Camera, Vector3 Ground)
        {
            GraphicsDevice Device = g.GraphicsDevice;
            if (CursorEffect == null)
            {
                CursorEffect = new BasicEffect(Device);
                CursorEffect.VertexColorEnabled = true;
            }

            g.End();
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            CursorEffect.World = Matrix.CreateScale(4f, 4096f, 4f) * Matrix.CreateTranslation(WorldAnchor.Render(Ground));
            CursorEffect.View = Camera.View;
            CursorEffect.Projection = Camera.Projection;
            foreach (EffectPass ActivePass in CursorEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, CursorColumn, 0, CursorColumn.Length / 3);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            g.Begin();
        }

        // A flat ring of Radius around Center, an absolute position on the ground, drawn over the scene so walls and grass do not hide it.
        // Center is in absolute world space. The ring shows this frame, under the characters.
        public void AddGroundRing(Vector3 Center, float Radius, float Thickness, Color RingColor)
        {
            ListGroundRing.Add(new GroundRing(Center, Radius, Thickness, RingColor));
        }

        // A line through the points, absolute positions on the ground, drawn like the rings. It shows this frame.
        public void AddGroundPath(List<Vector3> ListPoint, float Thickness, Color PathColor)
        {
            if (ListPoint.Count >= 2)
            {
                ListGroundPath.Add(new GroundPath(ListPoint, Thickness, PathColor));
            }
        }

        // A part of the ground colored this frame, under the rings and the lines.
        public void AddGroundArea(GroundArea ShownArea)
        {
            ListGroundArea.Add(ShownArea);
        }

        // A section of a spell's barrier, drawn in the scene this frame as a box standing on Foot, an absolute position. Its size and turn are those of a placed box.
        // Below an Opacity of 1 the scene shows through it; a glowing box adds its swatch to the scene as light, Opacity strong.
        // PictureName: what the box is covered with, empty for its swatch alone.
        public void AddBarrierBox(Vector3 Foot, float Width, float Length, float Height, float Angle, Vector3 Swatch, float Opacity, bool Glows, string PictureName)
        {
            ListBarrierBox.Add(new BarrierBox(Foot, Width, Length, Height, Angle, Swatch, Opacity, Glows, PictureName));
        }

        // The solid barrier boxes go with the solid surfaces of the scene, before the water: they hide what stands behind them, the rings and paths included.
        void DrawSolidBarrierBoxes(GraphicsDevice Device, Camera3D Camera)
        {
            if (ListBarrierBox.Count == 0 || Camera == null || Device.Viewport.Height <= 0)
            {
                return;
            }

            float Aspect = Device.Viewport.Width / Convert.ToSingle(Device.Viewport.Height);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            foreach (BarrierBox ActiveBox in ListBarrierBox)
            {
                if (ActiveBox.IsSolid())
                {
                    DrawBarrierBox(Device, ActiveBox, Camera.View, Projection);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        // The see-through and glowing barrier boxes go after the rings and paths, which show through them, the farthest from the eye first,
        // so each blends over what stands behind it.
        void DrawSeeThroughBarrierBoxes(GraphicsDevice Device, Camera3D Camera)
        {
            if (ListBarrierBox.Count == 0 || Camera == null || Device.Viewport.Height <= 0)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(Camera.View).Translation;
            List<BarrierBox> ListFarthestFirst = new List<BarrierBox>();
            List<float> ListEyeDistance = new List<float>();
            foreach (BarrierBox ActiveBox in ListBarrierBox)
            {
                if (ActiveBox.IsSolid())
                {
                    continue;
                }

                float EyeDistance = Vector3.DistanceSquared(ActiveBox.GetRenderCenter(), Eye);
                int FartherBoxCount = 0;
                while (FartherBoxCount < ListEyeDistance.Count && ListEyeDistance[FartherBoxCount] > EyeDistance)
                {
                    FartherBoxCount++;
                }

                ListFarthestFirst.Insert(FartherBoxCount, ActiveBox);
                ListEyeDistance.Insert(FartherBoxCount, EyeDistance);
            }

            if (ListFarthestFirst.Count == 0)
            {
                return;
            }

            float Aspect = Device.Viewport.Width / Convert.ToSingle(Device.Viewport.Height);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            foreach (BarrierBox SeeThroughBox in ListFarthestFirst)
            {
                DrawBarrierBox(Device, SeeThroughBox, Camera.View, Projection);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        static void DrawBarrierBox(GraphicsDevice Device, BarrierBox DrawnBox, Matrix View, Matrix Projection)
        {
            if (DrawnBox.PictureName.Length > 0)
            {
                Texture2D Picture = LifeSimRenderResources.Get(Device).Content.Load<Texture2D>(WallPictureFolder + DrawnBox.PictureName);
                SpellWallDraw.DrawBox(Device, Picture, DrawnBox.GetRenderCenter(), DrawnBox.Width, DrawnBox.Height, DrawnBox.Length, DrawnBox.Angle, DrawnBox.Opacity, View, Projection);
                return;
            }

            PlacedBoxDraw.DrawBox(Device, DrawnBox.GetRenderCenter(), DrawnBox.Width, DrawnBox.Height, DrawnBox.Length, DrawnBox.Angle, DrawnBox.Swatch, DrawnBox.Opacity, DrawnBox.Glows, View, Projection);
        }

        // The paths lie on the terrain or the water over it where their points stand there, and stay at their own height elsewhere, such as on a floor.
        // Like the rings, they read the depth of the scene without writing it.
        void DrawGroundAreas(GraphicsDevice Device, Camera3D Camera)
        {
            if (ListGroundArea.Count == 0 || Camera == null || Device.Viewport.Height <= 0)
            {
                return;
            }

            float Aspect = Device.Viewport.Width / Convert.ToSingle(Device.Viewport.Height);
            if (CursorEffect == null)
            {
                CursorEffect = new BasicEffect(Device);
                CursorEffect.VertexColorEnabled = true;
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            CursorEffect.View = Camera.View;
            CursorEffect.Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            foreach (GroundArea ShownArea in ListGroundArea)
            {
                ShownArea.Build(ListGroundPathVertex);
                VertexPositionColor[] ArrayVertex = ListGroundPathVertex.ToArray();
                CursorEffect.World = Matrix.CreateTranslation(WorldAnchor.Render(ShownArea.Origin));
                foreach (EffectPass ActivePass in CursorEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        // How high what lies on the ground at the point is drawn, in absolute space: a little over the terrain near it, or over the point itself, as on a floor.
        public static float GetGroundHeight(Vector3 Point)
        {
            float Ground;
            if (GetGroundRingSurface(Point.X, Point.Z, out Ground) && Math.Abs(Ground - Point.Y) <= GroundRingTerrainTolerance)
            {
                return Ground + GroundRingLift;
            }

            return Point.Y + GroundRingLift;
        }

        void DrawGroundPaths(GraphicsDevice Device, Camera3D Camera)
        {
            if (ListGroundPath.Count == 0 || Camera == null || Device.Viewport.Height <= 0)
            {
                return;
            }

            float Aspect = Device.Viewport.Width / Convert.ToSingle(Device.Viewport.Height);
            if (CursorEffect == null)
            {
                CursorEffect = new BasicEffect(Device);
                CursorEffect.VertexColorEnabled = true;
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            CursorEffect.View = Camera.View;
            CursorEffect.Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            foreach (GroundPath ActivePath in ListGroundPath)
            {
                Vector3 Origin = ActivePath.ListPoint[0];
                BuildGroundPath(ActivePath, Origin);
                if (ListGroundPathVertex.Count == 0)
                {
                    continue;
                }

                VertexPositionColor[] ArrayVertex = ListGroundPathVertex.ToArray();
                CursorEffect.World = Matrix.CreateTranslation(WorldAnchor.Render(Origin));
                foreach (EffectPass ActivePass in CursorEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        // Cuts the path into short pieces lifted onto the ground under them, then lays a flat band of the path's thickness along them, relative to Origin.
        void BuildGroundPath(GroundPath ActivePath, Vector3 Origin)
        {
            ListGroundPathVertex.Clear();
            List<Vector3> ListSample = new List<Vector3>();
            for (int P = 1; P < ActivePath.ListPoint.Count; P++)
            {
                Vector3 From = ActivePath.ListPoint[P - 1];
                Vector3 To = ActivePath.ListPoint[P];
                float Across = new Vector2(To.X - From.X, To.Z - From.Z).Length();
                int Pieces = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Across / GroundPathStep)));
                int First = 1;
                if (P == 1)
                {
                    First = 0;
                }

                for (int S = First; S <= Pieces; S++)
                {
                    Vector3 Sample = Vector3.Lerp(From, To, S / Convert.ToSingle(Pieces));
                    float Ground;
                    if (GetGroundRingSurface(Sample.X, Sample.Z, out Ground) && Math.Abs(Ground - Sample.Y) <= GroundRingTerrainTolerance)
                    {
                        Sample.Y = Ground;
                    }

                    ListSample.Add(Sample + new Vector3(0f, GroundRingLift, 0f) - Origin);
                }
            }

            float HalfWidth = ActivePath.Thickness * 0.5f;
            for (int S = 1; S < ListSample.Count; S++)
            {
                Vector3 Start = ListSample[S - 1];
                Vector3 End = ListSample[S];
                Vector2 Along = new Vector2(End.X - Start.X, End.Z - Start.Z);
                if (Along.LengthSquared() <= .0001f)
                {
                    continue;
                }

                Along.Normalize();
                Vector3 Side = new Vector3(-Along.Y, 0f, Along.X) * HalfWidth;
                ListGroundPathVertex.Add(new VertexPositionColor(Start - Side, ActivePath.PathColor));
                ListGroundPathVertex.Add(new VertexPositionColor(Start + Side, ActivePath.PathColor));
                ListGroundPathVertex.Add(new VertexPositionColor(End + Side, ActivePath.PathColor));
                ListGroundPathVertex.Add(new VertexPositionColor(Start - Side, ActivePath.PathColor));
                ListGroundPathVertex.Add(new VertexPositionColor(End + Side, ActivePath.PathColor));
                ListGroundPathVertex.Add(new VertexPositionColor(End - Side, ActivePath.PathColor));
            }
        }

        // The rings follow the terrain or the water over it when their center stands there. Elsewhere, such as on a floor of a building, they stay flat at the center's height.
        // They are drawn after the water, so it does not cover them, and read the depth of the scene without writing it: the ground, walls and characters in front hide them.
        void DrawGroundRings(GraphicsDevice Device, Camera3D Camera)
        {
            if (ListGroundRing.Count == 0 || Camera == null || Device.Viewport.Height <= 0)
            {
                return;
            }

            float Aspect = Device.Viewport.Width / (float)Device.Viewport.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, 10000f);
            Matrix View = Camera.View;

            if (CursorEffect == null)
            {
                CursorEffect = new BasicEffect(Device);
                CursorEffect.VertexColorEnabled = true;
            }

            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            CursorEffect.View = View;
            CursorEffect.Projection = Projection;
            foreach (GroundRing ActiveRing in ListGroundRing)
            {
                BuildGroundRing(ActiveRing);
                CursorEffect.World = Matrix.CreateTranslation(WorldAnchor.Render(ActiveRing.Center));
                foreach (EffectPass ActivePass in CursorEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayGroundRing, 0, GroundRingSegments * 2);
                }
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        // Fills the vertices of the ring around its center, each lifted above the ground under it.
        void BuildGroundRing(GroundRing ActiveRing)
        {
            float CenterGround;
            bool FollowsGround = GetGroundRingSurface(ActiveRing.Center.X, ActiveRing.Center.Z, out CenterGround) && Math.Abs(CenterGround - ActiveRing.Center.Y) <= GroundRingTerrainTolerance;
            float Inner = Math.Max(0f, ActiveRing.Radius - ActiveRing.Thickness * 0.5f);
            float Outer = ActiveRing.Radius + ActiveRing.Thickness * 0.5f;
            for (int S = 0; S < GroundRingSegments; S++)
            {
                float StartAngle = MathHelper.TwoPi * S / GroundRingSegments;
                float EndAngle = MathHelper.TwoPi * (S + 1) / GroundRingSegments;
                Vector3 StartInner = GetGroundRingPoint(ActiveRing, StartAngle, Inner, FollowsGround);
                Vector3 StartOuter = GetGroundRingPoint(ActiveRing, StartAngle, Outer, FollowsGround);
                Vector3 EndInner = GetGroundRingPoint(ActiveRing, EndAngle, Inner, FollowsGround);
                Vector3 EndOuter = GetGroundRingPoint(ActiveRing, EndAngle, Outer, FollowsGround);
                ArrayGroundRing[S * 6] = new VertexPositionColor(StartInner, ActiveRing.RingColor);
                ArrayGroundRing[S * 6 + 1] = new VertexPositionColor(StartOuter, ActiveRing.RingColor);
                ArrayGroundRing[S * 6 + 2] = new VertexPositionColor(EndOuter, ActiveRing.RingColor);
                ArrayGroundRing[S * 6 + 3] = new VertexPositionColor(StartInner, ActiveRing.RingColor);
                ArrayGroundRing[S * 6 + 4] = new VertexPositionColor(EndOuter, ActiveRing.RingColor);
                ArrayGroundRing[S * 6 + 5] = new VertexPositionColor(EndInner, ActiveRing.RingColor);
            }
        }

        // A point of the ring relative to its center.
        static Vector3 GetGroundRingPoint(GroundRing ActiveRing, float Angle, float Distance, bool FollowsGround)
        {
            float OffsetX = MathF.Cos(Angle) * Distance;
            float OffsetZ = MathF.Sin(Angle) * Distance;
            float Height = 0f;
            float Ground;
            if (FollowsGround && GetGroundRingSurface(ActiveRing.Center.X + OffsetX, ActiveRing.Center.Z + OffsetZ, out Ground))
            {
                Height = Ground - ActiveRing.Center.Y;
            }

            return new Vector3(OffsetX, Height + GroundRingLift, OffsetZ);
        }

        // The height a ring lies on at an absolute point: the terrain, or the water over it, with the sea's waves as the ocean draws them.
        static bool GetGroundRingSurface(float WorldX, float WorldZ, out float Surface)
        {
            Surface = 0f;
            WorldSlot Slot = WorldStream.Slot;
            if (Slot == null)
            {
                return false;
            }

            int ChunkX = Convert.ToInt32(MathF.Floor(WorldX / Slot.ChunkSize));
            int ChunkZ = Convert.ToInt32(MathF.Floor(WorldZ / Slot.ChunkSize));
            MapInfo Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(ChunkX, ChunkZ), out Chunk) || Chunk.Heights == null)
            {
                return false;
            }

            Vector2 Local = new Vector2(WorldX, WorldZ) - StructureWorld.OriginOf(Chunk);
            float Ground;
            float SlopeX;
            float SlopeY;
            if (!Chunk.Heights.Sample(Local.X, Local.Y, out Ground, out SlopeX, out SlopeY))
            {
                return false;
            }

            Surface = Ground;
            if (Chunk.Water != null)
            {
                Surface = Math.Max(Surface, HorizonSheet.WaterLevelAt(Chunk.Water, Local.X, Local.Y, Ground));
            }

            if (Ocean.Covers(Ground))
            {
                Surface = Math.Max(Surface, Ocean.GetSurface(WorldX, WorldZ, Ground, null));
            }

            return true;
        }

        // Debug: outlines every physics collider near the camera, drawn through walls.
        public void DrawColliders(CustomSpriteBatch g, Camera3D Camera)
        {
            const float Reach = 600f;
            Physics.Colliders(ListCollider);
            Vector3 Focus = WorldAnchor.Render(Camera.LookAtTarget);
            AddWalkBlockers(Camera.LookAtTarget, Reach);
            int Count = 0;
            foreach (PhysicsManager.ColliderOutline ActiveCollider in ListCollider)
            {
                Matrix Drawn = ActiveCollider.World;
                Drawn.Translation = SimOrigin.ToRender(Drawn.Translation);
                Vector3 Center = Drawn.Translation;
                if (Vector2.DistanceSquared(new Vector2(Center.X, Center.Z), new Vector2(Focus.X, Focus.Z)) > Reach * Reach)
                {
                    continue;
                }

                if (ColliderLines.Length < Count + CubeEdges.Length)
                {
                    Array.Resize(ref ColliderLines, Math.Max(ColliderLines.Length * 2, Count + CubeEdges.Length));
                }

                foreach (int ActiveCorner in CubeEdges)
                {
                    ColliderLines[Count++] = new VertexPositionColor(Vector3.Transform(CubeCorners[ActiveCorner], Drawn), ActiveCollider.Tint);
                }
            }

            if (Count == 0)
            {
                return;
            }

            GraphicsDevice Device = g.GraphicsDevice;
            if (CursorEffect == null)
            {
                CursorEffect = new BasicEffect(Device);
                CursorEffect.VertexColorEnabled = true;
            }

            g.End();
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            Device.DepthStencilState = DepthStencilState.None;
            CursorEffect.World = Matrix.Identity;
            CursorEffect.View = Camera.View;
            CursorEffect.Projection = Camera.Projection;
            foreach (EffectPass ActivePass in CursorEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.LineList, ColliderLines, 0, Count / 2);
            }

            Device.DepthStencilState = PreviousDepth;
            g.Begin();
        }

        // What a walker without a physics body tests in StepBody: piece bodies, model hulls and scatter trunks.
        void AddWalkBlockers(Vector3 Focus, float Reach)
        {
            MapInfo Here = ChunkCross.At(Focus.X, Focus.Z);
            if (Here != null && Here.MapMapContainer != null)
            {
                float LocalX = Focus.X - Here.MapMapContainer.OffsetX;
                float LocalY = Focus.Z - Here.MapMapContainer.OffsetY;
                List<Structure> ListScratch = new List<Structure>();
                List<PieceGroup> ListGroups = new List<PieceGroup>();
                StructureWorld.Near(Here, LocalX - Reach, LocalY - Reach, LocalX + Reach, LocalY + Reach, ListScratch, ListGroups);
                Vector3 Origin = ChunkOrigin.Near(Here);
                foreach (PieceGroup ActiveGroup in ListGroups)
                {
                    Vector3 Frame = Origin - new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    if (ActiveGroup.Furniture != null)
                    {
                        foreach (FurnitureItem ActiveFurniture in ActiveGroup.Furniture)
                        {
                            if (ActiveFurniture != null && ActiveFurniture.BlocksBody())
                            {
                                foreach (BoxVolume Solid in ActiveFurniture.CollisionVolumes())
                                {
                                    AddWalkBox(Solid, Frame, Color.Orange);
                                }
                            }
                        }
                    }

                    if (ActiveGroup.Buildings != null)
                    {
                        foreach (BuildingItem ActiveBuilding in ActiveGroup.Buildings)
                        {
                            if (ActiveBuilding == null)
                            {
                                continue;
                            }

                            if (ActiveBuilding.BlocksBody())
                            {
                                AddWalkBox(ActiveBuilding.Body, Frame, Color.Orange);
                            }
                            if (ActiveBuilding.BlocksWithModel())
                            {
                                foreach (BoxVolume Solid in ActiveBuilding.ModelSolids())
                                {
                                    AddWalkBox(Solid, Frame, Color.Orange);
                                }
                            }

                            BoxVolume Hull;
                            if (ActiveBuilding.TryHull(out Hull))
                            {
                                AddWalkBox(Hull, Frame, Color.Magenta);
                            }
                        }
                    }
                }
            }

            if (ChunkCross.Maps == null)
            {
                return;
            }

            foreach (MapInfo ActiveChunk in ChunkCross.Maps)
            {
                if (ActiveChunk == null || ActiveChunk.MapMapContainer == null)
                {
                    continue;
                }

                MapContainer Area = ActiveChunk.MapMapContainer;
                float SpanX;
                if (Area.SpanX > 0f)
                {
                    SpanX = Area.SpanX;
                }
                else
                {
                    SpanX = 256f;
                }
                float SpanY;
                if (Area.SpanY > 0f)
                {
                    SpanY = Area.SpanY;
                }
                else
                {
                    SpanY = 256f;
                }
                float Ground = HeightField.Feet(ActiveChunk, SpanX * 0.5f, SpanY * 0.5f);
                PhysicsManager.ColliderOutline Border = new PhysicsManager.ColliderOutline();
                Vector3 Corner = ChunkOrigin.Near(ActiveChunk);
                Border.World = Matrix.CreateScale(SpanX - 0.5f, 48f, SpanY - 0.5f) * Matrix.CreateTranslation(Corner.X + SpanX * 0.5f, Ground + 24f, Corner.Z + SpanY * 0.5f);
                Border.Tint = Color.DeepSkyBlue;
                ListCollider.Add(Border);
            }

            List<BoxVolume> ListTrunks = new List<BoxVolume>();
            foreach (MapInfo ActiveChunk in ChunkCross.Maps)
            {
                if (ActiveChunk == null || ActiveChunk.MapMapContainer == null)
                {
                    continue;
                }

                ListTrunks.Clear();
                ForestScatter.Collect(ActiveChunk, ListTrunks);
                Vector3 Origin = ChunkOrigin.Near(ActiveChunk);
                foreach (BoxVolume ActiveTrunk in ListTrunks)
                {
                    AddWalkBox(ActiveTrunk, Origin, Color.SpringGreen);
                }
            }
        }

        void AddWalkBox(BoxVolume Box, Vector3 Frame, Color Tint)
        {
            PhysicsManager.ColliderOutline Outline = new PhysicsManager.ColliderOutline();
            Outline.World = Matrix.CreateScale(Math.Max(Box.Width, 0.5f), Math.Max(Box.Height, 0.5f), Math.Max(Box.Length,
                0.5f)) * Matrix.CreateRotationY(-Box.Angle) * Matrix.CreateTranslation(Box.Position.X + Frame.X, Box.Position.Z + Box.Height * 0.5f + Frame.Y, Box.Position.Y + Frame.Z);
            Outline.Tint = Tint;
            ListCollider.Add(Outline);
        }

        // Past this distance from the eye, the far ground takes the place of the chunks'.
        public static float DrawReach()
        {
            return DrawChunkRadius * PictureOptions.Reach + 512f;
        }

        public static float ChunkDistance(MapInfo Info, IList<Vector3> Eyes)
        {
            if (Info == null || Info.MapMapContainer == null || Eyes == null || Eyes.Count == 0)
            {
                return 0f;
            }

            float Best = float.MaxValue;
            for (int E = 0; E < Eyes.Count; E++)
            {
                float Distance = ChunkDistance(Info, Eyes[E]);
                if (Distance < Best)
                {
                    Best = Distance;
                }
            }

            return Best;
        }

        internal static float ChunkDistance(MapInfo Info, Vector3 Eye)
        {
            if (Info == null || Info.MapMapContainer == null)
            {
                return 0f;
            }

            float MinX = Info.MapMapContainer.OffsetX;
            float MinZ = Info.MapMapContainer.OffsetY;
            float SpanX;
            if (Info.MapMapContainer.SpanX > 1f)
            {
                SpanX = Info.MapMapContainer.SpanX;
            }
            else
            {
                SpanX = 256f;
            }
            float SpanZ;
            if (Info.MapMapContainer.SpanY > 1f)
            {
                SpanZ = Info.MapMapContainer.SpanY;
            }
            else
            {
                SpanZ = 256f;
            }
            float NearX;
            if (Eye.X < MinX)
            {
                NearX = MinX;
            }
            else
 if (Eye.X > MinX + SpanX)
                {
                    NearX = MinX + SpanX;
                }
                else
                {
                    NearX = Eye.X;
                }
            float NearZ;
            if (Eye.Z < MinZ)
            {
                NearZ = MinZ;
            }
            else
 if (Eye.Z > MinZ + SpanZ)
                {
                    NearZ = MinZ + SpanZ;
                }
                else
                {
                    NearZ = Eye.Z;
                }
            float DX = Eye.X - NearX;
            float DZ = Eye.Z - NearZ;
            return (float)Math.Sqrt(DX * DX + DZ * DZ);
        }

        static BoundingFrustum ChunkSight(CustomSpriteBatch g, Camera3D Camera)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1.6f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(Camera.FieldOfView, Aspect, 1f, DrawReach() + 512f);
            return new BoundingFrustum(Camera.View * Projection);
        }

        static bool ChunkVisible(MapInfo Info, BoundingFrustum Sight, Vector3 Eye)
        {
            if (Info == null || Info.MapMapContainer == null || Sight == null)
            {
                return true;
            }

            Vector3 WorldEye = WorldAnchor.Absolute(Eye);
            if (ChunkDistance(Info, WorldEye) > DrawReach())
            {
                return false;
            }

            Vector3 Origin = ChunkOrigin.Near(Info);
            float MinX = Origin.X;
            float MinZ = Origin.Z;
            float SpanX;
            if (Info.MapMapContainer.SpanX > 1f)
            {
                SpanX = Info.MapMapContainer.SpanX;
            }
            else
            {
                SpanX = 256f;
            }
            float SpanZ;
            if (Info.MapMapContainer.SpanY > 1f)
            {
                SpanZ = Info.MapMapContainer.SpanY;
            }
            else
            {
                SpanZ = 256f;
            }
            float Bottom = -160f;
            float Top = 320f;
            if (Info.Heights != null && Info.Heights.Heights != null)
            {
                // Terrain can extend well above the old fixed 320-unit ceiling.
                // A conservative vertical extent also includes trees and buildings.
                Bottom = Math.Min(Bottom, Info.Heights.MinimumHeight);
                Top = Math.Max(Top, Info.Heights.MaximumHeight + 512f);
            }

            // The ground of the chunk can be far below someone who stands on a castle.
            foreach (PlayerCharacter Resident in Info.People)
            {
                Bottom = Math.Min(Bottom, Resident.Position.Z);
                Top = Math.Max(Top, Resident.Position.Z + PeopleHeadroom);
            }

            BoundingBox Box = new BoundingBox(new Vector3(MinX, Bottom, MinZ), new Vector3(MinX + SpanX, Top, MinZ + SpanZ));
            return Sight.Intersects(Box);
        }
    }
}
