using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.LightningSystem;
using ProjectEternity.GameScreens;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class WeatherDraw
    {

        static RasterizerState SheetRaster;
        public static void PrepareFrame(CustomSpriteBatch Batch, NavMapGameManager World)
        {
            if (Batch == null || World == null)
            {
                return;
            }

            GraphicsDevice Device = Batch.GraphicsDevice;
            Viewport Full = Device.Viewport;
            try
            {
                Ensure(World);
            }
            finally
            {
                Device.SetRenderTarget(null);
                Device.Viewport = Full;
            }
        }

        public static void All(CustomSpriteBatch Batch, Camera3D Camera, NavMapGameManager World)
        {
            if (Batch == null || Camera == null || World == null)
            {
                return;
            }

            GraphicsDevice Device = Batch.GraphicsDevice;
            Viewport Pane = Device.Viewport;
            Batch.End();
            try
            {
                Device.Viewport = Pane;
                DrawVolumes(Device, Camera, World);
                SnowDraw.Draw(Device, Camera, World);
                DrawBolt(Device, Camera, Pane);
            }
            finally
            {
                Device.Viewport = Pane;
                Batch.Begin();
            }
        }

        static void DrawVolumes(GraphicsDevice Device, Camera3D Camera, NavMapGameManager World)
        {
            int StreakCount = Streaks(Camera);
            bool Pouring = Droplets != null && Climate.Now.Rain > 0.05f;
            if (StreakCount < 3 && !RingReady() && !Pouring && !RunoffLive())
            {
                return;
            }

            Viewport Pane = Device.Viewport;
            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRaster = Device.RasterizerState;
            SamplerState PreviousSampler = Device.SamplerStates[0];
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            BasicEffect Effect = TextureEffect(Device);
            Effect.View = Camera.View;
            Effect.Projection = Projection;
            Effect.World = Matrix.Identity;
            DrawRings(Device, Camera, Projection);

            if (StreakCount >= 3 && RainLine != null)
            {
                Device.BlendState = BlendState.Additive;
                Device.SamplerStates[0] = SamplerState.LinearClamp;
                Effect.Texture = RainLine;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, StreakVerts, 0, StreakCount / 3);
                }
            }

            if (Pouring || RunoffLive())
            {
                DrawPour(Device, Camera, Projection, World, Effect);
            }

            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRaster;
            Device.SamplerStates[0] = PreviousSampler;
        }

        static int Streaks(Camera3D Camera)
        {
            if (RainLine == null)
            {
                return 0;
            }

            if (StreakVerts == null || StreakVerts.Length < (DropCap + DripCap) * 6)
            {
                StreakVerts = new VertexPositionColorTexture[(DropCap + DripCap) * 6];
            }

            Vector3 Eye = Camera.CameraPosition3D;
            int Count = 0;
            float WideRatio = RainLine.Height / (float)Math.Max(RainLine.Width, 1);
            for (int D = 0; D < Drops.Count; D++)
            {
                Count = WriteStreak(Drops[D], Eye, Count, WideRatio);
            }

            for (int D = 0; D < Drips.Count; D++)
            {
                Count = WriteStreak(Drips[D], Eye, Count, WideRatio);
            }

            return Count;
        }

        static int WriteStreak(Drop Drop, Vector3 Eye, int Count, float WideRatio)
        {
            if (!Drop.Live || Count + 6 > StreakVerts.Length)
            {
                return Count;
            }

            Vector3 Center = WorldAnchor.Render(Drop.Position);
            Eye = WorldAnchor.Render(Eye);
            float Dist = (Center - Eye).Length();
            float HalfLong;
            float Thin;
            int Alpha;
            if (Drop.Drip)
            {
                HalfLong = MathHelper.Lerp(1.4f, 3.1f, MathHelper.Clamp((Dist - 8f) / 40f, 0f, 1f));
                Thin = 0.55f;
                Alpha = 128;
            }
            else
            {
                HalfLong = MathHelper.Lerp(0.7f, 2.4f, MathHelper.Clamp((Dist - 6f) / 36f, 0f, 1f));
                if (Dist < 28f)
                {
                    Thin = 0.4f;
                }
                else
                {
                    Thin = 1f;
                }
                if (Dist < 18f)
                {
                    Alpha = 50;
                }
                else
                {
                    Alpha = 86;
                }
                if (Show > 0.05d)
                {
                    Alpha += 28;
                }
            }

            Color Rain = Color.FromNonPremultiplied(176, 196, 214, Alpha);
            Vector3 Motion = new Vector3(Drop.Drift.X, -Drop.Speed, Drop.Drift.Y);
            if (Motion.LengthSquared() < 1f)
            {
                Motion = new Vector3(0f, -1f, 0f);
            }

            Motion.Normalize();
            Vector3 Along = Motion * HalfLong;
            Vector3 Side = Vector3.Cross(Along, Center - Eye);
            if (Side.LengthSquared() < 0.0001f)
            {
                Side = new Vector3(HalfLong * WideRatio * Thin, 0f, 0f);
            }
            else
            {
                Side.Normalize();
                Side *= HalfLong * WideRatio * Thin;
            }

            Vector3 Top = Center - Along;
            Vector3 Bottom = Center + Along;
            StreakVerts[Count++] = new VertexPositionColorTexture(Top - Side, Rain, new Vector2(0f, 0f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Top + Side, Rain, new Vector2(0f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Rain, new Vector2(1f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Top - Side, Rain, new Vector2(0f, 0f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Rain, new Vector2(1f, 1f));
            StreakVerts[Count++] = new VertexPositionColorTexture(Bottom - Side, Rain, new Vector2(1f, 0f));
            return Count;
        }

        static void DrawBolt(GraphicsDevice Device, Camera3D Camera, Viewport Pane)
        {
            if (Show <= 0d || Bolt == null || Camera == null)
            {
                return;
            }

            if (FreshBolt)
            {
                Bolt.CreateNewLightningBolt(BoltStart, BoltEnd);
                FreshBolt = false;
            }

            float Aspect;
            if (Pane.Height > 0)
            {
                Aspect = Pane.Width / (float)Pane.Height;
            }
            else
            {
                Aspect = 1f;
            }
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            Bolt.SetWorldViewProjectionMatrix(Matrix.CreateTranslation(-(float)WorldAnchor.X, 0f, -(float)WorldAnchor.Z), Camera.View, Projection);
            Bolt.DrawInPlace(Device);
        }

        static bool SheetReady(Camera3D Camera)
        {
            for (int P = 0; P < SheetCount; P++)
            {
                if (PaneSheets[P].Camera == Camera && PaneSheets[P].Ready)
                {
                    return true;
                }
            }

            return false;
        }

        static void ProjectSheets(GraphicsDevice Device, NavMapGameManager World)
        {
            SheetCount = 0;
            if (Device == null || World == null || World.ListLocalPlayer == null || StencilEffect == null || RippleTarget == null)
            {
                return;
            }

            int Live = 0;
            for (int L = 0; L < World.ListLocalPlayer.Count; L++)
            {
                if (World.ListLocalPlayer[L] != null)
                {
                    Live++;
                }
            }

            if (Live == 0)
            {
                return;
            }

            Viewport Full = Device.Viewport;
            Rectangle[] ArrayPanes = SplitLayout.Panes(Live, Full.Width, Full.Height, World.SecondPlayerOnLeft);
            int Pane = 0;
            for (int L = 0; L < World.ListLocalPlayer.Count && Pane < ArrayPanes.Length && SheetCount < PaneSheets.Length; L++)
            {
                PlayerOverseer Player = World.ListLocalPlayer[L];
                if (Player == null)
                {
                    continue;
                }

                Rectangle Area = ArrayPanes[Pane];
                Pane++;
                if (Player.Camera == null || Area.Width < 2 || Area.Height < 2)
                {
                    continue;
                }

                WorldAnchor.Push(World.ViewChunk(Player));
                try
                {
                    RainSheet Sheet = PaneSheets[SheetCount];
                    Sheet.Camera = Player.Camera;
                    Sheet.Ready = false;
                    Sheet.Ground = null;
                    Sheet.Roofs = null;
                    if (ProjectSheet(Device, World, Player.Camera, Area, ref Sheet))
                    {
                        PaneSheets[SheetCount] = Sheet;
                        SheetCount++;
                    }
                }
                finally
                {
                    WorldAnchor.Pop();
                }
            }

            Device.SetRenderTarget(null);
            Device.Viewport = Full;
        }

        static bool ProjectSheet(GraphicsDevice Device, NavMapGameManager World, Camera3D Camera, Rectangle Area, ref RainSheet Sheet)
        {
            Vector3 Eye = Camera.CameraPosition3D;
            float Height = Surface(Camera.LookAtTarget.X, Camera.LookAtTarget.Z) + 1.2f;
            Vector3 A;
            Vector3 B;
            Vector3 C;
            Vector3 D;
            ViewGround(Camera, Area, Eye, Height, out A, out B, out C, out D);
            float MinX = Math.Min(Math.Min(A.X, B.X), Math.Min(C.X, D.X));
            float MaxX = Math.Max(Math.Max(A.X, B.X), Math.Max(C.X, D.X));
            float MinZ = Math.Min(Math.Min(A.Z, B.Z), Math.Min(C.Z, D.Z));
            float MaxZ = Math.Max(Math.Max(A.Z, B.Z), Math.Max(C.Z, D.Z));
            if (RainAt(World.Clock, World.RootMapContainer, (MinX + MaxX) * 0.5f + (float)WorldAnchor.X, (MinZ + MaxZ) * 0.5f + (float)WorldAnchor.Z) <= 0f)
            {
                return false;
            }

            if (PlaceMask == null || PlaceMask.IsDisposed || PlaceMask.GraphicsDevice != Device)
            {
                PlaceMask = new Texture2D(Device, MaskSize, MaskSize, false, SurfaceFormat.Color);
            }

            FillMask(World, MinX, MinZ, MaxX, MaxZ);
            float SpanX = Math.Max(MaxX - MinX, 1f);
            float SpanZ = Math.Max(MaxZ - MinZ, 1f);
            float Scroll = (float)RippleTime * 0.15f;
            int SheetVerts = SheetGrid * SheetGrid * 6;
            if (Sheet.Ground == null || Sheet.Ground.Length != SheetVerts)
            {
                Sheet.Ground = new VertexPositionTexture[SheetVerts];
            }

            VertexPositionTexture[] ArrayMaskGround = new VertexPositionTexture[SheetVerts];
            Sheet.Roofs = RoofMeshes(World, MinX, MinZ, MaxX, MaxZ, Scroll);
            FillSheet(Sheet.Ground, ArrayMaskGround, A, B, C, D, MinX, MinZ, SpanX, SpanZ, Scroll);
            if (Sheet.Stencil == null || Sheet.Stencil.IsDisposed || Sheet.Stencil.Width != Area.Width || Sheet.Stencil.Height != Area.Height || Sheet.Stencil.GraphicsDevice != Device)
            {
                Sheet.Stencil = new RenderTarget2D(Device, Area.Width, Area.Height, false, SurfaceFormat.Color, DepthFormat.Depth24);
            }

            Viewport Previous = Device.Viewport;
            Device.SetRenderTarget(Sheet.Stencil);
            Device.Viewport = new Viewport(0, 0, Area.Width, Area.Height);
            Device.Clear(Color.Transparent);
            float Aspect = Area.Width / (float)Area.Height;
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
            BasicEffect Blit = MaskBlit(Device);
            Blit.View = Camera.View;
            Blit.Projection = Projection;
            Blit.World = Matrix.Identity;
            Blit.Texture = PlaceMask;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SamplerStates[0] = SamplerState.PointClamp;
            foreach (EffectPass Pass in Blit.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                Device.SamplerStates[0] = SamplerState.PointClamp;
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayMaskGround, 0, ArrayMaskGround.Length / 3);
            }

            if (Sheet.Roofs != null && Sheet.Roofs.Length >= 3 && GameScreen.sprPixel != null)
            {
                Blit.Texture = GameScreen.sprPixel;
                foreach (EffectPass Pass in Blit.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, Sheet.Roofs, 0, Sheet.Roofs.Length / 3);
                }
            }

            Device.SetRenderTarget(null);
            Device.Viewport = Previous;
            Sheet.Ready = true;
            return true;
        }

        static void FillSheet(VertexPositionTexture[] Ground, VertexPositionTexture[] Mask, Vector3 A, Vector3 B, Vector3 C, Vector3 D, float MinX, float MinZ, float SpanX, float SpanZ, float Scroll)
        {
            int Write = 0;
            for (int Z = 0; Z < SheetGrid; Z++)
            {
                for (int X = 0; X < SheetGrid; X++)
                {
                    Vector3 P00 = SheetPoint(A, B, C, D, X, Z);
                    Vector3 P10 = SheetPoint(A, B, C, D, X + 1, Z);
                    Vector3 P11 = SheetPoint(A, B, C, D, X + 1, Z + 1);
                    Vector3 P01 = SheetPoint(A, B, C, D, X, Z + 1);
                    Write = SheetCorner(Ground, Mask, Write, P00, MinX, MinZ, SpanX, SpanZ, Scroll);
                    Write = SheetCorner(Ground, Mask, Write, P10, MinX, MinZ, SpanX, SpanZ, Scroll);
                    Write = SheetCorner(Ground, Mask, Write, P11, MinX, MinZ, SpanX, SpanZ, Scroll);
                    Write = SheetCorner(Ground, Mask, Write, P00, MinX, MinZ, SpanX, SpanZ, Scroll);
                    Write = SheetCorner(Ground, Mask, Write, P11, MinX, MinZ, SpanX, SpanZ, Scroll);
                    Write = SheetCorner(Ground, Mask, Write, P01, MinX, MinZ, SpanX, SpanZ, Scroll);
                }
            }
        }

        static Vector3 SheetPoint(Vector3 A, Vector3 B, Vector3 C, Vector3 D, int X, int Z)
        {
            float U = X / (float)SheetGrid;
            float V = Z / (float)SheetGrid;
            Vector3 Left = Vector3.Lerp(A, D, V);
            Vector3 Right = Vector3.Lerp(B, C, V);
            Vector3 At = Vector3.Lerp(Left, Right, U);
            At.Y = GroundAt(At.X + (float)WorldAnchor.X, At.Z + (float)WorldAnchor.Z) + 0.2f;
            return At;
        }

        static int SheetCorner(VertexPositionTexture[] Ground, VertexPositionTexture[] Mask, int Write, Vector3 At, float MinX, float MinZ, float SpanX, float SpanZ, float Scroll)
        {
            Ground[Write] = new VertexPositionTexture(At, new Vector2(At.X * 0.035f, At.Z * 0.035f + Scroll));
            Mask[Write] = new VertexPositionTexture(At, new Vector2((At.X - MinX) / SpanX, (At.Z - MinZ) / SpanZ));
            return Write + 1;
        }

        static void DrawSheet(GraphicsDevice Device, Camera3D Camera, Matrix Projection)
        {
            if (StencilEffect == null || RippleTarget == null)
            {
                return;
            }

            for (int P = 0; P < SheetCount; P++)
            {
                RainSheet Sheet = PaneSheets[P];
                if (Sheet.Camera != Camera || !Sheet.Ready || Sheet.Stencil == null || Sheet.Ground == null)
                {
                    continue;
                }

                StencilEffect.Parameters["ViewProjection"].SetValue(Camera.View * Projection);
                StencilEffect.Parameters["Stencil"].SetValue(Sheet.Stencil);
                StencilEffect.Parameters["RippleMap"].SetValue(RippleTarget);
                Device.BlendState = BlendState.NonPremultiplied;
                Device.DepthStencilState = DepthStencilState.DepthRead;
                Device.RasterizerState = RasterizerState.CullNone;
                Device.SamplerStates[0] = SamplerState.LinearClamp;
                Device.SamplerStates[1] = SamplerState.LinearWrap;
                foreach (EffectPass Pass in StencilEffect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.BlendState = BlendState.NonPremultiplied;
                    Device.DepthStencilState = DepthStencilState.DepthRead;
                    Device.RasterizerState = DecalRaster();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, Sheet.Ground, 0, Sheet.Ground.Length / 3);
                    if (Sheet.Roofs != null && Sheet.Roofs.Length >= 3)
                    {
                        Device.DrawUserPrimitives(PrimitiveType.TriangleList, Sheet.Roofs, 0, Sheet.Roofs.Length / 3);
                    }
                }

                return;
            }
        }

        static VertexPositionTexture[] RoofMeshes(NavMapGameManager World, float MinX, float MinZ, float MaxX, float MaxZ, float Scroll)
        {
            IList<MapInfo> ListMaps = World.UpdatedMaps;
            if (ListMaps == null)
            {
                return null;
            }

            List<VertexPositionTexture> ListVertices = new List<VertexPositionTexture>();
            List<Structure> ListNearby = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            for (int M = 0; M < ListMaps.Count; M++)
            {
                MapInfo Chunk = ListMaps[M];
                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                ListGroups.Clear();
                StructureWorld.Near(Chunk, 0f, ListNearby, ListGroups);
                foreach (PieceGroup ActiveGroup in ListGroups)
                {
                    Vector3 Shift = ChunkOrigin.Near(Chunk) - new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    foreach (BuildingItem Box in ActiveGroup.Buildings)
                    {
                        if (Box == null || Box.Kind != BuildingKind.Floor || Box.Floor <= 0)
                        {
                            continue;
                        }

                        float LocalX = Box.Position.X + ActiveGroup.Shift.X;
                        float LocalZ = Box.Position.Y + ActiveGroup.Shift.Y;
                        if (LocalX < 0f || LocalZ < 0f || LocalX >= Chunk.MapMapContainer.SpanX || LocalZ >= Chunk.MapMapContainer.SpanY)
                        {
                            continue;
                        }

                        float WorldX = Box.Position.X + Shift.X;
                        float WorldZ = Box.Position.Y + Shift.Z;
                        if (WorldX < MinX || WorldX > MaxX || WorldZ < MinZ || WorldZ > MaxZ)
                        {
                            continue;
                        }

                        Roof(ListVertices, Box, Shift, Scroll);
                    }
                }
            }

            if (ListVertices.Count >= 3)
            {
                return ListVertices.ToArray();
            }
            else
            {
                return null;
            }
        }

        static void FillMask(NavMapGameManager World, float MinX, float MinZ, float MaxX, float MaxZ)
        {
            if (MaskPixels == null || MaskPixels.Length != MaskSize * MaskSize)
            {
                MaskPixels = new Color[MaskSize * MaskSize];
            }

            for (int M = 0; M < MaskPixels.Length; M++)
            {
                MaskPixels[M] = Color.White;
            }

            float SpanX = Math.Max(MaxX - MinX, 1f);
            float SpanZ = Math.Max(MaxZ - MinZ, 1f);
            IList<MapInfo> ListMaps = World.UpdatedMaps;
            if (ListMaps != null)
            {
                List<Structure> ListNearby = new List<Structure>();
                List<PieceGroup> ListGroups = new List<PieceGroup>();
                for (int M = 0; M < ListMaps.Count; M++)
                {
                    MapInfo Chunk = ListMaps[M];
                    if (Chunk == null || Chunk.MapMapContainer == null)
                    {
                        continue;
                    }

                    ListGroups.Clear();
                    StructureWorld.Near(Chunk, 0f, ListNearby, ListGroups);
                    foreach (PieceGroup ActiveGroup in ListGroups)
                    {
                        Vector3 Shift = ChunkOrigin.Near(Chunk) - new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                        foreach (BuildingItem Box in ActiveGroup.Buildings)
                        {
                            if (Box != null && Box.Kind == BuildingKind.Floor && Box.Floor > 0)
                            {
                                float LocalX = Box.Position.X + ActiveGroup.Shift.X;
                                float LocalY = Box.Position.Y + ActiveGroup.Shift.Y;
                                if (LocalX < 0f || LocalY < 0f || LocalX >= Chunk.MapMapContainer.SpanX || LocalY >= Chunk.MapMapContainer.SpanY)
                                {
                                    continue;
                                }

                                Punch(Box, Shift, MinX, MinZ, SpanX, SpanZ);
                            }
                        }
                    }
                }
            }

            if (PlaceMask == null || PlaceMask.IsDisposed || PlaceMask.GraphicsDevice == null)
            {
                return;
            }

            PlaceMask.SetData(MaskPixels);
        }

        static void Punch(BuildingItem Box, Vector3 Shift, float MinX, float MinZ, float SpanX, float SpanZ)
        {
            float Cose = (float)Math.Cos(Box.Angle);
            float Sine = (float)Math.Sin(Box.Angle);
            float HalfW = Box.Width * 0.5f;
            float HalfL = Box.Length * 0.5f;
            float Left = float.MaxValue;
            float Right = float.MinValue;
            float Top = float.MaxValue;
            float Bottom = float.MinValue;
            for (int C = 0; C < 4; C++)
            {
                float Along;
                if ((C & 1) == 0)
                {
                    Along = -HalfW;
                }
                else
                {
                    Along = HalfW;
                }
                float Across;
                if ((C & 2) == 0)
                {
                    Across = -HalfL;
                }
                else
                {
                    Across = HalfL;
                }
                float X = Box.Position.X + Along * Cose - Across * Sine + Shift.X;
                float Z = Box.Position.Y + Along * Sine + Across * Cose + Shift.Z;
                Left = Math.Min(Left, X);
                Right = Math.Max(Right, X);
                Top = Math.Min(Top, Z);
                Bottom = Math.Max(Bottom, Z);
            }

            int X0 = (int)Math.Floor((Left - MinX) / SpanX * MaskSize);
            int X1 = (int)Math.Ceiling((Right - MinX) / SpanX * MaskSize);
            int Z0 = (int)Math.Floor((Top - MinZ) / SpanZ * MaskSize);
            int Z1 = (int)Math.Ceiling((Bottom - MinZ) / SpanZ * MaskSize);
            if (X0 < 0)
            {
                X0 = 0;
            }

            if (Z0 < 0)
            {
                Z0 = 0;
            }

            if (X1 >= MaskSize)
            {
                X1 = MaskSize - 1;
            }

            if (Z1 >= MaskSize)
            {
                Z1 = MaskSize - 1;
            }

            for (int Z = Z0; Z <= Z1; Z++)
            {
                float WorldZ = MinZ + (Z + 0.5f) / MaskSize * SpanZ;
                float LocalY = WorldZ - Shift.Z;
                for (int X = X0; X <= X1; X++)
                {
                    float WorldX = MinX + (X + 0.5f) / MaskSize * SpanX;
                    if (Box.FootprintContains(WorldX - Shift.X, LocalY))
                    {
                        MaskPixels[Z * MaskSize + X] = Color.Transparent;
                    }
                }
            }
        }

        static void Roof(List<VertexPositionTexture> Vertices, BuildingItem Box, Vector3 Shift, float Scroll)
        {
            float Cose = (float)Math.Cos(Box.Angle);
            float Sine = (float)Math.Sin(Box.Angle);
            float HalfW = Box.Width * 0.5f;
            float HalfL = Box.Length * 0.5f;
            float Height = Box.Position.Z + Box.Height + 0.35f;
            Vector3 Corner(float Along, float Across)
            {
                float MapX = Box.Position.X + Along * Cose - Across * Sine;
                float MapY = Box.Position.Y + Along * Sine + Across * Cose;
                return new Vector3(MapX + Shift.X, Height, MapY + Shift.Z);
            }

            Vector3 A = Corner(-HalfW, -HalfL);
            Vector3 B = Corner(HalfW, -HalfL);
            Vector3 C = Corner(HalfW, HalfL);
            Vector3 D = Corner(-HalfW, HalfL);
            Vector2 Uv(Vector3 At)
            {
                return new Vector2(At.X * 0.035f, At.Z * 0.035f + Scroll);
            }

            Vertices.Add(new VertexPositionTexture(A, Uv(A)));
            Vertices.Add(new VertexPositionTexture(B, Uv(B)));
            Vertices.Add(new VertexPositionTexture(C, Uv(C)));
            Vertices.Add(new VertexPositionTexture(A, Uv(A)));
            Vertices.Add(new VertexPositionTexture(C, Uv(C)));
            Vertices.Add(new VertexPositionTexture(D, Uv(D)));
        }

        static RasterizerState DecalRaster()
        {
            if (SheetRaster == null)
            {
                SheetRaster = new RasterizerState();
                SheetRaster.CullMode = CullMode.None;
                SheetRaster.DepthBias = -0.001f;
                SheetRaster.SlopeScaleDepthBias = -1f;
            }

            return SheetRaster;
        }

        static BasicEffect MaskBlit(GraphicsDevice Device)
        {
            if (MaskEffect == null || MaskEffect.GraphicsDevice != Device)
            {
                MaskEffect = new BasicEffect(Device);
                MaskEffect.TextureEnabled = true;
                MaskEffect.VertexColorEnabled = false;
                MaskEffect.LightingEnabled = false;
            }

            return MaskEffect;
        }

        static void Sheets(List<VertexPositionColor> Vertices, Camera3D Camera, NavMapGameManager World)
        {
            Vector3 Eye = Camera.CameraPosition3D;
            Vector3 Look = FlatLook(Camera);
            float Near;
            float Far;
            float Spread;
            ViewBand(Camera, out Near, out Far, out Spread);
            float Span = Math.Max(Far - Near, 1f);
            float Sample = Near + Span * 0.55f;
            Outlook Sky = Forecast.Look(World, Eye.X + Look.X * Sample, Eye.Z + Look.Z * Sample);
            float CloudStrength;
            if (Forecast.Cloudy(Sky.Period))
            {
                CloudStrength = 1f;
            }
            else
 if (Forecast.Cloudy(Sky.Dying))
                {
                    CloudStrength = Sky.Strength;
                }
                else
                {
                    CloudStrength = 0f;
                }
            float FogStrength;
            if (Forecast.Foggy(Sky.Period, false))
            {
                FogStrength = 1f;
            }
            else
 if (Forecast.Foggy(Sky.Dying, false))
                {
                    FogStrength = Sky.Strength;
                }
                else
                {
                    FogStrength = 0f;
                }
            if (CloudStrength <= 0f && FogStrength <= 0f)
            {
                return;
            }

            Color Cloud = new Color(170, 175, 185) * (0.22f * CloudStrength);
            if (Show > 0.05d && CloudStrength > 0f)
            {
                Cloud = new Color(245, 245, 255) * ((0.34f + (Bright - 1f) * 0.2f) * CloudStrength);
            }

            Color Fog = new Color(190, 195, 200) * (0.14f * FogStrength);
            for (int B = 0; B < 3; B++)
            {
                float Along = Near + Span * (0.48f + B * 0.18f);
                if (Along > Far)
                {
                    continue;
                }

                float Half = Math.Min(Math.Abs(Along) * Spread * 0.45f, Span * 0.18f);
                float WorldX = Eye.X + Look.X * Along;
                float WorldZ = Eye.Z + Look.Z * Along;
                float X = WorldX - (float)WorldAnchor.X;
                float Z = WorldZ - (float)WorldAnchor.Z;
                if (CloudStrength > 0f)
                {
                    Horizontal(Vertices, X, Z, 220f, Half, Cloud);
                }

                if (FogStrength > 0f)
                {
                    Horizontal(Vertices, X, Z, Surface(WorldX, WorldZ) + 36f + B * 16f, Half, Fog);
                }
            }
        }

        static void PaintRipples(CustomSpriteBatch Batch, GraphicsDevice Device)
        {
            if (RippleBroken || RippleEffect == null || RippleTexture == null || Device == null)
            {
                return;
            }

            bool Begun = false;
            try
            {
                if (RippleTarget == null || RippleTarget.IsDisposed || RippleTarget.GraphicsDevice != Device)
                {
                    RippleTarget = new RenderTarget2D(Device, 256, 256, false, SurfaceFormat.Color, DepthFormat.None);
                }

                Matrix Projection = Matrix.CreateOrthographicOffCenter(0, 256, 256, 0, 0, -1);
                if (Device.UseHalfPixelOffset)
                {
                    Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0f) * Projection;
                }

                RippleEffect.Parameters["View"].SetValue(Matrix.Identity);
                RippleEffect.Parameters["Projection"].SetValue(Projection);
                RippleEffect.Parameters["World"].SetValue(Matrix.Identity);
                RippleEffect.Parameters["RippleTexture"].SetValue(RippleTexture);
                RippleEffect.Parameters["Time"].SetValue((float)RippleTime);
                RippleEffect.Parameters["TextureSize"].SetValue(256f);
                EffectParameter Intensity = RippleEffect.Parameters["RainIntensity"];
                if (Intensity != null)
                {
                    float Amount = Climate.Now.Rain;
                    if (Amount < 0.15f)
                    {
                        Amount = 0.15f;
                    }

                    Intensity.SetValue(Amount);
                }
                Device.SetRenderTarget(RippleTarget);
                Device.Clear(Color.Transparent);
                Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, RippleEffect);
                Begun = true;
                Batch.Draw(RippleTexture, new Rectangle(0, 0, 256, 256), Color.White);
                Batch.End();
                Begun = false;
                Device.SetRenderTarget(null);
            }
            catch (Exception)
            {
                if (Begun)
                {
                    try
                    {
                        Batch.End();
                    }
                    catch (Exception)
                    {
                    }
                }

                try
                {
                    Device.SetRenderTarget(null);
                }
                catch (Exception)
                {
                }

                RippleBroken = true;
                RippleTarget = null;
            }
        }

        public static void Warm(NavMapGameManager World)
        {
            Ensure(World);
        }

        static void Ensure(NavMapGameManager World)
        {
            if (AssetsTried || World == null || World.Content == null)
            {
                return;
            }

            AssetsTried = true;
            try
            {
                RippleTexture = World.Content.Load<Texture2D>("3D/Textures/RippleNormal");
                RippleEffect = World.Content.Load<Effect>("Shaders/Ripple");
            }
            catch (Exception)
            {
                RippleTexture = null;
                RippleEffect = null;
            }

            try
            {
                StencilEffect = World.Content.Load<Effect>("Shaders/Stencil Ripple");
            }
            catch (Exception)
            {
                try
                {
                    StencilEffect = GameScreen.ContentFallback.Load<Effect>("Shaders/Stencil Ripple");
                }
                catch (Exception)
                {
                    StencilEffect = null;
                }
            }

            try
            {
                RainLine = World.Content.Load<Texture2D>("Rain Line");
            }
            catch (Exception)
            {
                try
                {
                    RainLine = GameScreen.ContentFallback.Load<Texture2D>("Rain Line");
                }
                catch (Exception)
                {
                    RainLine = null;
                }
            }

            try
            {
                Droplets = World.Content.Load<Texture2D>("3D/Textures/Glass Droplets");
            }
            catch (Exception)
            {
                Droplets = null;
            }

            if (GameScreen.GraphicsDevice == null)
            {
                return;
            }

            try
            {
                Bolt = new LightningBolt();
                Bolt.Init(World.Content, GameScreen.GraphicsDevice, LightningDescriptor.LightningTree(Bolt));
                Bolt.Descriptor.BaseWidth = 0.55f;
                Bolt.Descriptor.JitterForwardDeviation = new ProjectEternity.Core.LightningSystem.Range(-3.5f, 3.5f);
                Bolt.Descriptor.JitterLeftDeviation = new ProjectEternity.Core.LightningSystem.Range(-3.5f, 3.5f);
                Bolt.Descriptor.JitterDeviationRadius = 2f;
                Bolt.Descriptor.IsGlowEnabled = false;
            }
            catch (Exception)
            {
                Bolt = null;
            }

            if (GameScreen.FMODSystem == null)
            {
                return;
            }

            try
            {
                Thunder = new FMODSound[3];
                Thunder[0] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 1.wav");
                Thunder[1] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 2.wav");
                Thunder[2] = new FMODSound(GameScreen.FMODSystem, "Content/SFX/Weather/Rain/Thunder 3.wav");
            }
            catch (Exception)
            {
                Thunder = null;
            }
        }

    }
}
