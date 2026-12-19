using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The point of a piece nearest to where the cursor hit it: its corners, edge midpoints, face centers and center, the vertices and
    // edge midpoints of its collision mesh, and the sockets its model names. Without a piece, the hit itself.
    sealed class SceneSnapPoints
    {
        public enum Kinds { Surface, Corner, Midpoint, FaceCenter, Center, Socket }

        // In the piece's frame: X and Y on the ground, Z up.
        readonly Vector3 Aim;
        float BestScore;
        Vector3 NearestLocal;
        // The snapped point in world render coordinates, X and Z on the ground and Y up.
        public readonly Vector3 Point;
        public Kinds Kind;
        public string SocketName;

        public SceneSnapPoints(ChunkSurfaceHit Hit)
        {
            SocketName = string.Empty;
            Kind = Kinds.Surface;
            Point = Hit.WorldPosition;
            PlacedPiece Piece = Hit.Furniture;
            if (Piece == null)
            {
                Piece = Hit.Building;
            }
            if (Piece == null)
            {
                return;
            }

            Vector3 Origin = ChunkOrigin.Shift(Hit.Chunk);
            if (Piece.Structure != null)
            {
                Origin = ChunkOrigin.Shift(Piece.Structure.OriginX, Piece.Structure.OriginY);
            }
            Aim = CursorGround.From(Hit.WorldPosition - Origin);
            NearestLocal = Aim;
            float Radius = Math.Clamp(Hit.Distance * .006f, .65f, 4f);
            BestScore = Radius * Radius;
            AddShapePoints(Hit, Piece);
            BoxVolume Visible = Piece.Body;
            bool Overhead = false;
            if (Hit.Furniture != null)
            {
                Visible = Hit.Furniture.VisibleBody();
            }
            else
            {
                Overhead = Hit.Building.Kind == BuildingKind.OverheadBeam;
            }
            AddSockets(Piece, Visible, Overhead);
            Point = ChunkOrigin.ModelWorld(NearestLocal, Origin);
        }

        void AddShapePoints(ChunkSurfaceHit Hit, PlacedPiece Piece)
        {
            if (Hit.Building != null && Hit.Building.HasModelCollision())
            {
                foreach (BoxVolume Volume in Hit.Building.ModelSolids())
                {
                    AddBox(Volume);
                }
                foreach (PieceTriangle Face in Hit.Building.SolidTriangles())
                {
                    AddTriangle(Face.A, Face.B, Face.C);
                }
                foreach (PieceTriangle Face in Hit.Building.WalkTriangles())
                {
                    AddTriangle(Face.A, Face.B, Face.C);
                }
                return;
            }
            if (Hit.Furniture != null && Hit.Furniture.Brushes != null && Hit.Furniture.Brushes.Count > 0)
            {
                foreach (ConvexBrush Brush in Hit.Furniture.Brushes)
                {
                    foreach (Vector3 VertexPosition in Brush.SolidPoints())
                    {
                        AddPoint(CursorGround.From(VertexPosition), Kinds.Corner);
                    }
                }
                return;
            }
            PieceTriangle[] ArrayOcclusion = null;
            if (Hit.Furniture != null && Piece.ModelMeters > 0f)
            {
                ArrayOcclusion = BuildCatalog.PlacementOcclusion(Piece.Model);
            }
            if (ArrayOcclusion != null)
            {
                BoxVolume Visible = Hit.Furniture.VisibleBody();
                Matrix Transform = Matrix.CreateTranslation(CursorGround.From(Piece.ModelShift)) * Matrix.CreateScale(Piece.Height / Piece.ModelMeters)
                    * Matrix.CreateRotationZ(Visible.Angle) * Matrix.CreateTranslation(Visible.Position);
                foreach (PieceTriangle Face in ArrayOcclusion)
                {
                    AddTriangle(Vector3.Transform(Face.A, Transform), Vector3.Transform(Face.B, Transform), Vector3.Transform(Face.C, Transform));
                }
                return;
            }
            if (Hit.Furniture != null && Hit.Furniture.HasModelCollision())
            {
                foreach (BoxVolume Volume in Hit.Furniture.CollisionVolumes())
                {
                    AddBox(Volume);
                }
                return;
            }
            AddBox(Piece.Body);
        }

        // The 27 points of the box: 8 corners, 12 edge midpoints, 6 face centers and its center. They follow the box's heading and tilt,
        // placed in render space (Y up) and brought back to the piece's frame.
        void AddBox(BoxVolume Volume)
        {
            Matrix Pose = Volume.GetModelTilt() * Matrix.CreateRotationY(-Volume.Angle) * Matrix.CreateTranslation(Volume.Position.X, Volume.Position.Z, Volume.Position.Y);
            Vector3 Half = new Vector3(Volume.Width * .5f, Volume.Height * .5f, Volume.Length * .5f);
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    for (int Z = -1; Z <= 1; Z++)
                    {
                        int Extremes = Math.Abs(X) + Math.Abs(Y) + Math.Abs(Z);
                        Vector3 Local = new Vector3(X * Half.X, (Z + 1) * Half.Y, Y * Half.Z);
                        AddPoint(CursorGround.From(Vector3.Transform(Local, Pose)), GetBoxKind(Extremes));
                    }
                }
            }
        }

        static Kinds GetBoxKind(int Extremes)
        {
            switch (Extremes)
            {
                case 3:
                    return Kinds.Corner;

                case 2:
                    return Kinds.Midpoint;

                case 1:
                    return Kinds.FaceCenter;

                default:
                    return Kinds.Center;
            }
        }

        void AddTriangle(Vector3 A, Vector3 B, Vector3 C)
        {
            AddPoint(A, Kinds.Corner);
            AddPoint(B, Kinds.Corner);
            AddPoint(C, Kinds.Corner);
            AddPoint((A + B) * .5f, Kinds.Midpoint);
            AddPoint((B + C) * .5f, Kinds.Midpoint);
            AddPoint((C + A) * .5f, Kinds.Midpoint);
        }

        // Sockets go through the same pose that draws the model, so they follow its scale, heading and tilt.
        void AddSockets(PlacedPiece Piece, BoxVolume Visible, bool Overhead)
        {
            if (string.IsNullOrEmpty(Piece.Model) || Piece.ModelMeters <= 0f)
            {
                return;
            }
            List<ModelSocket> ListSockets = ModelSockets.GetSockets(Piece.Model);
            if (ListSockets.Count == 0)
            {
                return;
            }
            Matrix Pose = PlacedBoxDraw.ModelPose(Piece.Model, Piece.ModelMeters, Piece.ModelShift, Visible, Vector3.Zero, Overhead);
            foreach (ModelSocket ActiveSocket in ListSockets)
            {
                if (AddPoint(CursorGround.From(Vector3.Transform(ActiveSocket.Position, Pose)), Kinds.Socket))
                {
                    SocketName = ActiveSocket.Name;
                }
            }
        }

        // Keeps the point when it is the nearest so far. Sockets and corners win over nearby midpoints and centers.
        bool AddPoint(Vector3 Local, Kinds PointKind)
        {
            float Score = Vector3.DistanceSquared(Aim, Local) * GetWeight(PointKind);
            if (Score > BestScore)
            {
                return false;
            }
            BestScore = Score;
            NearestLocal = Local;
            Kind = PointKind;
            SocketName = string.Empty;
            return true;
        }

        static float GetWeight(Kinds PointKind)
        {
            switch (PointKind)
            {
                case Kinds.Socket:
                    return .5f;

                case Kinds.Corner:
                    return .75f;

                case Kinds.Center:
                    return .85f;

                default:
                    return 1f;
            }
        }

        public string GetLabel()
        {
            switch (Kind)
            {
                case Kinds.Corner:
                    return "Corner";

                case Kinds.Midpoint:
                    return "Edge midpoint";

                case Kinds.FaceCenter:
                    return "Face center";

                case Kinds.Center:
                    return "Center";

                case Kinds.Socket:
                    return SocketName;

                default:
                    return "Surface";
            }
        }
    }
}
