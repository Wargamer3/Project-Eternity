using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Turns the particles of a scenery's systems into quads in the scenery's space, as Unreal Engine 3 builds its sprites, and keeps them in a vertex buffer:
    /// a sprite stands at the particle, Size wide and high, times its component's scale, turned by its rotation in the camera's plane.
    /// A Square sprite is Size.X high as well; a Velocity one stretches along its motion; a sprite locked to an axis lies flat across it,
    /// or turns around it toward the camera. A SubUV emitter shows the particle's sub image. Each emitter draws at most its MaxDrawCount particles,
    /// in the order they were born. The particles live in Unreal's space, whose Y and Z the scenery's axes swap; a cross product taken in the
    /// scenery's space is turned by the side the view's axes turn to there, so that a sprite faces as it does in the original.
    /// A trail is a ribbon of quads from its newest particle to its oldest, Size.X wide at each, facing the camera, through a Catmull-Rom curve
    /// with TrailTessellationFactor points between two particles, its texture's U running from 0 to TrailTextureTile along it and V across it.
    /// A mesh emitter gets a batch of no sprites, whose particles the drawer draws as meshes.
    /// </summary>
    public sealed class SceneryParticleSprites
    {
        public const int MaxSpriteCount = 32768;
        private const int VerticesPerSprite = 4;
        private const int IndicesPerSprite = 6;
        private const float MinCrossLengthSquared = 0.000001f;

        public readonly DynamicVertexBuffer Vertices;
        public readonly IndexBuffer Indices;
        private readonly SceneryParticleVertex[] ArrayVertex;
        private readonly List<SceneryParticleSpriteBatch> ListBatch;
        private readonly List<SceneryTrailPoint> ListTrailPoint;
        private Vector3 CameraPosition;
        private Vector3 CameraRight;
        private Vector3 CameraUp;

        /// <summary>
        /// 1 when the view's right, up and backward turn as a right-handed frame in the scenery's space, -1 when the space mirrors them.
        /// </summary>
        private float Handedness;

        public SceneryParticleSprites(GraphicsDevice GraphicsDevice)
        {
            ArrayVertex = new SceneryParticleVertex[MaxSpriteCount * VerticesPerSprite];
            Vertices = new DynamicVertexBuffer(GraphicsDevice, SceneryParticleVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
            Indices = new IndexBuffer(GraphicsDevice, IndexElementSize.ThirtyTwoBits, MaxSpriteCount * IndicesPerSprite, BufferUsage.WriteOnly);
            Indices.SetData(CreateIndices());
            ListBatch = new List<SceneryParticleSpriteBatch>();
            ListTrailPoint = new List<SceneryTrailPoint>();
        }

        private static int[] CreateIndices()
        {
            int[] ArrayIndex = new int[MaxSpriteCount * IndicesPerSprite];
            for (int S = 0; S < MaxSpriteCount; S++)
            {
                int FirstVertex = S * VerticesPerSprite;
                int FirstIndex = S * IndicesPerSprite;
                ArrayIndex[FirstIndex] = FirstVertex;
                ArrayIndex[FirstIndex + 1] = FirstVertex + 1;
                ArrayIndex[FirstIndex + 2] = FirstVertex + 2;
                ArrayIndex[FirstIndex + 3] = FirstVertex;
                ArrayIndex[FirstIndex + 4] = FirstVertex + 2;
                ArrayIndex[FirstIndex + 5] = FirstVertex + 3;
            }

            return ArrayIndex;
        }

        /// <summary>
        /// The first index of a sprite in Indices.
        /// </summary>
        public static int GetFirstIndex(int Sprite)
        {
            return Sprite * IndicesPerSprite;
        }

        /// <summary>
        /// Fills the vertices of every living particle facing the camera of PlacementToView, which takes the scenery to the view, one batch per emitter,
        /// and returns the batches back to front. A system is one primitive, as Unreal sorts them: its depth is that of the center of its particles'
        /// bounding box, as UE3 bounds a particle system each frame, and its emitters keep their order.
        /// </summary>
        public List<SceneryParticleSpriteBatch> BuildSprites(List<SceneryParticleSystem> ListSystem, Matrix PlacementToView)
        {
            Matrix ViewToPlacement = Matrix.Invert(PlacementToView);
            CameraPosition = ViewToPlacement.Translation;
            CameraRight = Vector3.Normalize(ViewToPlacement.Right);
            CameraUp = Vector3.Normalize(ViewToPlacement.Up);
            Handedness = 1f;
            if (Vector3.Dot(Vector3.Cross(CameraRight, CameraUp), ViewToPlacement.Backward) < 0f)
            {
                Handedness = -1f;
            }

            ListBatch.Clear();
            int SpriteCount = 0;
            foreach (SceneryParticleSystem ActiveSystem in ListSystem)
            {
                float ViewDepth = -Vector3.Transform(GetBoundsOrigin(ActiveSystem), PlacementToView).Z;
                Vector2 SizeScale = new Vector2(ActiveSystem.ComponentToWorld.Right.Length(), ActiveSystem.ComponentToWorld.Up.Length());
                foreach (SceneryParticleEmitterInstance ActiveEmitter in ActiveSystem.ListEmitterInstance)
                {
                    SceneryParticleEmitterTemplate Emitter = ActiveEmitter.Template;
                    if (ActiveEmitter.ListParticle.Count == 0)
                    {
                        continue;
                    }

                    if (Emitter.Kind == SceneryParticleEmitterTemplate.EmitterKinds.Mesh)
                    {
                        ListBatch.Add(new SceneryParticleSpriteBatch(ActiveEmitter, SpriteCount, 0, ViewDepth));
                        continue;
                    }

                    if (Emitter.Material == null)
                    {
                        continue;
                    }

                    if (Emitter.Kind == SceneryParticleEmitterTemplate.EmitterKinds.Trail)
                    {
                        int QuadCount = AddTrail(ActiveSystem, ActiveEmitter, SizeScale.X, SpriteCount);
                        if (QuadCount > 0)
                        {
                            ListBatch.Add(new SceneryParticleSpriteBatch(ActiveEmitter, SpriteCount, QuadCount, ViewDepth));
                            SpriteCount += QuadCount;
                        }

                        continue;
                    }

                    int DrawCount = ActiveEmitter.ListParticle.Count;
                    if (Emitter.MaxDrawCount >= 0)
                    {
                        DrawCount = Math.Min(DrawCount, Emitter.MaxDrawCount);
                    }

                    DrawCount = Math.Min(DrawCount, MaxSpriteCount - SpriteCount);
                    if (DrawCount <= 0)
                    {
                        continue;
                    }

                    for (int P = 0; P < DrawCount; P++)
                    {
                        AddSprite(ActiveSystem, Emitter, ActiveEmitter.ListParticle[P], SizeScale, (SpriteCount + P) * VerticesPerSprite);
                    }

                    ListBatch.Add(new SceneryParticleSpriteBatch(ActiveEmitter, SpriteCount, DrawCount, ViewDepth));
                    SpriteCount += DrawCount;
                }
            }

            if (SpriteCount > 0)
            {
                Vertices.SetData(ArrayVertex, 0, SpriteCount * VerticesPerSprite, SetDataOptions.Discard);
            }

            ListBatch.Sort(CompareFarthestFirst);
            return ListBatch;
        }

        private static int CompareFarthestFirst(SceneryParticleSpriteBatch FirstBatch, SceneryParticleSpriteBatch SecondBatch)
        {
            if (FirstBatch.ViewDepth != SecondBatch.ViewDepth)
            {
                return SecondBatch.ViewDepth.CompareTo(FirstBatch.ViewDepth);
            }

            return FirstBatch.FirstSprite.CompareTo(SecondBatch.FirstSprite);
        }

        /// <summary>
        /// The center of the bounding box of a system's living particles in the scenery's space, or its component's location when it has none.
        /// </summary>
        private static Vector3 GetBoundsOrigin(SceneryParticleSystem ActiveSystem)
        {
            Vector3 MinimumPosition = new Vector3(float.MaxValue);
            Vector3 MaximumPosition = new Vector3(float.MinValue);
            bool HasParticle = false;
            foreach (SceneryParticleEmitterInstance ActiveEmitter in ActiveSystem.ListEmitterInstance)
            {
                foreach (SceneryParticle ActiveParticle in ActiveEmitter.ListParticle)
                {
                    Vector3 UnrealLocation = ActiveParticle.Location;
                    if (ActiveEmitter.Template.UseLocalSpace)
                    {
                        UnrealLocation = Vector3.Transform(UnrealLocation, ActiveSystem.ComponentToWorld);
                    }

                    Vector3 Location = ToScenery(UnrealLocation);
                    MinimumPosition = Vector3.Min(MinimumPosition, Location);
                    MaximumPosition = Vector3.Max(MaximumPosition, Location);
                    HasParticle = true;
                }
            }

            if (!HasParticle)
            {
                return ToScenery(ActiveSystem.ComponentToWorld.Translation);
            }

            return (MinimumPosition + MaximumPosition) * 0.5f;
        }

        private void AddSprite(SceneryParticleSystem ActiveSystem, SceneryParticleEmitterTemplate Emitter, SceneryParticle ActiveParticle, Vector2 SizeScale, int FirstVertex)
        {
            Vector3 UnrealLocation = ActiveParticle.Location;
            Vector3 UnrealVelocity = ActiveParticle.Velocity;
            if (Emitter.UseLocalSpace)
            {
                UnrealLocation = Vector3.Transform(UnrealLocation, ActiveSystem.ComponentToWorld);
                UnrealVelocity = Vector3.TransformNormal(UnrealVelocity, ActiveSystem.ComponentToWorld);
            }

            Vector3 Center = ToScenery(UnrealLocation);
            Vector3 ToCamera = CameraPosition - Center;
            if (ToCamera.LengthSquared() > 0f)
            {
                ToCamera.Normalize();
            }

            Vector2 Size = new Vector2(ActiveParticle.Size.X * SizeScale.X, ActiveParticle.Size.Y * SizeScale.Y);
            if (Emitter.ScreenAlignment == SceneryParticleEmitterTemplate.ScreenAlignments.Square)
            {
                Size.Y = Size.X;
            }

            Vector3 Right;
            Vector3 Down;
            GetSpriteAxes(ActiveSystem, Emitter, ActiveParticle, ToScenery(UnrealVelocity), ToCamera, out Right, out Down);

            Vector2 SubImageScale = Vector2.One;
            Vector2 SubImageOffset = Vector2.Zero;
            if (Emitter.SubImageMethod != SceneryParticleEmitterTemplate.SubImageMethods.None)
            {
                int ImageIndex = Math.Max(Convert.ToInt32(ActiveParticle.SubImageIndex), 0);
                int Column = ImageIndex % Emitter.SubImagesHorizontal;
                int Row = Math.Min(ImageIndex / Emitter.SubImagesHorizontal, Emitter.SubImagesVertical - 1);
                SubImageScale = new Vector2(1f / Emitter.SubImagesHorizontal, 1f / Emitter.SubImagesVertical);
                SubImageOffset = new Vector2(Column * SubImageScale.X, Row * SubImageScale.Y);
            }

            // The shader takes the bitangent as the cross product of the normal and the tangent in the scenery's space, times this side.
            float BitangentSide = 1f;
            if (Vector3.Dot(Vector3.Cross(ToCamera, Right), Down) < 0f)
            {
                BitangentSide = -1f;
            }

            for (int C = 0; C < VerticesPerSprite; C++)
            {
                Vector2 Corner = GetCorner(C);
                SceneryParticleVertex SpriteVertex = new SceneryParticleVertex();
                SpriteVertex.Position = Center + Size.X * (Corner.X - 0.5f) * Right + Size.Y * (Corner.Y - 0.5f) * Down;
                SpriteVertex.Normal = ToCamera;
                SpriteVertex.Tangent = new Vector4(Right, BitangentSide);
                SpriteVertex.TextureCoordinate = SubImageOffset + Corner * SubImageScale;
                SpriteVertex.SecondTextureCoordinate = SpriteVertex.TextureCoordinate;
                SpriteVertex.Color = ActiveParticle.Color;
                ArrayVertex[FirstVertex + C] = SpriteVertex;
            }
        }

        /// <summary>
        /// Fills the quads of a trail from FirstSprite and returns how many it filled: none for a trail that has fewer than two particles or would not fit.
        /// </summary>
        private int AddTrail(SceneryParticleSystem ActiveSystem, SceneryParticleEmitterInstance ActiveEmitter, float WidthScale, int FirstSprite)
        {
            SceneryParticleEmitterTemplate Emitter = ActiveEmitter.Template;
            List<SceneryParticle> ListParticle = ActiveEmitter.ListParticle;
            if (ListParticle.Count < 2)
            {
                return 0;
            }

            int SegmentsPerPair = Math.Max(Emitter.TrailTessellationFactor, 0) + 1;
            int QuadCount = (ListParticle.Count - 1) * SegmentsPerPair;
            if (FirstSprite + QuadCount > MaxSpriteCount)
            {
                return 0;
            }

            ListTrailPoint.Clear();
            for (int P = ListParticle.Count - 1; P > 0; P--)
            {
                SceneryParticle StartParticle = ListParticle[P];
                SceneryParticle EndParticle = ListParticle[P - 1];
                Vector3 BeforeStart = GetTrailLocation(ActiveSystem, Emitter, ListParticle[Math.Min(P + 1, ListParticle.Count - 1)]);
                Vector3 Start = GetTrailLocation(ActiveSystem, Emitter, StartParticle);
                Vector3 End = GetTrailLocation(ActiveSystem, Emitter, EndParticle);
                Vector3 AfterEnd = GetTrailLocation(ActiveSystem, Emitter, ListParticle[Math.Max(P - 2, 0)]);
                for (int S = 0; S < SegmentsPerPair; S++)
                {
                    float Share = Convert.ToSingle(S) / SegmentsPerPair;
                    Vector3 Location = Vector3.CatmullRom(BeforeStart, Start, End, AfterEnd, Share);
                    float Width = MathHelper.Lerp(StartParticle.Size.X, EndParticle.Size.X, Share) * WidthScale;
                    ListTrailPoint.Add(new SceneryTrailPoint(Location, Width, Vector4.Lerp(StartParticle.Color, EndParticle.Color, Share)));
                }
            }

            SceneryParticle OldestParticle = ListParticle[0];
            ListTrailPoint.Add(new SceneryTrailPoint(GetTrailLocation(ActiveSystem, Emitter, OldestParticle), OldestParticle.Size.X * WidthScale, OldestParticle.Color));
            for (int Q = 0; Q < QuadCount; Q++)
            {
                AddTrailQuad(Q, QuadCount, Emitter.TrailTextureTile, (FirstSprite + Q) * VerticesPerSprite);
            }

            return QuadCount;
        }

        private static Vector3 GetTrailLocation(SceneryParticleSystem ActiveSystem, SceneryParticleEmitterTemplate Emitter, SceneryParticle ActiveParticle)
        {
            Vector3 UnrealLocation = ActiveParticle.Location;
            if (Emitter.UseLocalSpace)
            {
                UnrealLocation = Vector3.Transform(UnrealLocation, ActiveSystem.ComponentToWorld);
            }

            return ToScenery(UnrealLocation);
        }

        /// <summary>
        /// The quad from a trail's point to the next: its U is the share of the trail behind it, its V runs across the ribbon.
        /// </summary>
        private void AddTrailQuad(int Quad, int QuadCount, float TextureTile, int FirstVertex)
        {
            for (int C = 0; C < VerticesPerSprite; C++)
            {
                Vector2 Corner = GetCorner(C);
                int Point = Quad + Convert.ToInt32(Corner.X);
                SceneryTrailPoint ActivePoint = ListTrailPoint[Point];
                Vector3 Along = ListTrailPoint[Math.Min(Point + 1, ListTrailPoint.Count - 1)].Location - ListTrailPoint[Math.Max(Point - 1, 0)].Location;
                Vector3 ToCamera = CameraPosition - ActivePoint.Location;
                if (ToCamera.LengthSquared() > 0f)
                {
                    ToCamera.Normalize();
                }

                Vector3 Right = CameraRight;
                if (Along.LengthSquared() > 0f)
                {
                    Right = Vector3.Normalize(Along);
                }

                Vector3 Across = GetNormalizedCross(ToCamera, Right);
                float BitangentSide = 1f;
                if (Vector3.Dot(Vector3.Cross(ToCamera, Right), Across) < 0f)
                {
                    BitangentSide = -1f;
                }

                SceneryParticleVertex TrailVertex = new SceneryParticleVertex();
                TrailVertex.Position = ActivePoint.Location + Across * ActivePoint.Width * (Corner.Y - 0.5f);
                TrailVertex.Normal = ToCamera;
                TrailVertex.Tangent = new Vector4(Right, BitangentSide);
                TrailVertex.TextureCoordinate = new Vector2(TextureTile * Point / QuadCount, Corner.Y);
                TrailVertex.SecondTextureCoordinate = TrailVertex.TextureCoordinate;
                TrailVertex.Color = ActivePoint.Color;
                ArrayVertex[FirstVertex + C] = TrailVertex;
            }
        }

        /// <summary>
        /// The sprite's directions of increasing U and V: the camera's right and down turned by the particle's rotation,
        /// the motion for a Velocity sprite, or the lock axes, which follow the component when its emitter keeps its particles in its space.
        /// </summary>
        private void GetSpriteAxes(SceneryParticleSystem ActiveSystem, SceneryParticleEmitterTemplate Emitter, SceneryParticle ActiveParticle, Vector3 Velocity, Vector3 ToCamera,
            out Vector3 Right, out Vector3 Down)
        {
            Right = CameraRight;
            Down = -CameraUp;
            if (Emitter.ScreenAlignment == SceneryParticleEmitterTemplate.ScreenAlignments.Velocity)
            {
                if (Velocity.LengthSquared() > 0f)
                {
                    Down = -Vector3.Normalize(Velocity);
                    Right = GetNormalizedCross(ToCamera, Down);
                }

                return;
            }

            switch (Emitter.LockAxis)
            {
                case SceneryParticleEmitterTemplate.LockAxes.X:
                case SceneryParticleEmitterTemplate.LockAxes.NegativeX:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, 0f, 1f));
                    Right = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, 1f, 0f));
                    break;

                case SceneryParticleEmitterTemplate.LockAxes.Y:
                case SceneryParticleEmitterTemplate.LockAxes.NegativeY:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, 0f, 1f));
                    Right = GetLockDirection(ActiveSystem, Emitter, new Vector3(-1f, 0f, 0f));
                    break;

                case SceneryParticleEmitterTemplate.LockAxes.Z:
                case SceneryParticleEmitterTemplate.LockAxes.NegativeZ:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(1f, 0f, 0f));
                    Right = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, -1f, 0f));
                    break;

                case SceneryParticleEmitterTemplate.LockAxes.RotateX:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(1f, 0f, 0f));
                    Right = GetNormalizedCross(ToCamera, Down);
                    return;

                case SceneryParticleEmitterTemplate.LockAxes.RotateY:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, 1f, 0f));
                    Right = GetNormalizedCross(ToCamera, Down);
                    return;

                case SceneryParticleEmitterTemplate.LockAxes.RotateZ:
                    Down = GetLockDirection(ActiveSystem, Emitter, new Vector3(0f, 0f, -1f));
                    Right = GetNormalizedCross(ToCamera, Down);
                    return;
            }

            float Sine = MathF.Sin(ActiveParticle.Rotation);
            float Cosine = MathF.Cos(ActiveParticle.Rotation);
            Vector3 TurnedRight = Right * Cosine + Down * Sine;
            Vector3 TurnedDown = Down * Cosine - Right * Sine;
            Right = TurnedRight;
            Down = TurnedDown;
        }

        private static Vector3 GetLockDirection(SceneryParticleSystem ActiveSystem, SceneryParticleEmitterTemplate Emitter, Vector3 UnrealDirection)
        {
            Vector3 Direction = UnrealDirection;
            if (Emitter.UseLocalSpace)
            {
                Direction = Vector3.TransformNormal(UnrealDirection, ActiveSystem.ComponentToWorld);
            }

            Vector3 SceneryDirection = ToScenery(Direction);
            if (SceneryDirection.LengthSquared() > 0f)
            {
                SceneryDirection.Normalize();
            }

            return SceneryDirection;
        }

        /// <summary>
        /// The cross product as a right-handed view frame gives it, whatever side the scenery's space turns to.
        /// </summary>
        private Vector3 GetCross(Vector3 FirstDirection, Vector3 SecondDirection)
        {
            return Vector3.Cross(FirstDirection, SecondDirection) * Handedness;
        }

        /// <summary>
        /// The unit cross product, or the camera's right when the two directions are parallel.
        /// </summary>
        private Vector3 GetNormalizedCross(Vector3 FirstDirection, Vector3 SecondDirection)
        {
            Vector3 Cross = GetCross(FirstDirection, SecondDirection);
            if (Cross.LengthSquared() < MinCrossLengthSquared)
            {
                return CameraRight;
            }

            return Vector3.Normalize(Cross);
        }

        /// <summary>
        /// The texture coordinate of a sprite's corner, going around it from the top left.
        /// </summary>
        private static Vector2 GetCorner(int CornerIndex)
        {
            switch (CornerIndex)
            {
                case 0:
                    return new Vector2(0f, 0f);

                case 1:
                    return new Vector2(1f, 0f);

                case 2:
                    return new Vector2(1f, 1f);

                default:
                    return new Vector2(0f, 1f);
            }
        }

        /// <summary>
        /// A point or direction of Unreal's Z-up space in the scenery's axes, which swap Y and Z.
        /// </summary>
        private static Vector3 ToScenery(Vector3 UnrealVector)
        {
            return new Vector3(UnrealVector.X, UnrealVector.Z, UnrealVector.Y);
        }
    }
}
