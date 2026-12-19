using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Pushes or pulls one face of a Model-tab block or brush prop along its outward normal while the mouse is held.
    // Pieces drawn from a model are not edited, so authored meshes and their LODs stay as imported.
    sealed class ModelFaceDrag
    {
        public const string ToolName = "Push face";

        public bool Dragging;
        MapInfo Chunk;
        // The block whose face is pushed, or null when a brush face is pushed.
        PlacedPiece Block;
        FurnitureItem BrushPiece;
        // Block faces: 0 width, 1 depth, 2 height. Side is 1 for the right, front and top faces and -1 for the others.
        int Axis;
        float Side;
        Vector3 OriginalSize;
        Vector3 OriginalPosition;
        int BrushIndex;
        int PlaneIndex;
        Vector4 OriginalPlane;
        // The pressed point and the face's outward normal, in absolute render space.
        Vector3 FacePoint;
        Vector3 FaceNormal;
        // How far the face has moved outward. Negative values pull it in.
        float Offset;

        // Starts on the block face under the cursor. Returns false when the hit normal names no face.
        public bool BeginBlock(ChunkSurfaceHit Hit, PlacedPiece Block)
        {
            Vector2 Along = new Vector2(MathF.Cos(Block.Angle), MathF.Sin(Block.Angle));
            Vector2 Across = new Vector2(-Along.Y, Along.X);
            if (Math.Abs(Hit.Normal.Y) > .7f)
            {
                Axis = 2;
                Side = Math.Sign(Hit.Normal.Y);
                FaceNormal = new Vector3(0f, Side, 0f);
            }
            else
            {
                Vector2 HitFace = new Vector2(Hit.Normal.X, Hit.Normal.Z);
                float OnAlong = Vector2.Dot(HitFace, Along);
                float OnAcross = Vector2.Dot(HitFace, Across);
                Axis = 0;
                Side = Math.Sign(OnAlong);
                Vector2 Outward = Along * Side;
                if (Math.Abs(OnAcross) > Math.Abs(OnAlong))
                {
                    Axis = 1;
                    Side = Math.Sign(OnAcross);
                    Outward = Across * Side;
                }
                FaceNormal = new Vector3(Outward.X, 0f, Outward.Y);
            }
            if (Side == 0f)
            {
                return false;
            }

            Chunk = Hit.Chunk;
            this.Block = Block;
            BrushPiece = null;
            OriginalSize = new Vector3(Block.Width, Block.Length, Block.Height);
            OriginalPosition = Block.Position;
            FacePoint = Hit.WorldPosition;
            Offset = 0f;
            Dragging = true;
            return true;
        }

        // Starts on the nearest brush face the pointer ray enters. Returns false when the ray misses every brush of the prop.
        public bool BeginBrush(MapInfo Chunk, FurnitureItem Piece, Ray PointerRay)
        {
            Vector3 Start = PointerRay.Position - GetContainerShift(Chunk, Piece);
            float Nearest = float.MaxValue;
            int NearestBrush = -1;
            int NearestPlane = -1;
            for (int B = 0; B < Piece.Brushes.Count; B++)
            {
                float Enter;
                int EnterPlane;
                if (Piece.Brushes[B] != null && GetEntry(Piece.Brushes[B], Start, PointerRay.Direction, out Enter, out EnterPlane) && Enter < Nearest)
                {
                    Nearest = Enter;
                    NearestBrush = B;
                    NearestPlane = EnterPlane;
                }
            }
            if (NearestBrush < 0)
            {
                return false;
            }

            this.Chunk = Chunk;
            Block = null;
            BrushPiece = Piece;
            BrushIndex = NearestBrush;
            PlaneIndex = NearestPlane;
            OriginalPlane = Piece.Brushes[NearestBrush].Planes[NearestPlane];
            FaceNormal = Vector3.Normalize(new Vector3(OriginalPlane.X, OriginalPlane.Y, OriginalPlane.Z));
            FacePoint = PointerRay.Position + PointerRay.Direction * Nearest;
            Offset = 0f;
            Dragging = true;
            return true;
        }

        // Brush planes are kept in the render space of the chunk or house that holds the prop.
        static Vector3 GetContainerShift(MapInfo Chunk, PlacedPiece Piece)
        {
            if (Piece.Structure != null)
            {
                return ChunkOrigin.Shift(Piece.Structure.OriginX, Piece.Structure.OriginY);
            }
            return ChunkOrigin.Shift(Chunk);
        }

        // Clips the ray against the brush planes. The plane with the last entry is the face the ray enters through.
        static bool GetEntry(ConvexBrush Brush, Vector3 Start, Vector3 Direction, out float Enter, out int EnterPlane)
        {
            Enter = float.MinValue;
            EnterPlane = -1;
            float Exit = float.MaxValue;
            for (int P = 0; P < Brush.Planes.Count; P++)
            {
                Vector4 Plane = Brush.Planes[P];
                Vector3 Normal = new Vector3(Plane.X, Plane.Y, Plane.Z);
                float Facing = Vector3.Dot(Normal, Direction);
                float Gap = Plane.W - Vector3.Dot(Normal, Start);
                if (Math.Abs(Facing) < .000001f)
                {
                    if (Gap < 0f)
                    {
                        return false;
                    }
                    continue;
                }

                float Distance = Gap / Facing;
                if (Facing < 0f)
                {
                    if (Distance > Enter)
                    {
                        Enter = Distance;
                        EnterPlane = P;
                    }
                }
                else
                {
                    Exit = Math.Min(Exit, Distance);
                }
            }
            return EnterPlane >= 0 && Enter >= 0f && Enter <= Exit;
        }

        // Moves the face to the point of its normal line nearest the pointer ray. Grid snaps by 8, otherwise by 1.
        public void Drag(Ray PointerRay, bool Grid)
        {
            Vector3 Between = FacePoint - PointerRay.Position;
            float Facing = Vector3.Dot(FaceNormal, PointerRay.Direction);
            float Denominator = 1f - Facing * Facing;
            if (Denominator < .0001f)
            {
                return;
            }

            float Distance = (Facing * Vector3.Dot(PointerRay.Direction, Between) - Vector3.Dot(FaceNormal, Between)) / Denominator;
            float Step = 1f;
            if (Grid)
            {
                Step = 8f;
            }
            float Push = MathF.Round(Distance / Step) * Step;
            if (Push == Offset)
            {
                return;
            }
            if (Block != null)
            {
                PushBlock(Push);
            }
            else
            {
                PushBrush(Push);
            }
        }

        // Grows or shrinks the block on the pushed side only, so the opposite face stays where it was. Sizes stay at 1 or more.
        void PushBlock(float Push)
        {
            Vector2 Along = new Vector2(MathF.Cos(Block.Angle), MathF.Sin(Block.Angle));
            Vector2 Across = new Vector2(-Along.Y, Along.X);
            Vector3 Size = OriginalSize;
            Vector3 Position = OriginalPosition;
            switch (Axis)
            {
                case 0:
                    Push = Math.Max(Push, 1f - OriginalSize.X);
                    Size.X += Push;
                    Position += new Vector3(Along * (Side * Push * .5f), 0f);
                    break;

                case 1:
                    Push = Math.Max(Push, 1f - OriginalSize.Y);
                    Size.Y += Push;
                    Position += new Vector3(Across * (Side * Push * .5f), 0f);
                    break;

                default:
                    Push = Math.Max(Push, 1f - OriginalSize.Z);
                    Size.Z += Push;
                    if (Side < 0f)
                    {
                        Position.Z -= Push;
                    }
                    break;
            }
            SetBlock(Size, Position);
            Offset = Push;
        }

        void SetBlock(Vector3 Size, Vector3 Position)
        {
            Block.Width = Size.X;
            Block.Length = Size.Y;
            Block.Height = Size.Z;
            Block.SetTransform(Position, Block.Angle);
            Block.Moved();
        }

        // Moves the brush plane along its normal. A push that would leave the brush without volume is not applied.
        void PushBrush(float Push)
        {
            ConvexBrush PushedBrush = BrushPiece.Brushes[BrushIndex];
            float Scale = new Vector3(OriginalPlane.X, OriginalPlane.Y, OriginalPlane.Z).Length();
            PushedBrush.Planes[PlaneIndex] = OriginalPlane + new Vector4(0f, 0f, 0f, Push * Scale);
            if (!PushedBrush.HasVolume())
            {
                PushedBrush.Planes[PlaneIndex] = OriginalPlane + new Vector4(0f, 0f, 0f, Offset * Scale);
                return;
            }
            Offset = Push;
            BrushPiece.Moved();
        }

        // Ends the drag. Returns the applied edit for the history, or null when the face did not move or the piece is gone.
        public WorldEdit Finish()
        {
            if (!Dragging)
            {
                return null;
            }
            Dragging = false;
            if (Offset == 0f)
            {
                return null;
            }

            if (Block != null)
            {
                Vector3 Size = new Vector3(Block.Width, Block.Length, Block.Height);
                Vector3 Position = Block.Position;
                SetBlock(OriginalSize, OriginalPosition);
                BlockSizeEdit BlockEdit = new BlockSizeEdit(Chunk, Block, Size, Position);
                if (!BlockEdit.Switch())
                {
                    return null;
                }
                return BlockEdit;
            }

            BrushShapeEdit BrushEdit = new BrushShapeEdit(Chunk, BrushPiece);
            BrushPiece.Brushes[BrushIndex].Planes[PlaneIndex] = OriginalPlane;
            BrushPiece.Moved();
            if (!BrushEdit.Switch())
            {
                return null;
            }
            return BrushEdit;
        }

        // Puts the face back where the drag started.
        public void Cancel()
        {
            if (!Dragging)
            {
                return;
            }
            Dragging = false;
            if (Block != null)
            {
                SetBlock(OriginalSize, OriginalPosition);
                return;
            }
            BrushPiece.Brushes[BrushIndex].Planes[PlaneIndex] = OriginalPlane;
            BrushPiece.Moved();
        }

        public string GetStatus()
        {
            string Distance = Offset.ToString("0.##");
            if (Offset > 0f)
            {
                Distance = "+" + Distance;
            }
            return GetFaceName() + " face " + Distance + ". Drag along the face, release to apply. G snaps by 8. Esc cancels.";
        }

        string GetFaceName()
        {
            if (Block == null)
            {
                return "Brush";
            }
            switch (Axis)
            {
                case 0:
                    if (Side > 0f)
                    {
                        return "Right";
                    }
                    return "Left";

                case 1:
                    if (Side > 0f)
                    {
                        return "Front";
                    }
                    return "Back";

                default:
                    if (Side > 0f)
                    {
                        return "Top";
                    }
                    return "Bottom";
            }
        }
    }
}
