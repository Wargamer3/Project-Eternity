using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hangs the rope bridges between the islands of a floor in the open sky: posts on both rims, and one span of planks after the other along the ground that bears people there.
    public sealed class BridgeLayout
    {
        const float SpanLength = 1.5f * PracticeMath.UnitsPerMeter;
        const string PostsName = "Rope Bridge Posts";
        static readonly string[] ArraySpanName = new string[] { "Rope Bridge Span A", "Rope Bridge Span B" };
        // The posts stand this far inside the rim at least, in meters, over the whole width of the bridge.
        const float PostInside = 0.9f;
        // How finely the rim is looked for.
        const float RimStep = 4f;
        // The planks lie this much over the ground, whose grass and earth would show between them.
        const float PlankLift = 0.7f;

        readonly SkyLand Sky;
        readonly DungeonFloor Floor;

        public BridgeLayout(SkyLand Sky, DungeonFloor Floor)
        {
            this.Sky = Sky;
            this.Floor = Floor;
        }

        // The islands and the rooms go in the same order. The heights are over the ground, as those of everything a room holds.
        public void AddTo(List<DungeonRoomLayout> ListRoom)
        {
            for (int B = 0; B < Sky.Chain.ListBridge.Count; B++)
            {
                SkyBridge Bridge = Sky.Chain.ListBridge[B];
                DungeonRoomLayout FirstRoom = ListRoom[Sky.Chain.ListIsland.IndexOf(Bridge.First)];
                DungeonRoomLayout SecondRoom = ListRoom[Sky.Chain.ListIsland.IndexOf(Bridge.Second)];
                Vector2 Along = new Vector2(0f, 1f);
                Vector2 Start = new Vector2(Bridge.Cells.Center.X, Bridge.Cells.Top) * DungeonKit.CellSize;
                if (Bridge.GoesAlongX)
                {
                    Along = new Vector2(1f, 0f);
                    Start = new Vector2(Bridge.Cells.Left, Bridge.Cells.Center.Y) * DungeonKit.CellSize;
                }

                float Length = Bridge.GetLength() * DungeonKit.CellSize;
                float FirstPost = GetPostPlace(Start, Along, Length);
                float LastPost = Length - GetPostPlace(Start + Along * Length, -Along, Length);
                // A whole number of spans: what is missing goes further onto both islands.
                int SpanCount = Convert.ToInt32(MathF.Ceiling((LastPost - FirstPost) / SpanLength));
                FirstPost -= (SpanCount * SpanLength - LastPost + FirstPost) * 0.5f;
                LastPost = FirstPost + SpanCount * SpanLength;
                FirstRoom.ListFurniture.Add(CreatePosts(Start + Along * FirstPost, Along));
                SecondRoom.ListFurniture.Add(CreatePosts(Start + Along * LastPost, -Along));
                for (int S = 0; S < SpanCount; S++)
                {
                    DungeonRoomLayout NearRoom = FirstRoom;
                    if (S * 2 >= SpanCount)
                    {
                        NearRoom = SecondRoom;
                    }

                    NearRoom.ListFurniture.Add(CreateSpan(Start + Along * (FirstPost + S * SpanLength), Along, ArraySpanName[Floor.VisualHash(B, S) % ArraySpanName.Length]));
                }
            }
        }

        // How far from the end of the bridge the last ground is that holds both posts.
        float GetPostPlace(Vector2 End, Vector2 Outward, float Length)
        {
            Vector2 Side = new Vector2(-Outward.Y, Outward.X) * (SkyBridge.Width * 0.5f * DungeonKit.CellSize);
            float Place = 0f;
            while (Place < Length && IsFirm(End + Outward * (Place + RimStep) + Side) && IsFirm(End + Outward * (Place + RimStep) - Side))
            {
                Place += RimStep;
            }

            return Place;
        }

        bool IsFirm(Vector2 Point)
        {
            return Sky.GetInside(Point.X, Point.Y) >= PostInside;
        }

        static FurnitureItem CreatePosts(Vector2 Place, Vector2 Outward)
        {
            FurnitureItem Posts = BuildPlan.MakeFurniture(PostsName, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Posts.Position = new Vector3(Place, 0f);
            Posts.Angle = DungeonKit.GetAngle(Outward);
            return Posts;
        }

        // The span leans from the height of the ground at its start to the one at its end.
        FurnitureItem CreateSpan(Vector2 Start, Vector2 Along, string Name)
        {
            FurnitureItem Span = BuildPlan.MakeFurniture(Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Vector2 End = Start + Along * SpanLength;
            float StartHeight = Sky.GetHeight(Start.X, Start.Y);
            float EndHeight = Sky.GetHeight(End.X, End.Y);
            float Rise = MathF.Atan2(EndHeight - StartHeight, SpanLength);
            // A piece leans around the middle of its height, which moves its planks.
            float Pivot = Span.Height * 0.5f;
            Vector2 Middle = (Start + End) * 0.5f - Along * Pivot * MathF.Sin(Rise);
            float Height = (StartHeight + EndHeight) * 0.5f + PlankLift - Pivot * (1f - MathF.Cos(Rise));
            Span.Position = new Vector3(Middle, Height - Sky.GetHeight(Middle.X, Middle.Y));
            Span.Angle = DungeonKit.GetAngle(Along);
            Span.Pitch = -Rise;
            return Span;
        }
    }
}
