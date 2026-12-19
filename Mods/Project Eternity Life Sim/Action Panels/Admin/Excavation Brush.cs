using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ExcavationBrush
    {
        // Craters and tunnels. Caverns reach TerrainDigging.MaxRadius.
        internal const float MaxTunnelRadius = 64f;
        // The smallest cavern, 3 m across its middle.
        internal const float MinCavernRadius = 96f;
        // A tunnel's flat floor lies this share of its radius under the axis.
        const float TunnelFloorShare = .7f;
        // A cavern is lower than wide, with a flat floor this share of its height under the middle.
        const float CavernHeightShare = .6f;
        const float CavernFloorShare = .7f;

        internal MapInfo EntranceChunk { get; private set; }
        Vector3 EntranceFeet;
        // Picks the cavern's rooms. The preview and the click use the same one; each dug cavern moves to the next.
        int CavernSeed = 1;

        // The walking body is a cylinder standing on the flat floor. Its top corners must fit inside the round bore.
        internal static float WalkingRadius()
        {
            float BodyHeight = PhysicsManager.CharacterLength + PhysicsManager.CharacterMargin * 2f;
            float SquaredBodyRadius = PhysicsManager.CharacterRadius * PhysicsManager.CharacterRadius;
            float Radius = PhysicsManager.CharacterRadius;
            float TopAboveAxis = BodyHeight - Radius * TunnelFloorShare;
            while (SquaredBodyRadius + TopAboveAxis * TopAboveAxis > Radius * Radius)
            {
                Radius += 1f;
                TopAboveAxis = BodyHeight - Radius * TunnelFloorShare;
            }

            return Radius + 2f;
        }

        // The bore a brush digs between the two points, in the frame they are given in.
        internal static TerrainCut CreateCut(Vector3 Start, Vector3 End, float Radius, TerrainStroke Tool)
        {
            TerrainCut Cut = new TerrainCut();
            Cut.Start = Start;
            Cut.End = End;
            Cut.Radius = Radius;
            Cut.HeightShare = GetHeightShare(Tool);
            Cut.FloorShare = GetFloorShare(Tool);
            return Cut;
        }

        static float GetHeightShare(TerrainStroke Tool)
        {
            if (Tool == TerrainStroke.Cavern)
            {
                return CavernHeightShare;
            }
            return 1f;
        }

        static float GetFloorShare(TerrainStroke Tool)
        {
            if (Tool == TerrainStroke.Tunnel)
            {
                return TunnelFloorShare;
            }
            if (Tool == TerrainStroke.Cavern)
            {
                return CavernFloorShare;
            }
            return 1f;
        }

        static float GetFloorDepth(TerrainStroke Tool, float Radius)
        {
            return Radius * GetHeightShare(Tool) * GetFloorShare(Tool);
        }

        internal void Cancel()
        {
            EntranceChunk = null;
        }

        void Shape(TerrainStroke Tool, ChunkSurfaceHit Hit, float Radius, out Vector3 Start, out Vector3 End)
        {
            Start = Hit.WorldPosition;
            End = Start;
            if (Tool == TerrainStroke.Tunnel)
            {
                if (EntranceChunk != null)
                {
                    Start = ChunkOrigin.Shift(EntranceChunk) + EntranceFeet;
                }
                // Keep the floor at the elevation clicked at the mouth, even when aiming at the hilltop.
                Start.Y += GetFloorDepth(Tool, Radius);
                End.Y = Start.Y;
            }
        }

        internal string Click(TerrainStroke Tool, ChunkSurfaceHit Hit, float Radius, Matrix View, WorldEditHistory History)
        {
            if (Hit.Chunk.Heights == null || Hit.Chunk.Kind != GroundKind.Heightmap)
            {
                return "Choose heightmap terrain.";
            }
            if (Tool == TerrainStroke.Cavern)
            {
                Vector3 CavernShift = ChunkOrigin.Shift(Hit.Chunk);
                List<TerrainCut> ListCavernCut = CavernPlan.CreateCuts(Hit, Radius, View, CavernSeed);
                foreach (TerrainCut CavernCut in ListCavernCut)
                {
                    CavernCut.Start -= CavernShift;
                    CavernCut.End -= CavernShift;
                }
                if (new ExcavationEdit(History, Hit.Chunk, ListCavernCut, Tool).Switch())
                {
                    CavernSeed++;
                }
                return TerrainDigging.Status;
            }
            if (Tool == TerrainStroke.Tunnel && EntranceChunk == null)
            {
                EntranceChunk = Hit.Chunk;
                EntranceFeet = Hit.LocalPosition;
                return "Click inside the hillside to set the length. Esc cancels.";
            }
            Shape(Tool, Hit, Radius, out Vector3 Start, out Vector3 End);
            MapInfo Origin = Hit.Chunk;
            if (EntranceChunk != null)
            {
                Origin = EntranceChunk;
                if (Vector3.DistanceSquared(Start, End) < 1f)
                {
                    return "Move the endpoint away from the entrance.";
                }
            }
            Vector3 Shift = ChunkOrigin.Shift(Origin);
            ExcavationEdit Edit = new ExcavationEdit(History, Origin, Start - Shift, End - Shift, Radius, Tool);
            if (Edit.Switch())
            {
                Cancel();
            }
            return TerrainDigging.Status;
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Rectangle View, Matrix Projection, Matrix Camera, TerrainStroke Tool, ChunkSurfaceHit Hit, float Radius)
        {
            Color Ink = new Color(117, 240, 188);
            if (Hit.Chunk.Kind != GroundKind.Heightmap)
            {
                Ink = new Color(255, 128, 105);
            }
            if (Tool == TerrainStroke.Cavern)
            {
                // The passage as bores, the rooms by the outline of their floor and their widest ring, which show the chamber's uneven walls.
                foreach (TerrainCut CavernCut in CavernPlan.CreateCuts(Hit, Radius, Camera, CavernSeed))
                {
                    if (CavernCut.HeightShare < 1f)
                    {
                        float FloorRadius = CavernCut.Radius * MathF.Sqrt(1f - CavernCut.FloorShare * CavernCut.FloorShare);
                        DrawRing(Batch, Pane, View, Projection, Camera, CavernCut.Start, CavernCut.End, CavernCut.Radius, Ink);
                        DrawRing(Batch, Pane, View, Projection, Camera, CavernCut.Start - Vector3.Up * CavernCut.GetFloorDepth(), CavernCut.End - Vector3.Up * CavernCut.GetFloorDepth(), FloorRadius, Ink);
                    }
                    else
                    {
                        DrawBore(Batch, Pane, View, Projection, Camera, CavernCut, Ink);
                    }
                }
                return;
            }
            Shape(Tool, Hit, Radius, out Vector3 Start, out Vector3 End);
            if ((End - Start).LengthSquared() > TerrainDigging.MaxLength * TerrainDigging.MaxLength)
            {
                Ink = new Color(255, 128, 105);
            }
            DrawBore(Batch, Pane, View, Projection, Camera, CreateCut(Start, End, Radius, Tool), Ink);
        }

        // A level outline around the segment between Start and End, Radius away from it.
        static void DrawRing(CustomSpriteBatch Batch, Viewport Pane, Rectangle View, Matrix Projection, Matrix Camera, Vector3 Start, Vector3 End, float Radius, Color Ink)
        {
            Vector3 Axis = End - Start;
            if (Axis.LengthSquared() < .01f)
            {
                Arc(Batch, Pane, View, Projection, Camera, Start, Vector3.Right, Vector3.Backward, Radius, MathHelper.TwoPi, Ink);
                return;
            }
            Axis.Normalize();
            Vector3 Across = Vector3.Cross(Axis, Vector3.Up);
            Line(Batch, Pane, View, Projection, Camera, Start + Across * Radius, End + Across * Radius, Ink);
            Line(Batch, Pane, View, Projection, Camera, Start - Across * Radius, End - Across * Radius, Ink);
            Arc(Batch, Pane, View, Projection, Camera, Start, Across, -Axis, Radius, MathHelper.Pi, Ink);
            Arc(Batch, Pane, View, Projection, Camera, End, -Across, Axis, Radius, MathHelper.Pi, Ink);
        }

        static void DrawBore(CustomSpriteBatch Batch, Viewport Pane, Rectangle View, Matrix Projection, Matrix Camera, TerrainCut Cut, Color Ink)
        {
            Vector3 Start = Cut.Start;
            Vector3 End = Cut.End;
            float Radius = Cut.Radius;
            Vector3 Axis = End - Start;
            Vector3 Upright = Vector3.Up * Cut.HeightShare;
            if (Axis.LengthSquared() < .01f)
            {
                Arc(Batch, Pane, View, Projection, Camera, Start, Vector3.Right, Upright, Radius, MathHelper.TwoPi, Ink);
                Arc(Batch, Pane, View, Projection, Camera, Start, Vector3.Backward, Upright, Radius, MathHelper.TwoPi, Ink);
                Arc(Batch, Pane, View, Projection, Camera, Start, Vector3.Right, Vector3.Backward, Radius, MathHelper.TwoPi, Ink);
                float FloorShare = Cut.FloorShare;
                if (FloorShare < 1f)
                {
                    float FloorRadius = Radius * MathF.Sqrt(1f - FloorShare * FloorShare);
                    Arc(Batch, Pane, View, Projection, Camera, Start - Vector3.Up * Cut.GetFloorDepth(), Vector3.Right, Vector3.Backward, FloorRadius, MathHelper.TwoPi, Ink);
                }
                return;
            }
            Axis.Normalize();
            Vector3 Across = Vector3.Normalize(Vector3.Cross(Axis, Vector3.Up));
            Arc(Batch, Pane, View, Projection, Camera, Start, Across, Upright, Radius, MathHelper.TwoPi, Ink);
            Arc(Batch, Pane, View, Projection, Camera, End, Across, Upright, Radius, MathHelper.TwoPi, Ink);
            for (int R = 0; R < 4; R++)
            {
                float Angle = MathHelper.PiOver2 * R;
                Vector3 Radial = Across * MathF.Cos(Angle) + Upright * MathF.Sin(Angle);
                Line(Batch, Pane, View, Projection, Camera, Start + Radial * Radius, End + Radial * Radius, Ink);
                Arc(Batch, Pane, View, Projection, Camera, Start, Radial, -Axis, Radius, MathHelper.PiOver2, Ink);
                Arc(Batch, Pane, View, Projection, Camera, End, Radial, Axis, Radius, MathHelper.PiOver2, Ink);
            }
        }

        static void Arc(CustomSpriteBatch Batch, Viewport Pane, Rectangle View, Matrix Lens, Matrix Camera, Vector3 Center, Vector3 Side, Vector3 Up, float Radius, float Sweep, Color Ink)
        {
            int Segments = Convert.ToInt32(MathF.Ceiling(Sweep * 6f));
            Vector3 Previous = Center + Side * Radius;
            for (int S = 1; S <= Segments; S++)
            {
                float Angle = Sweep * S / Segments;
                Vector3 Next = Center + (Side * MathF.Cos(Angle) + Up * MathF.Sin(Angle)) * Radius;
                Line(Batch, Pane, View, Lens, Camera, Previous, Next, Ink);
                Previous = Next;
            }
        }

        static void Line(CustomSpriteBatch Batch, Viewport Pane, Rectangle View, Matrix Lens, Matrix Camera, Vector3 A, Vector3 B, Color Ink)
        {
            Vector3 Start = Pane.Project(WorldAnchor.Render(A), Lens, Camera, Matrix.Identity);
            Vector3 End = Pane.Project(WorldAnchor.Render(B), Lens, Camera, Matrix.Identity);
            Vector2 From = new Vector2(Start.X, Start.Y);
            Vector2 To = new Vector2(End.X, End.Y);
            if (Start.Z <= 0f || Start.Z >= 1f || End.Z <= 0f || End.Z >= 1f || !View.Contains(From) || !View.Contains(To))
            {
                return;
            }
            Vector2 Delta = To - From;
            Batch.Draw(GameScreen.sprPixel, From, null, Ink, MathF.Atan2(Delta.Y, Delta.X), Vector2.Zero, new Vector2(Delta.Length() + 1f, 2f), SpriteEffects.None, 0f);
        }
    }
}
