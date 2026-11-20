using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ConvexBrush
    {
        public List<Vector4> Planes;

        public ConvexBrush()
        {
            Planes = new List<Vector4>();
        }


        public static ConvexBrush Box(Vector3 Center, Vector3 Size)
        {
            ConvexBrush Brush = new ConvexBrush();
            Vector3 Half = Size * 0.5f;
            Brush.Planes.Add(new Vector4(1f, 0f, 0f, Center.X + Half.X));
            Brush.Planes.Add(new Vector4(-1f, 0f, 0f, -Center.X + Half.X));
            Brush.Planes.Add(new Vector4(0f, 1f, 0f, Center.Y + Half.Y));
            Brush.Planes.Add(new Vector4(0f, -1f, 0f, -Center.Y + Half.Y));
            Brush.Planes.Add(new Vector4(0f, 0f, 1f, Center.Z + Half.Z));
            Brush.Planes.Add(new Vector4(0f, 0f, -1f, -Center.Z + Half.Z));
            return Brush;
        }

        public ConvexBrush Clone()
        {
            ConvexBrush Copy = new ConvexBrush();
            Copy.Planes.AddRange(Planes);
            return Copy;
        }

        public void Clip(Vector4 Plane)
        {
            Planes.Add(Plane);
        }

        public static List<ConvexBrush> Subtract(ConvexBrush Target, ConvexBrush Cutter)
        {
            List<ConvexBrush> ListPile = new List<ConvexBrush>();
            if (Target == null || Cutter == null)
            {
                return ListPile;
            }

            ListPile.Add(Target.Clone());
            for (int P = 0; P < Cutter.Planes.Count; P++)
            {
                Vector4 Plane = Cutter.Planes[P];
                List<ConvexBrush> ListNext = new List<ConvexBrush>();
                for (int I = 0; I < ListPile.Count; I++)
                {
                    ConvexBrush Front = ListPile[I].Clone();
                    Front.Planes.Add(new Vector4(-Plane.X, -Plane.Y, -Plane.Z, -Plane.W));
                    ConvexBrush Back = ListPile[I].Clone();
                    Back.Planes.Add(Plane);
                    if (Front.HasVolume())
                    {
                        ListNext.Add(Front);
                    }

                    if (Back.HasVolume())
                    {
                        ListNext.Add(Back);
                    }
                }

                ListPile = ListNext;
            }

            List<ConvexBrush> ListOutside = new List<ConvexBrush>();
            for (int P = 0; P < ListPile.Count; P++)
            {
                Vector3 Center;
                if (ListPile[P].Center(out Center) && !Cutter.Contains(Center))
                {
                    ListOutside.Add(ListPile[P]);
                }
            }

            return ListOutside;
        }

        public bool Contains(Vector3 Point)
        {
            for (int P = 0; P < Planes.Count; P++)
            {
                Vector4 Plane = Planes[P];
                if (Plane.X * Point.X + Plane.Y * Point.Y + Plane.Z * Point.Z > Plane.W + 0.05f)
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasVolume()
        {
            return SolidPoints().Count >= 4;
        }

        public bool Center(out Vector3 Center)
        {
            List<Vector3> ListPoints = SolidPoints();
            Center = Vector3.Zero;
            if (ListPoints.Count == 0)
            {
                return false;
            }

            for (int P = 0; P < ListPoints.Count; P++)
            {
                Center += ListPoints[P];
            }

            Center /= ListPoints.Count;
            return true;
        }

        public List<Vector3> SolidPoints()
        {
            List<Vector3> ListPoints = new List<Vector3>();
            for (int P = 0; P < Planes.Count; P++)
            {
                for (int J = P + 1; J < Planes.Count; J++)
                {
                    for (int K = J + 1; K < Planes.Count; K++)
                    {
                        Vector3 Point;
                        if (!Intersect(Planes[P], Planes[J], Planes[K], out Point))
                        {
                            continue;
                        }

                        if (!Contains(Point))
                        {
                            continue;
                        }

                        bool Fresh = true;
                        for (int I = 0; I < ListPoints.Count; I++)
                        {
                            if (Vector3.DistanceSquared(ListPoints[I], Point) < 0.01f)
                            {
                                Fresh = false;
                                break;
                            }
                        }

                        if (Fresh)
                        {
                            ListPoints.Add(Point);
                        }
                    }
                }
            }

            return ListPoints;
        }

        public void Triangles(List<VertexPositionColor> Vertices, List<int> Indices, Color Tint)
        {
            List<Vector3> ListPoints = SolidPoints();
            if (ListPoints.Count < 4)
            {
                return;
            }

            for (int P = 0; P < Planes.Count; P++)
            {
                Vector3 Normal = new Vector3(Planes[P].X, Planes[P].Y, Planes[P].Z);
                if (Normal.LengthSquared() < 0.0001f)
                {
                    continue;
                }

                Normal.Normalize();
                List<Vector3> ListFace = new List<Vector3>();
                for (int I = 0; I < ListPoints.Count; I++)
                {
                    float Distance = Normal.X * ListPoints[I].X + Normal.Y * ListPoints[I].Y + Normal.Z * ListPoints[I].Z - Planes[P].W;
                    if (Math.Abs(Distance) < 0.08f)
                    {
                        ListFace.Add(ListPoints[I]);
                    }
                }

                if (ListFace.Count < 3)
                {
                    continue;
                }

                Vector3 Origin = ListFace[0];
                ListFace.Sort(delegate (Vector3 A, Vector3 B)
                {
                    Vector3 Cross = Vector3.Cross(A - Origin, B - Origin);
                    float Side = Vector3.Dot(Cross, Normal);
                    if (Side > 0.0001f)
                    {
                        return -1;
                    }

                    if (Side < -0.0001f)
                    {
                        return 1;
                    }

                    return 0;
                });
                int Base = Vertices.Count;
                for (int F = 0; F < ListFace.Count; F++)
                {
                    Vertices.Add(new VertexPositionColor(ListFace[F], Tint));
                }

                for (int F = 1; F + 1 < ListFace.Count; F++)
                {
                    Indices.Add(Base);
                    Indices.Add(Base + F);
                    Indices.Add(Base + F + 1);
                }
            }
        }

        static bool Intersect(Vector4 A, Vector4 B, Vector4 C, out Vector3 Point)
        {
            Vector3 N1 = new Vector3(A.X, A.Y, A.Z);
            Vector3 N2 = new Vector3(B.X, B.Y, B.Z);
            Vector3 N3 = new Vector3(C.X, C.Y, C.Z);
            Vector3 Cross = Vector3.Cross(N2, N3);
            float Denom = Vector3.Dot(N1, Cross);
            Point = Vector3.Zero;
            if (Math.Abs(Denom) < 0.00001f)
            {
                return false;
            }

            Point = (A.W * Cross + B.W * Vector3.Cross(N3, N1) + C.W * Vector3.Cross(N1, N2)) / Denom;
            return true;
        }
    }

    public static class PropBrushMesh
    {
        static BasicEffect Effect;

        public static void Draw(GraphicsDevice Device, FurnitureItem Item, Matrix View, Matrix Projection, Vector3 Shift)
        {
            if (Device == null || Item == null || Item.Brushes == null || Item.Brushes.Count == 0)
            {
                return;
            }

            if (Effect == null)
            {
                Effect = new BasicEffect(Device);
                Effect.VertexColorEnabled = true;
                Effect.LightingEnabled = false;
            }

            List<VertexPositionColor> ListVertices = new List<VertexPositionColor>();
            List<int> ListIndices = new List<int>();
            Color Tint = new Color(Item.Swatch);
            for (int B = 0; B < Item.Brushes.Count; B++)
            {
                Item.Brushes[B].Triangles(ListVertices, ListIndices, Tint);
            }

            if (ListIndices.Count < 3)
            {
                return;
            }

            Vector3 Feet = new Vector3(Shift.X, Shift.Y, Shift.Z);
            Effect.World = Matrix.CreateTranslation(Feet);
            Effect.View = View;
            Effect.Projection = Projection;
            Effect.CurrentTechnique.Passes[0].Apply();
            Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ListVertices.ToArray(), 0, ListVertices.Count, ListIndices.ToArray(), 0, ListIndices.Count / 3);
        }
    }

    public static class PropBrushTool
    {
        static readonly List<Structure> NearbyStructures;

        static PropBrushTool()
        {
            NearbyStructures = new List<Structure>();
        }


        public static FurnitureItem Ensure(MapInfo Info, Vector3 Ground, bool CreateIfMissing, out MapInfo.PieceSelection Selection)
        {
            Selection = Info.SelectPieces(Ground);
            Vector3 PieceGround = Selection.Point;
            FurnitureItem Nearest = null;
            MapInfo.PieceSelection NearestSelection = Selection;
            float Best = 48f * 48f;
            for (int F = 0; F < Selection.Furniture.Count; F++)
            {
                FurnitureItem Item = Selection.Furniture[F];
                if (Item == null || Item.RoomProp)
                {
                    continue;
                }

                float DX = Item.Position.X - PieceGround.X;
                float DY = Item.Position.Y - PieceGround.Y;
                float Distance = DX * DX + DY * DY;
                if (Distance < Best)
                {
                    Best = Distance;
                    Nearest = Item;
                    NearestSelection = Selection;
                }
            }

            Vector3 ChunkGround = Selection.ToChunk(PieceGround);
            StructureWorld StructureRegistry;

            if (Info.Structures != null)
            {
                StructureRegistry = Info.Structures;
            }
            else
            {
                StructureRegistry = WorldStream.Structures;
            }
            if (StructureRegistry != null && Info.MapMapContainer != null)
            {
                double WorldX = Info.MapMapContainer.OffsetX + ChunkGround.X;
                double WorldY = Info.MapMapContainer.OffsetY + ChunkGround.Y;
                NearbyStructures.Clear();
                StructureRegistry.Overlapping((float)(WorldX - 48d), (float)(WorldY - 48d), (float)(WorldX + 48d), (float)(WorldY + 48d), NearbyStructures);
                foreach (Structure ActiveStructure in NearbyStructures)
                {
                    if (ReferenceEquals(ActiveStructure.Furniture, Selection.Furniture))
                    {
                        continue;
                    }

                    Vector3 StructureGround = new Vector3((float)(WorldX - ActiveStructure.OriginX), (float)(WorldY - ActiveStructure.OriginY), ChunkGround.Z);
                    for (int F = 0; F < ActiveStructure.Furniture.Count; F++)
                    {
                        FurnitureItem Item = ActiveStructure.Furniture[F];
                        if (Item == null || Item.RoomProp)
                        {
                            continue;
                        }

                        float DX = Item.Position.X - StructureGround.X;
                        float DY = Item.Position.Y - StructureGround.Y;
                        float Distance = DX * DX + DY * DY;
                        if (Distance < Best)
                        {
                            Best = Distance;
                            Nearest = Item;
                            NearestSelection = new MapInfo.PieceSelection(Info, ActiveStructure.Lot, ActiveStructure, ActiveStructure.Furniture, ActiveStructure.Buildings, StructureGround);
                        }
                    }
                }
            }

            for (int L = 0; L < Info.LooseFurniture.Count; L++)
            {
                FurnitureItem Item = Info.LooseFurniture[L];
                if (Item == null || Item.RoomProp || Selection.Furniture == Info.LooseFurniture)
                {
                    continue;
                }

                float DX = Item.Position.X - ChunkGround.X;
                float DY = Item.Position.Y - ChunkGround.Y;
                float Distance = DX * DX + DY * DY;
                if (Distance < Best)
                {
                    Best = Distance;
                    Nearest = Item;
                    NearestSelection = new MapInfo.PieceSelection(Info, null, null, Info.LooseFurniture, Info.LooseBuildings, ChunkGround);
                }
            }

            if (Nearest != null)
            {
                if (Nearest.Brushes == null)
                {
                    Nearest.Brushes = new List<ConvexBrush>();
                }

                Selection = NearestSelection;
                return Nearest;
            }

            if (!CreateIfMissing)
            {
                return null;
            }

            if (Selection.Lot == null || Selection.Structure == null)
            {
                return null;
            }

            FurnitureItem Created = new FurnitureItem();
            Created.Position = PieceGround;
            Created.Width = 16f;
            Created.Height = 24f;
            Created.Length = 16f;
            Created.Swatch = new Vector3(0.55f, 0.55f, 0.52f);
            Created.Interaction = "Prop";
            Created.Brushes = new List<ConvexBrush>();
            BoxPlace.Keep(Selection, Created);

            return Created;
        }

        public static void AddBox(FurnitureItem Item, Vector3 Ground)
        {
            Vector3 Center = new Vector3(Ground.X, Ground.Z + 12f, Ground.Y);
            Item.Brushes.Add(ConvexBrush.Box(Center, new Vector3(16f, 24f, 16f)));
            Item.Moved();
        }

        public static void Clip(FurnitureItem Item)
        {
            if (Item.Brushes.Count == 0)
            {
                return;
            }

            ConvexBrush Last = Item.Brushes[Item.Brushes.Count - 1];
            Vector3 Center;
            if (!Last.Center(out Center))
            {
                return;
            }

            Vector3 Normal = Vector3.Normalize(new Vector3(1f, 0f, 1f));
            Last.Clip(new Vector4(Normal.X, Normal.Y, Normal.Z, Vector3.Dot(Normal, Center)));
            Item.Moved();
        }

        public static void Subtract(FurnitureItem Item)
        {
            if (Item.Brushes.Count < 2)
            {
                return;
            }

            ConvexBrush Cutter = Item.Brushes[Item.Brushes.Count - 1];
            ConvexBrush Target = Item.Brushes[Item.Brushes.Count - 2];
            Item.Brushes.RemoveAt(Item.Brushes.Count - 1);
            Item.Brushes.RemoveAt(Item.Brushes.Count - 1);
            List<ConvexBrush> ListPieces = ConvexBrush.Subtract(Target, Cutter);
            Item.Moved();
            if (ListPieces.Count == 0)
            {
                Item.Brushes.Add(Target);
                return;
            }

            Item.Brushes.AddRange(ListPieces);
        }
    }
}
