using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct PieceSight
    {
        public Matrix View;
        public Matrix Projection;
        public Vector3 Eye;
        public Vector3 Forward;
        public Vector2 Look;
        public Vector3 Focus;
        public bool HasFocus;
        public int ShownFloor;
        public bool HideAbove;
    }

    public static partial class PlacedBoxDraw
    {
        static BasicEffect Effect;
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static GraphicsDevice Device;
        static float Soak;

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Vector3.Zero);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Shift, null);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift, HeightField Ground)
        {
            All(GraphicsDevice, Furniture, Buildings, View, Projection, ShownFloor, HideAbove, Shift, Ground, Vector3.Zero, false);
        }

        public static void All(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Matrix View, Matrix Projection, int ShownFloor, bool HideAbove,
            Vector3 Shift, HeightField Ground, Vector3 Focus, bool HasFocus)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            if ((Furniture == null || Furniture.Count == 0) && (Buildings == null || Buildings.Count == 0))
            {
                return;
            }

            PieceSight Sight = SightOf(View, Projection, ShownFloor, HideAbove, Focus, HasFocus);
            AimPaths(Buildings);
            Pieces(GraphicsDevice, Furniture, Buildings, Shift, Ground, Sight);
        }

        public static PieceSight SightOf(Matrix View, Matrix Projection, int ShownFloor, bool HideAbove, Vector3 Focus, bool HasFocus)
        {
            PieceSight Sight = new PieceSight();
            Matrix Inverse = Matrix.Invert(View);
            Sight.View = View;
            Sight.Projection = Projection;
            Sight.Eye = Inverse.Translation;
            Sight.Forward = Inverse.Forward;
            Sight.Look = new Vector2(Sight.Forward.X, Sight.Forward.Z);
            if (Sight.Look.LengthSquared() > 0.0001f)
            {
                Sight.Look.Normalize();
            }

            Sight.ShownFloor = ShownFloor;
            Sight.HideAbove = HideAbove;
            Sight.Focus = Focus;
            Sight.HasFocus = HasFocus;
            return Sight;
        }

        /// <summary>
        /// Draws one list of pieces local to Shift. Path pieces are aimed by AimPaths, which needs every path of their chunk.
        /// </summary>
        public static void Pieces(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Shift, HeightField Ground, in PieceSight Sight)
        {
            Pieces(GraphicsDevice, Furniture, Buildings, Shift, Ground, null, Sight);
        }

        public static void Pieces(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings, Vector3 Shift, HeightField Ground, Structure Owner, in PieceSight Sight)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            if (Furniture != null)
            {
                foreach (FurnitureItem ActiveFurniture in Furniture)
                {
                    if (ActiveFurniture.Brushes != null && ActiveFurniture.Brushes.Count > 0)
                    {
                        PropBrushMesh.Draw(GraphicsDevice, ActiveFurniture, Sight.View, Sight.Projection, Shift);
                        continue;
                    }

                    Sit(ActiveFurniture, Ground, Owner);
                    DrawPiece(ActiveFurniture.Body, ActiveFurniture.Swatch, Tint(ActiveFurniture), false, false, ActiveFurniture.Model, ActiveFurniture.ModelMeters, ActiveFurniture.ModelShift, Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus,
                        Sight.HasFocus, Sight.View, Sight.Projection);
                }
            }

            if (Buildings == null)
            {
                return;
            }

            foreach (BuildingItem ActiveBuilding in Buildings)
            {
                bool Shell = ActiveBuilding.Kind == BuildingKind.Wall || ActiveBuilding.Kind == BuildingKind.Door || ActiveBuilding.Kind == BuildingKind.Window;
                bool Opening = ActiveBuilding.Kind == BuildingKind.Door || ActiveBuilding.Kind == BuildingKind.Window;
                if (!Shell && HidesHouse(ActiveBuilding, Shift, Sight.Eye, Sight.Forward, Sight.Focus, Sight.HasFocus))
                {
                    continue;
                }

                DrawPiece(ActiveBuilding.Body, ActiveBuilding.Swatch, Tint(ActiveBuilding), Shell, Opening, ActiveBuilding.Model, ActiveBuilding.ModelMeters, ActiveBuilding.ModelShift, Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus, Sight.HasFocus,
                    Sight.View, Sight.Projection);
            }
        }

        public static void StandIn(GraphicsDevice GraphicsDevice, BoundingBox Bounds, in PieceSight Sight)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            float Width = System.Math.Max(4f, Bounds.Max.X - Bounds.Min.X);
            float Length = System.Math.Max(4f, Bounds.Max.Y - Bounds.Min.Y);
            float Height = System.Math.Min(64f, System.Math.Max(12f, System.Math.Max(Width, Length) * 0.35f));
            Vector3 Center = new Vector3((Bounds.Min.X + Bounds.Max.X) * 0.5f, Height * 0.5f, (Bounds.Min.Y + Bounds.Max.Y) * 0.5f);
            Solid(Center, Width, Height, Length, new Vector3(0.38f, 0.4f, 0.36f), 0f, 0.75f, Sight.View, Sight.Projection);
        }

        public static void ResourceNodes(GraphicsDevice GraphicsDevice, MapInfo Chunk, Vector3 Shift, in PieceSight Sight)
        {
            if (GraphicsDevice == null || Chunk == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Brighten();
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            foreach (GatherNode ActiveNode in Chunk.ResourceNodes)
            {
                if (ActiveNode == null)
                {
                    continue;
                }

                BoxVolume Body = new BoxVolume();
                Body.Position = ActiveNode.Place;
                Body.Width = ActiveNode.InteractionWidth;
                Body.Height = 1f;
                Body.Length = ActiveNode.InteractionLength;
                Body.Floor = ActiveNode.InteractionFloor;
                Vector3 Swatch;
                if (ActiveNode.Resource == "Iron")
                {
                    Swatch = new Vector3(0.45f, 0.38f, 0.4f);
                }
                else
                {
                    Swatch = new Vector3(0.55f, 0.4f, 0.25f);
                }
                DrawPiece(Body, Swatch, Vector3.One, false, false, null, 0f, Vector3.Zero, Sight.ShownFloor, Sight.HideAbove, Shift, Sight.Eye, Sight.Forward, Sight.Look, Sight.Focus, Sight.HasFocus, Sight.View, Sight.Projection);
            }
        }

        public static void AimPaths(IList<BuildingItem> Buildings)
        {
            if (Buildings == null)
            {
                return;
            }

            for (int B = 0; B < Buildings.Count; B++)
            {
                if (!IsPath(Buildings[B]))
                {
                    continue;
                }

                Vector2 Here = new Vector2(Buildings[B].Position.X, Buildings[B].Position.Y);
                Vector2 Aim = Vector2.Zero;
                float Best = 96f * 96f;
                for (int J = 0; J < Buildings.Count; J++)
                {
                    if (B == J || !IsPath(Buildings[J]))
                    {
                        continue;
                    }

                    Vector2 Delta = new Vector2(Buildings[J].Position.X, Buildings[J].Position.Y) - Here;
                    float Distance = Delta.LengthSquared();
                    if (Distance < 4f || Distance > Best)
                    {
                        continue;
                    }

                    Best = Distance;
                    Aim = Delta;
                }

                if (Aim.LengthSquared() < 4f)
                {
                    continue;
                }

                Buildings[B].Angle = (float)System.Math.Atan2(Aim.X, -Aim.Y);
                Buildings[B].Height = (float)System.Math.Sqrt(Best) * 1.08f;
            }
        }

        static bool IsPath(BuildingItem Box)
        {
            return Box != null && !string.IsNullOrEmpty(Box.Model) && Box.Model.IndexOf("Path_Straight", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static void Sit(FurnitureItem Box, HeightField Ground, Structure Owner)
        {
            if (Box == null || Box.Floor > 0)
            {
                return;
            }

            if (System.Math.Abs(Box.Position.Z - BuildFloor.Surface(0)) > 1f)
            {
                return;
            }

            HeightField GroundField = Ground;
            Vector3 GroundPosition = Box.Position;
            if (Owner != null)
            {
                double WorldX = Owner.OriginX + Box.Position.X;
                double WorldY = Owner.OriginY + Box.Position.Y;
                MapInfo GroundChunk = ChunkCross.At((float)WorldX, (float)WorldY);
                if (GroundChunk == null)
                {
                    return;
                }

                GroundPosition = ChunkOrigin.Rebase(Box.Position, Owner.OriginX, Owner.OriginY, GroundChunk);
                GroundField = GroundChunk.Heights;
            }

            if (GroundField == null)
            {
                return;
            }

            float Height;
            float SlopeX;
            float SlopeY;
            if (!GroundField.Sample(GroundPosition.X, GroundPosition.Y, out Height, out SlopeX, out SlopeY))
            {
                return;
            }

            if (Height <= Box.Position.Z + 0.5f)
            {
                return;
            }

            Box.Position = new Vector3(Box.Position.X, Box.Position.Y, Height);
        }

        static void DrawPiece(BoxVolume Box, Vector3 Swatch, Vector3 Ink, bool Shell, bool Opening, string Model, float ModelMeters, Vector3 ModelShift, int ShownFloor, bool HideAbove, Vector3 Shift,
            Vector3 Eye, Vector3 Forward, Vector2 Look, Vector3 Focus, bool HasFocus, Matrix View, Matrix Projection)
        {
            if (HideAbove && Box.Floor > ShownFloor)
            {
                return;
            }

            float DrawnWidth = Box.Width;
            float DrawnHeight = Box.Height;
            float Base = Box.Position.Z;
            if (HideAbove && Shell && Box.Width > BuildFloor.Thickness * 2f)
            {
                DrawnWidth += BuildFloor.Thickness;
            }

            if (!HideAbove && Shell && BlocksView(Box, Shift, Eye, Focus, HasFocus, Look))
            {
                return;
            }

            if (HideAbove && Shell && InFront(Box, Shift, Eye, Forward, Look))
            {
                if (Opening)
                {
                    return;
                }

                float StubTop = BuildFloor.Surface(Box.Floor) + 14f;
                if (Base >= StubTop - 0.5f)
                {
                    return;
                }

                DrawnHeight = System.Math.Min(Base + Box.Height, StubTop) - Base;
                if (DrawnHeight < 1f)
                {
                    return;
                }

                Vector3 StubCenter = new Vector3(Box.Position.X, Base + DrawnHeight * 0.5f, Box.Position.Y) + Shift;
                Vector3 StubInk;
                if (Swatch.LengthSquared() > 0.01f)
                {
                    StubInk = Swatch;
                }
                else
                {
                    StubInk = new Vector3(0.45f, 0.45f, 0.5f);
                }
                Solid(StubCenter, DrawnWidth, DrawnHeight, Box.Length, StubInk, Box.Angle, 1f, View, Projection);
                return;
            }

            Soak = 0f;
            if (!Shell && Climate.Now.WetGround > 0.04f)
            {
                float WorldX = Box.Position.X + Shift.X + (float)WorldAnchor.X;
                float WorldZ = Box.Position.Y + Shift.Z + (float)WorldAnchor.Z;
                if (!WeatherDraw.CeilingAbove(WorldX, WorldZ, Box.Floor))
                {
                    Soak = Climate.Now.WetGround * ForestScatter.Shade(WorldX, WorldZ);
                }
            }

            if (Soak > 0.04f)
            {
                Ink = Vector3.Lerp(Ink, Ink * new Vector3(0.42f, 0.48f, 0.52f), Soak);
            }

            if (Prop(Model, ModelMeters, ModelShift, Box, View, Projection, Shift) || Mesh(Model, ModelMeters, ModelShift, Box, View, Projection, Shift))
            {
                return;
            }

            Vector3 Center = new Vector3(Box.Position.X, Base + DrawnHeight * 0.5f, Box.Position.Y) + Shift;
            Solid(Center, DrawnWidth, DrawnHeight, Box.Length, Ink, Box.Angle, 1f, View, Projection);
        }

        static bool BlocksView(BoxVolume Box, Vector3 Shift, Vector3 Eye, Vector3 Focus, bool HasFocus, Vector2 Look)
        {
            if (!HasFocus || Look.LengthSquared() < 0.0001f)
            {
                return false;
            }

            float C = (float)System.Math.Cos(Box.Angle);
            float S = (float)System.Math.Sin(Box.Angle);
            Vector2 Normal = new Vector2(-S, C);
            float Face = System.Math.Abs(Normal.X * Look.X + Normal.Y * Look.Y);
            if (Face < 0.35f)
            {
                return false;
            }

            Vector3 From = LocalOf(Eye, Shift);
            Vector3 To = LocalOf(Focus, Shift);
            return InsideHull(Box, From) || Box.Hits(From, To);
        }

        static bool HidesHouse(BuildingItem Box, Vector3 Shift, Vector3 Eye, Vector3 Forward, Vector3 Focus, bool HasFocus)
        {
            BoxVolume Hull;
            if (Box == null || !Box.TryHull(out Hull))
            {
                return false;
            }

            Vector3 Aim = Focus;
            if (!HasFocus)
            {
                if (Forward.Y > -0.05f)
                {
                    return false;
                }

                float Ground = Hull.Position.Z + Shift.Y + 8f;
                float T = (Ground - Eye.Y) / Forward.Y;
                if (T < 0f)
                {
                    return false;
                }

                Aim = Eye + Forward * T;
            }

            Vector3 From = LocalOf(Eye, Shift);
            Vector3 To = LocalOf(Aim, Shift);
            if (InsideHull(Hull, From) || InsideHull(Hull, To))
            {
                return true;
            }

            return Hull.Hits(From, To);
        }

        static Vector3 LocalOf(Vector3 Render, Vector3 Shift)
        {
            return new Vector3(Render.X - Shift.X, Render.Z - Shift.Z, Render.Y - Shift.Y);
        }

        static bool InsideHull(BoxVolume Hull, Vector3 Point)
        {
            if (Point.Z < Hull.Position.Z - 1f || Point.Z > Hull.Position.Z + Hull.Height + 1f)
            {
                return false;
            }

            return Hull.FootprintContains(Point.X, Point.Y);
        }

        static bool InFront(BoxVolume Box, Vector3 Shift, Vector3 Eye, Vector3 Forward, Vector2 Look)
        {
            if (Look.LengthSquared() < 0.0001f || Forward.Y > -0.05f)
            {
                return false;
            }

            float C = (float)System.Math.Cos(Box.Angle);
            float S = (float)System.Math.Sin(Box.Angle);
            Vector2 Normal = new Vector2(-S, C);
            float Face = System.Math.Abs(Normal.X * Look.X + Normal.Y * Look.Y);
            if (Face < 0.45f)
            {
                return false;
            }

            float Ground = Box.Position.Z + Shift.Y;
            float T = (Ground - Eye.Y) / Forward.Y;
            if (T < 0f)
            {
                return false;
            }

            Vector2 Wall = new Vector2(Box.Position.X + Shift.X, Box.Position.Y + Shift.Z);
            Vector2 Cam = new Vector2(Eye.X, Eye.Z);
            Vector2 Focus = new Vector2(Eye.X + Forward.X * T, Eye.Z + Forward.Z * T);
            float CamSide = (Cam.X - Wall.X) * Normal.X + (Cam.Y - Wall.Y) * Normal.Y;
            float FocusSide = (Focus.X - Wall.X) * Normal.X + (Focus.Y - Wall.Y) * Normal.Y;
            return CamSide * FocusSide < 0f;
        }

    }
}
