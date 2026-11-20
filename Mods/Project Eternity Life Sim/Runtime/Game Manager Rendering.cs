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
        readonly List<Map3DDrawable> RenderCursors;
        readonly List<Map3DDrawable> RenderWater;
        readonly List<MapInfo> RenderTerrain;
        readonly List<LifeSimMap> RenderGrids;
        public void DrawChunks(CustomSpriteBatch g, Camera3D Camera, Action<LifeSimMap> Prepare, ZoneDraft Draft = null, PlaySession Viewer = null)
        {
            LifeSimRenderResources.SetContent(g.GraphicsDevice, Content);
            DungeonGlow.Clear();
            if (Viewer != null && Viewer.InDungeon && Home.Dungeon != null && Camera != null)
            {
                int FloorIndex;
                if (Home.Dungeon.FloorOf.TryGetValue(Viewer.PartyId, out FloorIndex))
                {
                    DungeonFloor Floor = Home.Dungeon.Visit(FloorIndex);
                    int X = 0;
                    int Y = 0;
                    if (Home.Dungeon.CellX.ContainsKey(Viewer.PartyId))
                    {
                        X = Home.Dungeon.CellX[Viewer.PartyId];
                        Y = Home.Dungeon.CellY[Viewer.PartyId];
                    }

                    Home.Dungeon.Settle(Viewer.PartyId);
                    float Px;
                    float Py;
                    Vector3 Focus = DungeonView.Spot(X, Y, 0);
                    if (Home.Dungeon.PosX.TryGetValue(Viewer.PartyId, out Px) && Home.Dungeon.PosY.TryGetValue(Viewer.PartyId, out Py))
                    {
                        float Feet = 0f;
                        if (!Home.Dungeon.Altitude.TryGetValue(Viewer.PartyId, out Feet))
                        {
                            Feet = DungeonRun.GroundAt(Floor, Px, Py);
                        }

                        Focus = new Vector3(Px, Feet, Py);
                    }

                    g.End();
                    Vector3 Eye = Matrix.Invert(Camera.View).Translation;
                    SkyDraw.Light(Clock, this, Eye);
                    SceneShade.Begin(g.GraphicsDevice);
                    PlacedBoxDraw.Dungeon(g.GraphicsDevice, Floor, Camera.View, Camera.Projection, Eye, Focus, Home.Dungeon, FloorIndex);
                    DungeonCharacterMind Mind;

                    PartyMember SelectedPartyMember = Home.Dungeon.Party.Find(Viewer.PartyId);

                    if (SelectedPartyMember != null)
                    {
                        if (SelectedPartyMember.Body != null)
                        {
                            Mind = SelectedPartyMember.Body.DungeonMind;
                        }
                        else
                        {
                            Mind = null;
                        }
                    }
                    else
                    {
                        Mind = null;
                    }
                    PlayerCharacter Target;

                    DungeonCharacterMind Mind2 = Mind;

                    PlayerCharacter ActionTarget2 = null;

                    if (Mind2 != null)
                    {
                        ActionTarget2 = Mind2.ActionTarget;
                    }

                    PlayerCharacter ActionTarget3 = ActionTarget2;

                    if (ActionTarget3 != null)
                    {
                        Target = ActionTarget3;
                    }
                    else
 if (Viewer.View == CameraStyle.Eyes || Viewer.View == CameraStyle.Orbit)
                        {
                            Target = Viewer.DungeonAimTarget;
                        }
                        else
 if (Mind != null)
                            {
                                Target = Mind.Target;
                            }
                            else
                            {
                                Target = null;
                            }
                    if (Target != null && Mind != null && Mind.Visible(Target) && Target.CurrentHP > 0)
                    {
                        PlacedBoxDraw.HighlightPerson(g.GraphicsDevice, Target, Camera.View, Camera.Projection, Vector3.Zero);
                    }
                    SceneShade.Present(g.GraphicsDevice, Camera, this, null, (Device, View, Projection) => PlacedBoxDraw.DungeonDepth(Device, Floor, View, Projection, Eye, Focus, Home.Dungeon, FloorIndex), Camera.Projection, true);
                    g.Begin();
                    BeginOverlay(g);
                    DungeonView.DrawSpellFeedback(g, Camera, Mind);
                    DungeonCombatPresentation.DrawTarget(g, Camera, Mind, Target);
                    return;
                }
            }

            g.End();
            Vector3 Look;
            if (Camera != null)
            {
                Look = Matrix.Invert(Camera.View).Translation;
            }
            else
            {
                Look = Vector3.Zero;
            }
            if (Camera != null)
            {
                SkyDraw.Light(Clock, this, Look);
            }

            TownMass.Prepare(this);
            LifeSimRenderResources.Get(g.GraphicsDevice).Shadows.Render(g.GraphicsDevice, Viewer, this, Camera);
            if (Camera != null)
            {
                Viewport ReflectionPane = g.GraphicsDevice.Viewport;
                Matrix ReflectionProjection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, ReflectionPane.Width / (float)Math.Max(1, ReflectionPane.Height), 1f, 10000f);
                WaterReflection.Prepare(g.GraphicsDevice, Viewer, Camera.View, ReflectionProjection, ListUpdatedMap);
            }
            SceneShade.Begin(g.GraphicsDevice);
            if (Camera != null)
            {
                Viewport Pane = g.GraphicsDevice.Viewport;
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Pane.Width / (float)Math.Max(1, Pane.Height), 1f, 10000f);
                LampGlow.Gather(ListUpdatedMap, Look, Camera.View, Projection, g.GraphicsDevice);
            }
            Occlusion.Gather(this, Look);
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

            bool Sheet = Camera != null && HorizonSheet.Ready;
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

                HorizonSheet.Draw(g.GraphicsDevice, Camera, Clock, this, SelectedWho);
                g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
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

            DrawHeight(g, Camera, ListTerrain, SelectedRider);
            g.End();
            if (!Sheet)
            {
                SkyDraw.Draw(g.GraphicsDevice, Camera, Clock, this);
            }

            g.Begin();
            for (int G = 0; G < ListGrids.Count; G++)
            {
                ListGrids[G].ClearOnDraw = false;
                ListGrids[G].Draw(g);
                ListGrids[G].ClearOnDraw = true;
            }

            for (int W = 0; W < ListWaterPass.Count; W++)
            {
                ListWaterPass[W].DrawWater(g);
            }

            DrawHeightWater(g, Camera, ListTerrain);

            for (int C = 0; C < ListCursors.Count; C++)
            {
                ListCursors[C].DrawCursor(g);
            }

            BuildingZoneDraw.All(g.GraphicsDevice, Camera, ListUpdatedMap, Lots.Lots, Draft);
            WeatherDraw.All(g, Camera, this);
            g.End();
            SceneShade.Present(g.GraphicsDevice, Camera, this, ListTerrain);
            g.Begin();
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

        void DrawHeight(CustomSpriteBatch g, Camera3D Camera, List<MapInfo> Terrain, PlayerCharacter Rider)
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
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            Matrix View = Camera.View;
            bool Watching = Vector3.DistanceSquared(Camera.LookAtTarget, Camera.CameraPosition3D) > 4f;
            Vector3 Focus;
            if (Watching)
            {
                Focus = WorldAnchor.Render(Camera.LookAtTarget);
            }
            else
            {
                Focus = Vector3.Zero;
            }
            GraphicsDevice Device = g.GraphicsDevice;
            HeightDraw.DrawLoaded(Device, LoadedGround, View, Projection);
            if (Terrain == null || Terrain.Count == 0)
            {
                return;
            }

            RideGuide.DrawNear(Device, View, Projection, Terrain, Rider);

            LifeSimRenderResources.Get(Device).Forest.DrawBlobs(Device, Terrain, View, Projection);
            ForestScatter.Draw(Device, Terrain, View, Projection, false);
            ForestScatter.Draw(Device, Terrain, View, Projection, true);

            GrassDraw.All(Device, Terrain, View, Projection, WorldAnchor.Render(Camera.CameraPosition3D));

            for (int T = 0; T < Terrain.Count; T++)
            {
                LandmarkDraw.Draw(Device, Terrain[T], View, Projection);
                MeshChunk.Draw(Device, Terrain[T], View, Projection);
            }

            DrawStructures(Device, Terrain, View, Projection, Focus, Watching);

            for (int T = 0; T < Terrain.Count; T++)
            {
                MapInfo Info = Terrain[T];
                if (Info.People == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                for (int P = 0; P < Info.People.Count; P++)
                {
                    PlayerCharacter Who = Info.People[P];
                    if (Who == null || Who.Combat.HiddenFromBattle)
                    {
                        continue;
                    }

                    Who.Rendering.Draw3DOnMap(Device, View, Projection, Shift);
                }
            }
        }

        // Structures are drawn once from their indexed bounds, including when those bounds cross chunks.
        void DrawStructures(GraphicsDevice Device, List<MapInfo> Terrain, Matrix View, Matrix Projection, Vector3 Focus, bool Watching)
        {
            const float ModelSlack = 32f;
            PieceSight Sight = PlacedBoxDraw.SightOf(View, Projection, 0, false, Focus, Watching);
            foreach (MapInfo ActiveChunk in Terrain)
            {
                PlacedBoxDraw.AimPaths(ActiveChunk.LooseBuildings);
                PlacedBoxDraw.Pieces(Device, ActiveChunk.LooseFurniture, ActiveChunk.LooseBuildings, ChunkOrigin.Near(ActiveChunk), ActiveChunk.Heights, Sight);
                PlacedBoxDraw.ResourceNodes(Device, ActiveChunk, ChunkOrigin.Near(ActiveChunk), Sight);
            }

            ListDrawnStructure.Clear();
            Structures.Overlapping(Terrain, 0f, ListDrawnStructure);
            if (ListDrawnStructure.Count == 0)
            {
                return;
            }

            BoundingFrustum Frustum = new BoundingFrustum(View * Projection);
            foreach (Structure ActiveStructure in ListDrawnStructure)
            {
                BoundingBox Bounds = ActiveStructure.Bounds;
                bool DrawnByGrid = false;
                HeightField Ground = null;
                foreach (MapInfo ActiveChunk in Terrain)
                {
                    if (Ground == null)
                    {
                        Ground = ActiveChunk.Heights;
                    }

                    LifeSimMap Grid;
                    if (ActiveChunk.MapMapContainer == null)
                    {
                        Grid = null;
                    }
                    else
                    {
                        Grid = ActiveChunk.MapMapContainer.ActiveMap as LifeSimMap;
                    }
                    float MinX;
                    float MinY;
                    float MaxX;
                    float MaxY;
                    if (Grid != null && Grid.LayerManager != null && Grid.LayerManager.LayerHolderDrawable != null && StructureWorld.RectOf(ActiveChunk, 0f, out MinX, out MinY, out MaxX, out MaxY)
                        && Bounds.Min.X <= MaxX && Bounds.Max.X >= MinX && Bounds.Min.Y <= MaxY && Bounds.Max.Y >= MinY)
                    {
                        DrawnByGrid = true;
                        break;
                    }
                }

                if (DrawnByGrid)
                {
                    continue;
                }

                if (!ActiveStructure.PiecesLoaded)
                {
                    TownMass.DrawProxy(Device, ActiveStructure, View, Projection);
                    continue;
                }

                BoundingBox Rendered = new BoundingBox(new Vector3((float)(Bounds.Min.X - WorldAnchor.X) - ModelSlack, Bounds.Min.Z - ModelSlack, (float)(Bounds.Min.Y - WorldAnchor.Z) - ModelSlack), new Vector3((float)(Bounds.Max.X - WorldAnchor.X) + ModelSlack, Bounds.Max.Z + ModelSlack,
                    (float)(Bounds.Max.Y - WorldAnchor.Z) + ModelSlack));
                if (!Frustum.Intersects(Rendered))
                {
                    continue;
                }

                PlacedBoxDraw.AimPaths(ActiveStructure.Buildings);
                PlacedBoxDraw.Pieces(Device, ActiveStructure.Furniture, ActiveStructure.Buildings, ChunkOrigin.Near(ActiveStructure.OriginX, ActiveStructure.OriginY), Ground, ActiveStructure, Sight);
            }
        }

        void DrawHeightWater(CustomSpriteBatch g, Camera3D Camera, List<MapInfo> Terrain)
        {
            if (g == null || Camera == null || Terrain == null || Terrain.Count == 0)
            {
                return;
            }

            Viewport Pane = g.GraphicsDevice.Viewport;
            if (Pane.Height <= 0)
            {
                return;
            }

            float Aspect = Pane.Width / (float)Pane.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            Matrix View = Camera.View;
            Vector3 Eye = Matrix.Invert(View).Translation;
            GraphicsDevice Device = g.GraphicsDevice;
            for (int T = 0; T < Terrain.Count; T++)
            {
                MapInfo Info = Terrain[T];
                WaterDraw.All(Device, Content, Info.Water, null, Info.Tracks, View, Projection, ChunkOrigin.Near(Info), Eye, Info.Heights, Info);
            }

            Ocean.Draw(Device, View, Projection, Terrain);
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
                                AddWalkBox(ActiveFurniture.Body, Frame, Color.Orange);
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

        static float DrawReach()
        {
            return DrawChunkRadius * PictureOptions.Reach + 512f;
        }

        static float ChunkDistance(MapInfo Info, IList<Vector3> Eyes)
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

        static float ChunkDistance(MapInfo Info, Vector3 Eye)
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
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, DrawReach() + 512f);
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
            BoundingBox Box = new BoundingBox(new Vector3(MinX, Bottom, MinZ), new Vector3(MinX + SpanX, Top, MinZ + SpanZ));
            return Sight.Intersects(Box);
        }
    }
}
