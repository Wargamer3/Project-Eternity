using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A deployable standing on the arena ground for its team. Its model and collision are a loose piece of furniture of the chunk,
    // so the world draws it and bodies bump into it like any other piece. A wall or a jump pad also leaves a world marker, which the
    // bots see and plan their paths with.
    public sealed class ArenaPlacedDeployable
    {
        public readonly ArenaDeployable Deployable;
        public readonly ArenaTeam Team;
        public readonly MapInfo Chunk;
        public readonly FurnitureItem Piece;
        // Null for the kinds the bots do not plan their paths around or across.
        public readonly WorldMarker Marker;
        public int HitPoints;
        public double PulseRemaining;
        public double LifetimeRemaining;

        public ArenaPlacedDeployable(ArenaDeployable Deployable, ArenaTeam Team, MapInfo Chunk, Vector3 Feet, float Yaw, string MarkerName)
        {
            this.Deployable = Deployable;
            this.Team = Team;
            this.Chunk = Chunk;
            HitPoints = Deployable.HitPoints;
            PulseRemaining = 0d;
            LifetimeRemaining = Deployable.LifetimeSeconds;

            Piece = new FurnitureItem();
            Piece.Width = Deployable.WidthMeters * PracticeMath.UnitsPerMeter;
            Piece.Length = Deployable.LengthMeters * PracticeMath.UnitsPerMeter;
            Piece.Height = Deployable.HeightMeters * PracticeMath.UnitsPerMeter;
            // A piece's length runs along its facing when its angle is the opposite of the body's yaw.
            Piece.Angle = -Yaw;
            Piece.Position = Feet;
            Piece.Model = Deployable.ModelPath;
            Piece.ModelMeters = Deployable.ModelHeight;
            Piece.Swatch = new Vector3(0.55f, 0.45f, 0.35f);
            if (!Deployable.IsSolid())
            {
                Piece.Kind = BoxKind.Passable;
            }

            Marker = null;
            if (Deployable.Kind == ArenaDeployable.Kinds.Wall)
            {
                Marker = new WorldMarker();
                Marker.Kind = WorldMarkerKind.Obstacle;
                Marker.CutRadius = Math.Max(Piece.Width, Piece.Length) * 0.5f + PhysicsManager.CharacterRadius;
            }
            else if (Deployable.Kind == ArenaDeployable.Kinds.JumpPad)
            {
                Marker = new WorldMarker();
                Marker.Kind = WorldMarkerKind.Object;
                Marker.HasTraversal = true;
                Marker.TraversalKind = Traversal.JumpPad;
                Marker.TraversalEnd = Feet + new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f) * Piece.Length * 2f;
            }

            if (Marker != null)
            {
                Marker.Name = MarkerName;
                Marker.Tag = Deployable.Name;
                Marker.LocalPosition = Feet;
            }
        }

        public bool IsDestroyed()
        {
            return Deployable.HitPoints > 0 && HitPoints <= 0;
        }

        public bool CanBeStruck()
        {
            return Deployable.HitPoints > 0;
        }

        // Where it stands in the whole world, like ArenaGround.GetWorldPosition for a body.
        public Vector3 GetWorldPosition()
        {
            Vector3 Shift = ChunkOrigin.Shift(Chunk);
            return new Vector3(Piece.Position.X + Shift.X, Piece.Position.Y + Shift.Z, Piece.Position.Z);
        }

        // How far from its center a swing reaches it.
        public float GetRadius()
        {
            return Math.Max(Piece.Width, Piece.Length) * 0.5f;
        }

        // Whether the body stands on its footprint, or close above it.
        public bool IsUnder(PlayerCharacter Body)
        {
            Vector3 Shift = ChunkOrigin.Shift(Chunk);
            Vector3 BodyPosition = ArenaGround.GetWorldPosition(Body);
            float LocalX = BodyPosition.X - Shift.X;
            float LocalY = BodyPosition.Y - Shift.Z;
            float Above = BodyPosition.Z - Piece.Position.Z;
            return Piece.Body.FootprintContains(LocalX, LocalY) && Above > -PracticeMath.UnitsPerMeter && Above < Piece.Height + PracticeMath.UnitsPerMeter;
        }

        // Whether the body stands within the reach of its range, measured on the ground.
        public bool IsInRange(PlayerCharacter Body)
        {
            Vector3 Offset = ArenaGround.GetWorldPosition(Body) - GetWorldPosition();
            float Range = Deployable.GetRangeUnits();
            return Offset.X * Offset.X + Offset.Y * Offset.Y <= Range * Range && Math.Abs(Offset.Z) <= Range + PhysicsManager.CharacterLength;
        }

        public float GetDistanceSquared(PlayerCharacter Body)
        {
            Vector3 Offset = ArenaGround.GetWorldPosition(Body) - GetWorldPosition();
            return Offset.X * Offset.X + Offset.Y * Offset.Y;
        }
    }
}
