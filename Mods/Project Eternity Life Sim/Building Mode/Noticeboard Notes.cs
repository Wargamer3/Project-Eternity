using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal static class NoticeboardNotes
    {
        internal const string BoardName = "Hearthvale Noticeboard";
        const float Left = -.71831122f;
        const float Right = .70665582f;
        const float Bottom = .06000002f;
        const float Top = 1.18492707f;
        const float FaceDepth = -.26435684f;
        const float FaceClearance = .0002f;

        internal static PieceTriangle[] PickSurface()
        {
            Vector3 LowerLeft = new Vector3(Left, FaceDepth, Bottom);
            Vector3 LowerRight = new Vector3(Right, FaceDepth, Bottom);
            Vector3 UpperRight = new Vector3(Right, FaceDepth, Top);
            Vector3 UpperLeft = new Vector3(Left, FaceDepth, Top);
            return new PieceTriangle[] { new PieceTriangle(LowerLeft, LowerRight, UpperRight), new PieceTriangle(LowerLeft, UpperRight, UpperLeft) };
        }

        internal static PieceTriangle[] ReadDetails(string Model)
        {
            List<PieceTriangle> ListDetails = new List<PieceTriangle>();
            string PathToBoard = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model);
            if (File.Exists(PathToBoard))
            {
                foreach (PieceTriangle Face in WallCatalog.ReadDefaultWallFaces(ModelShapeReader.Read(PathToBoard)))
                {
                    if (MathF.Max(Face.A.Z, MathF.Max(Face.B.Z, Face.C.Z)) > FaceDepth + FaceClearance)
                    {
                        ListDetails.Add(Face);
                    }
                }
            }
            return ListDetails.ToArray();
        }

        internal static bool IsNote(FurnitureItem Piece)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && Card.Rule == PlaceRule.Noticeboard;
        }

        internal static string Place(FurnitureItem Piece, CatalogItem Card, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture)
        {
            FurnitureItem Board = null;
            float Nearest = Tile * .75f;
            if (Furniture != null)
            {
                foreach (FurnitureItem PlacedBoard in Furniture)
                {
                    if (PlacedBoard.Interaction != BoardName || PlacedBoard.Floor != Piece.Floor || PlacedBoard.ModelMeters <= 0f)
                    {
                        continue;
                    }

                    Vector3 Aim = Local(PlacedBoard, Cursor);
                    float Distance = MathF.Abs(Aim.Z - FaceDepth) * Scale(PlacedBoard);
                    if (Aim.X < Left || Aim.X > Right || Aim.Y < Bottom || Aim.Y > Top || Distance >= Nearest || Aim.Z < FaceDepth - .025f)
                    {
                        continue;
                    }

                    Nearest = Distance;
                    Board = PlacedBoard;
                }
            }
            if (Board == null)
            {
                return "Aim at the face of a Hearthvale noticeboard";
            }

            float BoardScale = Scale(Board);
            Vector3 BoardAim = Local(Board, Cursor);
            Vector2 Center = new Vector2(BoardAim.X, BoardAim.Y);
            Vector2 HalfSize = new Vector2(Piece.Width, Piece.Height) * (.5f / BoardScale);
            if (Center.X - HalfSize.X < Left || Center.X + HalfSize.X > Right || Center.Y - HalfSize.Y < Bottom || Center.Y + HalfSize.Y > Top)
            {
                return "Keep the note inside the noticeboard frame";
            }

            foreach (PieceTriangle Detail in BuildCatalog.NoticeboardDetails())
            {
                if (Detail.HeightWithin(Center, Vector2.UnitX, Vector2.UnitY, HalfSize) > FaceDepth + FaceClearance)
                {
                    return "Aim at a clear spot on the noticeboard";
                }
            }

            foreach (FurnitureItem OtherNote in Furniture)
            {
                if (OtherNote != Piece && AttachedTo(Board, OtherNote))
                {
                    Vector3 CenterOfOther = Local(Board, OtherNote.Position + Vector3.UnitZ * (OtherNote.Height * .5f));
                    if (MathF.Abs(CenterOfOther.X - Center.X) < HalfSize.X + OtherNote.Width * (.5f / BoardScale)
                        && MathF.Abs(CenterOfOther.Y - Center.Y) < HalfSize.Y + OtherNote.Height * (.5f / BoardScale))
                    {
                        return "There is already a note there";
                    }
                }
            }

            float Depth = (FaceDepth + FaceClearance + Board.ModelShift.Z) * BoardScale - (Card.NoticeContactDepth + Piece.ModelShift.Z) * Scale(Piece);
            Vector3 Offset = new Vector3((Center.X + Board.ModelShift.X) * BoardScale, Depth, (Center.Y + Board.ModelShift.Y) * BoardScale - Piece.Height * .5f);
            Piece.Position = Board.Position + Vector3.Transform(Offset, Matrix.CreateRotationZ(Board.Angle));
            Piece.Angle = Board.Angle;
            return null;
        }

        internal static FurnitureItem At(IList<FurnitureItem> Furniture, Vector3 Cursor, int Floor)
        {
            if (Furniture != null)
            {
                foreach (FurnitureItem Note in Furniture)
                {
                    if (Note.Floor == Floor && IsNote(Note) && Note.FootprintContains(Cursor.X, Cursor.Y)
                        && Cursor.Z >= Note.Position.Z && Cursor.Z <= Note.Position.Z + Note.Height)
                    {
                        return Note;
                    }
                }
            }
            return null;
        }

        internal static FurnitureItem Attached(FurnitureItem Board, IList<FurnitureItem> Furniture)
        {
            if (Board.Interaction == BoardName && Board.ModelMeters > 0f && Furniture != null)
            {
                foreach (FurnitureItem Note in Furniture)
                {
                    if (AttachedTo(Board, Note))
                    {
                        return Note;
                    }
                }
            }
            return null;
        }

        internal static bool AttachedTo(FurnitureItem Board, FurnitureItem Note)
        {
            if (Board.Interaction != BoardName || Board.ModelMeters <= 0f || Note.Floor != Board.Floor || MathF.Abs(MathHelper.WrapAngle(Note.Angle - Board.Angle)) > .001f || !IsNote(Note))
            {
                return false;
            }

            Vector3 Center = Local(Board, Note.Position + Vector3.UnitZ * (Note.Height * .5f));
            float Depth = Center.Z + (BuildCatalog.Find(Note.Interaction).NoticeContactDepth + Note.ModelShift.Z) * Scale(Note) / Scale(Board);
            return MathF.Abs(Depth - FaceDepth - FaceClearance) < .001f
                && Center.X >= Left && Center.X <= Right && Center.Y >= Bottom && Center.Y <= Top;
        }

        static float Scale(FurnitureItem Piece)
        {
            return Piece.Height / Piece.ModelMeters;
        }

        static Vector3 Local(FurnitureItem Board, Vector3 Point)
        {
            Board.MapToLocal(Point.X, Point.Y, out float Along, out float Depth);
            return new Vector3(Along, Point.Z - Board.Position.Z, Depth) / Scale(Board) - Board.ModelShift;
        }
    }
}


