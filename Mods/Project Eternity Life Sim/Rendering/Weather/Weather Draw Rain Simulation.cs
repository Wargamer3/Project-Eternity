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

        static VertexPositionColorTexture[] RunoffVerts;
        static void ViewGround(Camera3D Camera, Rectangle Area, Vector3 Eye, float Height, out Vector3 BottomLeft, out Vector3 BottomRight, out Vector3 TopRight, out Vector3 TopLeft)
        {
            float Aspect;
            if (Area.Height > 0)
            {
                Aspect = Area.Width / (float)Area.Height;
            }
            else
            {
                Aspect = 1f;
            }
            float HalfV = (float)Math.Tan(Camera.FieldOfView * 0.5f) * 1.55f;
            float HalfH = HalfV * Aspect;
            Matrix Inv = Matrix.Invert(Camera.View);
            Vector3 Hit(float NdcX, float NdcY)
            {
                Vector3 Dir = Vector3.TransformNormal(new Vector3(NdcX * HalfH, NdcY * HalfV, -1f), Inv);
                if (Dir.LengthSquared() < 0.0001f)
                {
                    Dir = new Vector3(0f, -1f, 0f);
                }

                Dir.Normalize();
                if (Dir.Y < -0.08f)
                {
                    float T = (Height - Eye.Y) / Dir.Y;
                    if (T < 1f)
                    {
                        T = 1f;
                    }

                    return Eye + Dir * T;
                }

                Vector3 Flat = Dir;
                Flat.Y = 0f;
                if (Flat.LengthSquared() < 0.0001f)
                {
                    Flat = new Vector3(0f, 0f, -1f);
                }

                Flat.Normalize();
                Vector3 Far = Eye + Flat * 900f;
                Far.Y = Height;
                return Far;
            }

            BottomLeft = Hit(-1f, -1f);
            BottomRight = Hit(1f, -1f);
            TopRight = Hit(1f, 1f);
            TopLeft = Hit(-1f, 1f);
        }

        static void ViewBand(Camera3D Camera, out float Near, out float Far, out float Spread)
        {
            Vector3 Eye = Camera.CameraPosition3D;
            Vector3 Target = Camera.LookAtTarget;
            float Height = Math.Max(Eye.Y - Target.Y, 8f);
            float Flat = new Vector2(Target.X - Eye.X, Target.Z - Eye.Z).Length();
            if (Flat < 1f)
            {
                Flat = Height;
            }

            float Pitch = (float)Math.Atan2(Height, Flat);
            const float HalfVertical = 0.3926991f;
            float Down = Math.Min(Pitch + HalfVertical, 1.4f);
            float Up = Math.Max(Pitch - HalfVertical, 0.12f);
            Near = Math.Max(4f, Height / (float)Math.Tan(Down) * 0.75f);
            Far = Height / (float)Math.Tan(Up) * 1.2f;
            Spread = (float)(Math.Tan(HalfVertical) * 1.7f);
        }

        static float BandHalf(float Along, float Spread)
        {
            return Math.Abs(Along) * Spread + RainMargin;
        }

        static bool InBand(Vector3 Eye, Vector3 Look, Vector3 Right, Vector3 Position, float Near, float Far, float Spread)
        {
            Vector3 Offset = Position - Eye;
            Offset.Y = 0f;
            float Along = Vector3.Dot(Offset, Look);
            float Lateral = Vector3.Dot(Offset, Right);
            return Along >= Near - RainMargin && Along <= Far + RainMargin && Math.Abs(Lateral) <= BandHalf(Along, Spread);
        }

        static bool Place(NavMapGameManager World, Vector3 Eye, Vector3 Look, Vector3 Right, float Near, float Far, float Spread, out Drop Made)
        {
            Made = new Drop();
            float Unit = (float)Rng.NextDouble();
            float Span = Math.Max(Far - Near + RainMargin * 2f, 1f);
            float Along = (Near - RainMargin) + Unit * Span;
            float Lateral = ((float)Rng.NextDouble() * 2f - 1f) * BandHalf(Along, Spread);
            float X = Eye.X + Look.X * Along + Right.X * Lateral;
            float Z = Eye.Z + Look.Z * Along + Right.Z * Lateral;
            if (RainAt(World.Clock, World.RootMapContainer, X, Z) <= 0f)
            {
                return false;
            }

            // Over a roof the drop falls onto the roof.
            float Floor = GroundAt(X, Z);
            float Cover;
            bool Splashes;
            if (GetLanding(X, Z, out Cover, out Splashes) && Cover > Floor)
            {
                Floor = Cover;
            }

            float Top = Math.Max(Eye.Y, Floor) + 48f;
            Outlook Sky = Forecast.Look(World, X, Z);
            TimePeriod Falling;
            if (Forecast.Falls(Sky.Period, false))
            {
                Falling = Sky.Period;
            }
            else
            {
                Falling = Sky.Dying;
            }
            Made.Position = new Vector3(X, Floor + 1f + (float)Rng.NextDouble() * Math.Max(Top - Floor, 8f), Z);
            // A crown over the place catches its share of the rain somewhere inside it.
            float CrownBase;
            float CrownTop;
            float Open = ForestScatter.Shade(X, Z, out CrownBase, out CrownTop);
            Made.Caught = ForestScatter.NoCrown;
            if (Rng.NextDouble() > Open)
            {
                Made.Caught = MathHelper.Lerp(CrownBase, CrownTop, (float)Rng.NextDouble());
                if (Made.Position.Y <= Made.Caught)
                {
                    return false;
                }
            }

            float Fast;
            if (Falling != null && Falling.Rain < 0.6f)
            {
                Fast = 120f;
            }
            else
            {
                Fast = 190f;
            }
            Made.Speed = Fast * (0.9f + (float)Rng.NextDouble() * 0.25f);
            Made.Drift = DriftOf(Made.Speed);
            Made.Live = true;
            return true;
        }

        static void Shed(NavMapGameManager World, float Step)
        {
            if (Step < 0f)
            {
                Step = 0f;
            }

            for (int D = 0; D < Drips.Count; D++)
            {
                Drop Drop = Drips[D];
                if (!Drop.Live)
                {
                    continue;
                }

                Drop.Position.X += Drop.Drift.X * Step;
                Drop.Position.Y -= Drop.Speed * Step;
                Drop.Position.Z += Drop.Drift.Y * Step;
                if (Drop.Position.Y < GroundAt(Drop.Position.X, Drop.Position.Z))
                {
                    Drop.Live = false;
                }

                Drips[D] = Drop;
            }

            int People = WetOutOfRain(World);
            int Want = 0;
            for (int W = 0; W < People; W++)
            {
                Want += DripBudget(WetPeople[W]);
            }

            if (Want > DripCap)
            {
                Want = DripCap;
            }

            if (Want <= 0 || People <= 0)
            {
                return;
            }

            int Live = 0;
            for (int D = 0; D < Drips.Count; D++)
            {
                if (Drips[D].Live)
                {
                    Live++;
                }
            }

            int Next = 0;
            for (int D = 0; D < Drips.Count && Live < Want; D++)
            {
                if (Drips[D].Live)
                {
                    continue;
                }

                Drop Made;
                if (!DripFrom(WetPeople[Next % People], out Made))
                {
                    Next++;
                    continue;
                }

                Drips[D] = Made;
                Live++;
                Next++;
            }

            while (Drips.Count < Want && Live < Want)
            {
                Drop Made;
                if (!DripFrom(WetPeople[Next % People], out Made))
                {
                    break;
                }

                Drips.Add(Made);
                Live++;
                Next++;
            }
        }

        static int WetOutOfRain(NavMapGameManager World)
        {
            int Count = 0;
            IList<MapInfo> ListMaps;
            if (World == null)
            {
                ListMaps = null;
            }
            else
            {
                ListMaps = World.UpdatedMaps;
            }
            if (ListMaps == null)
            {
                return 0;
            }

            for (int M = 0; M < ListMaps.Count && Count < WetPeople.Length; M++)
            {
                MapInfo Info = ListMaps[M];
                if (Info == null || Info.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Info.People.Count && Count < WetPeople.Length; P++)
                {
                    PlayerCharacter Who = Info.People[P];
                    if (Who == null || Who.Movement.WasInWater || Who.Movement.DungeonPose || Who.Movement.WetAmount <= 0.08f)
                    {
                        continue;
                    }

                    if (Who.Life != null && Who.Life.Away != null && Who.Life.Away.Busy)
                    {
                        continue;
                    }

                    if (Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo != Info)
                    {
                        continue;
                    }

                    Vector3 Shift = ChunkOrigin.Shift(Info);
                    float X = Who.Position.X + Shift.X;
                    float Z = Who.Position.Y + Shift.Z;
                    bool Covered = UnderRoof(X, Z);
                    if (RainAt(World.Clock, World.RootMapContainer, X, Z) > 0.05f && !Covered)
                    {
                        continue;
                    }

                    WetPeople[Count] = Who;
                    Count++;
                }
            }

            return Count;
        }

        static int DripBudget(PlayerCharacter Who)
        {
            int Count = 3 + (int)(Who.Movement.WetAmount * 11f);
            if (Count > 14)
            {
                Count = 14;
            }

            return Count;
        }

        static bool DripFrom(PlayerCharacter Who, out Drop Made)
        {
            Made = new Drop();
            if (Who == null || Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null)
            {
                return false;
            }

            Vector3 Shift = ChunkOrigin.Shift(Who.SharedMapContex.CurrentMapInfo);
            Vector3 Feet = ChunkOrigin.ModelWorld(Who.Position, Shift);
            float Tall;
            if (Who.Animation.BodyScale > 2f)
            {
                Tall = Who.Animation.BodyScale * 1.55f;
            }
            else
            {
                Tall = WaterPlace.CharacterHeight;
            }
            float Crown;
            if (Who.Movement.WetLine > 2f)
            {
                Crown = Math.Min(Who.Movement.WetLine + Tall * 0.05f, Tall * 0.95f);
            }
            else
            {
                Crown = Tall * 0.92f;
            }
            float Low = Crown * 0.62f;
            if (Crown - Low < 3f)
            {
                Low = Math.Max(0f, Crown - 3f);
            }

            float Rise = Low + (float)Rng.NextDouble() * Math.Max(Crown - Low, 1f);
            float Radius = Math.Max(2.5f, Tall * 0.07f);
            float Angle = (float)(Rng.NextDouble() * Math.PI * 2d);
            float Radial = (float)Rng.NextDouble() * Radius;
            Made.Position = new Vector3(Feet.X + (float)Math.Cos(Angle) * Radial, Feet.Y + Rise, Feet.Z + (float)Math.Sin(Angle) * Radial);
            Made.Speed = 48f + (float)Rng.NextDouble() * 36f;
            Made.Drift = new Vector2(((float)Rng.NextDouble() - 0.5f) * 8f, ((float)Rng.NextDouble() - 0.5f) * 8f);
            if (!UnderRoof(Feet.X, Feet.Z))
            {
                Made.Drift += Climate.Now.Wind * 0.2f;
            }

            Made.Live = true;
            Made.Drip = true;
            return true;
        }

        static int WantedDrops(float Rain)
        {
            if (Rain <= 0.05f)
            {
                return 0;
            }

            int Count = (int)(DropCap * MathHelper.Clamp(Rain, 0f, 1f));
            if (Count < 80)
            {
                Count = 80;
            }

            return Count;
        }

        static Vector2 DriftOf(float Speed)
        {
            Vector2 Gust = Climate.Now.Wind;
            if (Gust.LengthSquared() < 0.01f || Speed < 1f)
            {
                return Vector2.Zero;
            }

            Gust.Normalize();
            float Lean = MathHelper.Clamp(0.12f + Climate.Now.Strength * 0.035f, 0.12f, 0.55f);
            return Gust * Speed * Lean;
        }

        static bool PickStrike(NavMapGameManager World, Vector3 Eye, out Vector3 End, out float Dist)
        {
            End = Eye;
            Dist = 0f;
            if (World == null)
            {
                return false;
            }

            for (int N = 0; N < 8; N++)
            {
                float Angle = (float)(Rng.NextDouble() * Math.PI * 2d);
                float Distance = 160f + (float)Rng.NextDouble() * 520f;
                float X = Eye.X + (float)Math.Cos(Angle) * Distance;
                float Z = Eye.Z + (float)Math.Sin(Angle) * Distance;
                if (!StrikeAllowed(World.Clock, World.RootMapContainer, X, Z) || UnderRoof(X, Z))
                {
                    continue;
                }

                End = new Vector3(X, GroundAt(X, Z), Z);
                Dist = Distance;
                return true;
            }

            return false;
        }

        static Vector3 FlatLook(Camera3D Camera)
        {
            if (Camera == null)
            {
                return new Vector3(0f, 0f, 1f);
            }

            Vector3 Look = Camera.LookAtTarget - Camera.CameraPosition3D;
            Look.Y = 0f;
            if (Look.LengthSquared() < 0.0001f)
            {
                return new Vector3(0f, 0f, 1f);
            }

            Look.Normalize();
            return Look;
        }

        static void PlayThunder(float Volume)
        {
            if (Thunder == null)
            {
                return;
            }

            int Choice = Rng.Next(Thunder.Length);
            if (Thunder[Choice] == null)
            {
                return;
            }

            try
            {
                Thunder[Choice].Play(Volume);
            }
            catch (Exception)
            {
            }
        }

        static bool RunoffLive()
        {
            for (int R = 0; R < Runoff.Count; R++)
            {
                if (Runoff[R].Live)
                {
                    return true;
                }
            }

            return false;
        }

        static void Pour(NavMapGameManager World, Camera3D Camera, float Step)
        {
            if (Step < 0f)
            {
                Step = 0f;
            }

            for (int R = 0; R < Runoff.Count; R++)
            {
                Drop Drop = Runoff[R];
                if (!Drop.Live)
                {
                    continue;
                }

                float Before = Drop.Position.Y;
                Drop.Position.X += Drop.Drift.X * Step;
                Drop.Position.Y -= Drop.Speed * Step;
                Drop.Position.Z += Drop.Drift.Y * Step;
                float Ground = GroundAt(Drop.Position.X, Drop.Position.Z);
                float Cover;
                bool Splashes;
                if (GetLanding(Drop.Position.X, Drop.Position.Z, out Cover, out Splashes) && Drop.Position.Y < Cover && Before >= Cover)
                {
                    if (Splashes)
                    {
                        Splash(Drop.Position.X, Cover, Drop.Position.Z);
                    }

                    Drop.Live = false;
                }
                else if (Drop.Position.Y <= Ground)
                {
                    Splash(Drop.Position.X, Ground, Drop.Position.Z);
                    Drop.Live = false;
                }

                Runoff[R] = Drop;
            }

            if (Camera == null || Droplets == null)
            {
                return;
            }

            float Rain = CameraRain(World, Camera);
            if (Rain <= 0.05f)
            {
                return;
            }
            int Want = (int)(28f * MathHelper.Clamp(Rain, 0f, 1f));
            if (Want < 10)
            {
                Want = 10;
            }

            if (Want > RunoffCap)
            {
                Want = RunoffCap;
            }

            int Live = 0;
            for (int R = 0; R < Runoff.Count; R++)
            {
                if (Runoff[R].Live)
                {
                    Live++;
                }
            }

            if (Live >= Want)
            {
                return;
            }

            // Around what the camera follows, not the camera itself, which stays well back from the player.
            Vector3 Focus = Camera.LookAtTarget;
            IList<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return;
            }

            int Added = 0;
            List<Structure> ListNearby = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            for (int M = 0; M < ListMaps.Count && Live < Want && Added < 12; M++)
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
                    Vector3 Shift = ChunkOrigin.Shift(Chunk) + new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    foreach (BuildingItem RoofPiece in ActiveGroup.Buildings)
                    {
                        if (Live >= Want || Added >= 12)
                        {
                            break;
                        }

                        if (!IsCover(RoofPiece, 0))
                        {
                            continue;
                        }

                        float LocalX = RoofPiece.Position.X + ActiveGroup.Shift.X;
                        float LocalZ = RoofPiece.Position.Y + ActiveGroup.Shift.Y;
                        if (LocalX < 0f || LocalZ < 0f || LocalX >= Chunk.MapMapContainer.SpanX || LocalZ >= Chunk.MapMapContainer.SpanY)
                        {
                            continue;
                        }

                        float MidX = RoofPiece.Position.X + Shift.X;
                        float MidZ = RoofPiece.Position.Y + Shift.Z;
                        if (Vector2.DistanceSquared(new Vector2(MidX, MidZ), new Vector2(Focus.X, Focus.Z)) > 90f * 90f)
                        {
                            continue;
                        }

                        Drop Made;
                        if (!EaveDrop(RoofPiece, Shift, out Made))
                        {
                            continue;
                        }

                        if (Vector3.DistanceSquared(Made.Position, Focus) > 80f * 80f || RainAt(World.Clock, World.RootMapContainer, Made.Position.X, Made.Position.Z) <= 0f)
                        {
                            continue;
                        }

                        ParkRunoff(Made);
                        Live++;
                        Added++;
                    }
                }
            }
        }

        // A drop running off an edge of the piece's top: nothing higher covers the edge, and no cover goes on past it at the same height.
        static bool EaveDrop(BuildingItem Box, Vector3 Shift, out Drop Made)
        {
            Made = new Drop();
            float Cose = (float)Math.Cos(Box.Angle);
            float Sine = (float)Math.Sin(Box.Angle);
            Vector2 Across = new Vector2(-Sine, Cose);
            Vector2 Along = new Vector2(Cose, Sine);
            float HalfW = Box.Width * 0.5f;
            float HalfL = Box.Length * 0.5f;
            int Side = Rng.Next(4);
            Vector2 Out;
            if (Side < 2)
            {
                float OutAdjustment;

                if (Side == 0)
                {
                    OutAdjustment = 1f;
                }
                else
                {
                    OutAdjustment = -1f;
                }

                Out = Across * (OutAdjustment);
            }
            else
            {
                float OutAdjustment2;

                if (Side == 2)
                {
                    OutAdjustment2 = 1f;
                }
                else
                {
                    OutAdjustment2 = -1f;
                }

                Out = Along * (OutAdjustment2);
            }
            float Span;
            if (Side < 2)
            {
                Span = HalfW;
            }
            else
            {
                Span = HalfL;
            }
            float Lip;
            if (Side < 2)
            {
                Lip = HalfL;
            }
            else
            {
                Lip = HalfW;
            }
            float Slide = ((float)Rng.NextDouble() * 2f - 1f) * Span;
            Vector2 Tangent = new Vector2(-Out.Y, Out.X);
            Vector2 Edge = new Vector2(Box.Position.X, Box.Position.Y) + Out * Math.Max(Lip - 0.6f, 0f) + Tangent * Slide;
            float EdgeTop;
            if (!GetPieceTop(Box, Edge.X, Edge.Y, out EdgeTop))
            {
                return false;
            }

            float Highest;
            if (GetCoverTop(Edge.X + Shift.X, Edge.Y + Shift.Z, out Highest) && Highest > EdgeTop + 0.5f)
            {
                return false;
            }

            Vector2 Beyond = Edge + Out * 3.6f;
            float Past;
            if (GetCoverTop(Beyond.X + Shift.X, Beyond.Y + Shift.Z, out Past) && Past > EdgeTop - 6f)
            {
                return false;
            }

            // A roof's box tops out at the ridge. The roof map gives its real edge, and past the map its eaves lie at the bottom of the box.
            float DripHeight = EdgeTop - 0.2f;
            if (Box.Kind == BuildingKind.Roof)
            {
                float MappedTop;
                if (PrecipitationShelter.GetRoofTop(Edge.X + Shift.X, Edge.Y + Shift.Z, out MappedTop) && MappedTop > NoCover)
                {
                    DripHeight = MappedTop - 0.2f;
                }
                else
                {
                    DripHeight = Box.Position.Z;
                }
            }

            Vector2 Local = Edge + Out;
            Made.Position = new Vector3(Local.X + Shift.X, DripHeight, Local.Y + Shift.Z);
            Made.Speed = 36f + (float)Rng.NextDouble() * 28f;
            Made.Drift = Climate.Now.Wind * 0.08f;
            Made.Live = true;
            Made.Drip = true;
            return true;
        }

        static void ParkRunoff(Drop Made)
        {
            for (int R = 0; R < Runoff.Count; R++)
            {
                if (!Runoff[R].Live)
                {
                    Runoff[R] = Made;
                    return;
                }
            }

            if (Runoff.Count < RunoffCap)
            {
                Runoff.Add(Made);
            }
        }

        static void DrawPour(GraphicsDevice Device, Camera3D Camera, Matrix Projection, NavMapGameManager World, BasicEffect Effect)
        {
            if (Droplets == null || Effect == null)
            {
                return;
            }

            Effect.Texture = Droplets;
            Device.BlendState = BlendState.Additive;
            Device.SamplerStates[0] = SamplerState.LinearWrap;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            VertexPositionColorTexture[] ArraySheet = WallSheets(World, Camera);
            if (ArraySheet != null && ArraySheet.Length >= 3)
            {
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, ArraySheet, 0, ArraySheet.Length / 3);
                }
            }

            int Count = RunoffQuads(Camera);
            if (Count >= 3)
            {
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawUserPrimitives(PrimitiveType.TriangleList, RunoffVerts, 0, Count / 3);
                }
            }
        }

        static int RunoffQuads(Camera3D Camera)
        {
            if (RunoffVerts == null || RunoffVerts.Length < RunoffCap * 6)
            {
                RunoffVerts = new VertexPositionColorTexture[RunoffCap * 6];
            }

            Vector3 Eye = WorldAnchor.Render(Camera.CameraPosition3D);
            int Count = 0;
            float Scroll = (float)RippleTime * 0.55f;
            for (int R = 0; R < Runoff.Count; R++)
            {
                Drop Drop = Runoff[R];
                if (!Drop.Live || Count + 6 > RunoffVerts.Length)
                {
                    continue;
                }

                Vector3 Center = WorldAnchor.Render(Drop.Position);
                Vector3 ToEye = Eye - Center;
                ToEye.Y = 0f;
                if (ToEye.LengthSquared() < 0.0001f)
                {
                    ToEye = new Vector3(1f, 0f, 0f);
                }

                ToEye.Normalize();
                Vector3 Side = Vector3.Cross(Vector3.Up, ToEye) * 0.16f;
                Vector3 Up = Vector3.Up * 1.6f;
                float Column = (Math.Abs(R * 17 + (int)Center.X) % 10) / 10f;
                float V = Scroll + Center.Y * 0.04f;
                Color Ink = Color.FromNonPremultiplied(210, 225, 235, 150);
                Vector3 Top = Center + Up;
                Vector3 Bottom = Center - Up;
                RunoffVerts[Count++] = new VertexPositionColorTexture(Top - Side, Ink, new Vector2(Column, V));
                RunoffVerts[Count++] = new VertexPositionColorTexture(Top + Side, Ink, new Vector2(Column + 0.08f, V));
                RunoffVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Ink, new Vector2(Column + 0.08f, V + 0.45f));
                RunoffVerts[Count++] = new VertexPositionColorTexture(Top - Side, Ink, new Vector2(Column, V));
                RunoffVerts[Count++] = new VertexPositionColorTexture(Bottom + Side, Ink, new Vector2(Column + 0.08f, V + 0.45f));
                RunoffVerts[Count++] = new VertexPositionColorTexture(Bottom - Side, Ink, new Vector2(Column, V + 0.45f));
            }

            return Count;
        }

        static VertexPositionColorTexture[] WallSheets(NavMapGameManager World, Camera3D Camera)
        {
            if (World == null || Camera == null || CameraRain(World, Camera) <= 0.05f)
            {
                return null;
            }

            IList<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return null;
            }

            List<VertexPositionColorTexture> ListVertices = new List<VertexPositionColorTexture>();
            // Around what the camera follows, not the camera itself, which stays well back from the player.
            Vector3 Focus = Camera.LookAtTarget;
            float Scroll = (float)RippleTime * 0.22f;
            int Faces = 0;
            List<Structure> ListNearby = new List<Structure>();
            List<PieceGroup> ListGroups = new List<PieceGroup>();
            for (int M = 0; M < ListMaps.Count && Faces < 28; M++)
            {
                MapInfo Chunk = ListMaps[M];
                if (Chunk == null)
                {
                    continue;
                }

                ListGroups.Clear();
                StructureWorld.Near(Chunk, 0f, ListNearby, ListGroups);
                foreach (PieceGroup ActiveGroup in ListGroups)
                {
                    Vector3 Shift = ChunkOrigin.Near(Chunk) + new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    Vector3 WorldShift = ChunkOrigin.Shift(Chunk) + new Vector3(ActiveGroup.Shift.X, 0f, ActiveGroup.Shift.Y);
                    foreach (BuildingItem WallPiece in ActiveGroup.Buildings)
                    {
                        if (Faces >= 28)
                        {
                            break;
                        }

                        if (WallPiece == null || (WallPiece.Kind != BuildingKind.Wall && WallPiece.Kind != BuildingKind.Window) || WallPiece.Width < 2f || WallPiece.Height < 4f)
                        {
                            continue;
                        }

                        float LocalX = WallPiece.Position.X + ActiveGroup.Shift.X;
                        float LocalZ = WallPiece.Position.Y + ActiveGroup.Shift.Y;
                        if (Chunk.MapMapContainer != null && (LocalX < 0f || LocalZ < 0f || LocalX >= Chunk.MapMapContainer.SpanX || LocalZ >= Chunk.MapMapContainer.SpanY))
                        {
                            continue;
                        }

                        float Cose = (float)Math.Cos(WallPiece.Angle);
                        float Sine = (float)Math.Sin(WallPiece.Angle);
                        Vector3 Along = new Vector3(Cose, 0f, Sine);
                        Vector3 Normal = new Vector3(-Sine, 0f, Cose);
                        Vector3 Mid = new Vector3(WallPiece.Position.X + WorldShift.X, WallPiece.Position.Z + WallPiece.Height * 0.5f, WallPiece.Position.Y + WorldShift.Z);
                        if (Vector2.DistanceSquared(new Vector2(Mid.X, Mid.Z), new Vector2(Focus.X, Focus.Z)) > 120f * 120f)
                        {
                            continue;
                        }

                        // A side is out in the rain when nothing covers it above the wall's middle. The place asked lies past the
                        // overhang of a roof, so the eaves alone do not keep a face dry.
                        float Reach = WallPiece.Length * 0.5f + 40f;
                        bool Plus = !CoveredAbove(Mid.X + Normal.X * Reach, Mid.Z + Normal.Z * Reach, Mid.Y);
                        bool Minus = !CoveredAbove(Mid.X - Normal.X * Reach, Mid.Z - Normal.Z * Reach, Mid.Y);
                        if (!Plus && !Minus)
                        {
                            continue;
                        }

                        float Out = WallPiece.Length * 0.5f + 0.25f;
                        Vector3 Drawn = new Vector3(WallPiece.Position.X + Shift.X, Mid.Y, WallPiece.Position.Y + Shift.Z);
                        if (Plus)
                        {
                            WallFace(ListVertices, Drawn + Normal * Out, Along, WallPiece.Width, WallPiece.Height, Scroll, WallPiece.Kind == BuildingKind.Window);
                            Faces++;
                        }

                        if (Minus && Faces < 28)
                        {
                            WallFace(ListVertices, Drawn - Normal * Out, Along, WallPiece.Width, WallPiece.Height, Scroll, WallPiece.Kind == BuildingKind.Window);
                            Faces++;
                        }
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

        static void WallFace(List<VertexPositionColorTexture> Vertices, Vector3 Center, Vector3 Along, float Width, float Height, float Scroll, bool Window)
        {
            Vector3 Side = Along * (Width * 0.5f);
            Vector3 Up = Vector3.Up * (Height * 0.5f);
            float Tile = Math.Max(Width / 36f, 0.35f);
            float Rise = Height / 48f;
            int Alpha;
            if (Window)
            {
                Alpha = 170;
            }
            else
            {
                Alpha = 110;
            }
            Color Ink = Color.FromNonPremultiplied(200, 220, 230, Alpha);
            Vector3 A = Center - Side + Up;
            Vector3 B = Center + Side + Up;
            Vector3 C = Center + Side - Up;
            Vector3 D = Center - Side - Up;
            Vertices.Add(new VertexPositionColorTexture(A, Ink, new Vector2(0f, Scroll)));
            Vertices.Add(new VertexPositionColorTexture(B, Ink, new Vector2(Tile, Scroll)));
            Vertices.Add(new VertexPositionColorTexture(C, Ink, new Vector2(Tile, Rise + Scroll)));
            Vertices.Add(new VertexPositionColorTexture(A, Ink, new Vector2(0f, Scroll)));
            Vertices.Add(new VertexPositionColorTexture(C, Ink, new Vector2(Tile, Rise + Scroll)));
            Vertices.Add(new VertexPositionColorTexture(D, Ink, new Vector2(0f, Rise + Scroll)));
        }

    }
}
