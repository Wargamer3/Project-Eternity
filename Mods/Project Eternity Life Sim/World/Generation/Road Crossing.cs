using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal interface ICrossingTerrain
    {
        bool CrossingSample(Vector2 Site, out float Ground, out float Surface);
    }

    internal sealed class RoadCrossing
    {
        internal enum CrossingKinds { Automatic, Bridge, Ford }

        internal const float MaximumFordDepth = 8f;
        internal const float MaximumSpan = 24f * PracticeMath.UnitsPerMeter;
        internal readonly Vector2 Start;
        internal readonly Vector2 End;
        internal readonly CrossingKinds Kind;
        internal readonly float DeckLevel;
        internal readonly BoxVolume Footprint;

        internal RoadCrossing(Vector2 Start, Vector2 End, CrossingKinds Kind, float DeckLevel)
        {
            this.Start = Start;
            this.End = End;
            this.Kind = Kind;
            this.DeckLevel = DeckLevel;
            Footprint = new BoxVolume();
            Footprint.Position = new Vector3((Start + End) * 0.5f, 0f);
            Footprint.Angle = MathF.Atan2(Start.X - End.X, End.Y - Start.Y);
            Footprint.Width = RoadTile.DirtWidth + 4f;
            Footprint.Length = Vector2.Distance(Start, End) + 4f;
        }

        internal static RoadCrossing Survey(ICrossingTerrain Terrain, Vector2 Start, Vector2 End, CrossingKinds Requested, bool BridgeDeckAvailable, out string Problem)
        {
            Problem = string.Empty;
            Vector2 Direction = Vector2.Normalize(End - Start);
            Vector2 Side = new Vector2(-Direction.Y, Direction.X);
            float Length = Vector2.Distance(Start, End);
            if (Length < 1f || Length > MaximumSpan + .01f)
            {
                Problem = "Choose two distinct banks within the maximum crossing span.";
                return null;
            }
            int Steps = Convert.ToInt32(Math.Ceiling(Length / 6f));
            float WetSpan = 0f;
            float HighestWater = float.NegativeInfinity;
            float HighestOceanCrest = Ocean.Level;
            float LowestBank = float.MaxValue;
            float MaximumDepth = 0f;
            bool Ford = true;
            // Survey both edges and the bed between them. All five lanes must cross one body of water.
            for (int L = -2; L <= 2; L++)
            {
                Vector2 Offset = Side * (L * RoadTile.DirtWidth * 0.25f);
                float PreviousGround = 0f;
                int WetSteps = 0;
                bool ReachedFarBank = false;
                for (int S = 0; S <= Steps; S++)
                {
                    Vector2 Site = Vector2.Lerp(Start, End, S / Convert.ToSingle(Steps)) + Offset;
                    if (!Terrain.CrossingSample(Site, out float Ground, out float Surface))
                    {
                        Problem = "The crossing leaves the map.";
                        return null;
                    }
                    float Depth = Surface - Ground;
                    if (S == 0 || S == Steps)
                    {
                        LowestBank = Math.Min(LowestBank, Ground);
                        if (Depth > 0f)
                        {
                            Problem = "Both banks must be dry across the full width.";
                            return null;
                        }
                    }
                    if (Depth > 0.2f)
                    {
                        if (ReachedFarBank || Depth > 80f)
                        {
                            Problem = "Cross one continuous channel at a supported depth.";
                            return null;
                        }
                        WetSteps++;
                        HighestWater = Math.Max(HighestWater, Surface);
                        HighestOceanCrest = Math.Max(HighestOceanCrest, Ocean.Level + Math.Max(0f, Ocean.Level - Ground) * Ocean.MaximumWaveDepthFraction);
                        MaximumDepth = Math.Max(MaximumDepth, Depth);
                    }
                    else if (WetSteps > 0)
                    {
                        ReachedFarBank = true;
                    }
                    if (S > 0 && Math.Abs(Ground - PreviousGround) > Length / Steps * 0.5f)
                    {
                        Ford = false;
                    }
                    PreviousGround = Ground;
                }
                if (WetSteps == 0)
                {
                    Problem = "Place the banks on opposite sides of the water.";
                    return null;
                }
                WetSpan = Math.Max(WetSpan, WetSteps * Length / Steps);
            }

            RoadCrossing Crossing;
            bool Wadeable = Ford && MaximumDepth <= MaximumFordDepth && WetSpan <= 96f;
            if (Requested == CrossingKinds.Ford && !Wadeable)
            {
                Problem = "The ford is too deep, wide or steep to wade. Use a bridge.";
                return null;
            }
            if (Requested != CrossingKinds.Bridge && Wadeable)
            {
                Crossing = new RoadCrossing(Start, End, RoadCrossing.CrossingKinds.Ford, 0f);
            }
            else
            {
                float DeckLevel = Math.Max(Math.Max(HighestWater + 4f, HighestOceanCrest + 1f), LowestBank);
                if (!BridgeDeckAvailable)
                {
                    Problem = "The dock deck or support model is missing.";
                    return null;
                }
                if (DeckLevel - LowestBank > 6f)
                {
                    Problem = "The deck needs a reachable landing on both banks.";
                    return null;
                }
                for (int L = -1; L <= 1; L++)
                {
                    Vector2 Offset = Side * (L * RoadTile.DirtWidth * 0.5f);
                    Terrain.CrossingSample(Start + Offset, out float Bank, out _);
                    float PreviousHeight = Math.Max(DeckLevel, Bank);
                    for (int S = 1; S <= Steps; S++)
                    {
                        Vector2 Site = Vector2.Lerp(Start, End, S / Convert.ToSingle(Steps)) + Offset;
                        Terrain.CrossingSample(Site, out float Ground, out _);
                        float Height = Math.Max(DeckLevel, Ground);
                        if (Math.Abs(Height - PreviousHeight) > 0.55f * Length / Steps)
                        {
                            Problem = "The bridge approach is too steep.";
                            return null;
                        }
                        PreviousHeight = Height;
                    }
                }
                Crossing = new RoadCrossing(Start, End, RoadCrossing.CrossingKinds.Bridge, DeckLevel);
            }
            return Crossing;
        }

        internal int SectionCount()
        {
            float SectionLength = 24f;
            if (Kind == CrossingKinds.Bridge)
            {
                SectionLength = VillageDock.DeckLength * VillageDock.Meter;
            }
            return Math.Max(1, Convert.ToInt32(Math.Ceiling(Vector2.Distance(Start, End) / SectionLength)));
        }

        internal BuildingItem CreateSection(Vector2 Center, Vector2 Delta, VillageTheme Theme, float GroundHeight)
        {
            if (Kind == CrossingKinds.Ford)
            {
                BuildingItem Bed = RoadTile.Create(Center, Delta, false, Theme);
                Bed.Interaction = "Ford";
                Bed.Position = new Vector3(Center, GroundHeight);
                return Bed;
            }

            BuildingItem Deck = new BuildingItem();
            Deck.Kind = BuildingKind.Floor;
            Deck.Interaction = "Bridge";
            BoundingBox Bounds = VillageDock.DeckBounds;
            Deck.FitModel(VillageDock.Deck, Vector3.Zero, Bounds.Min, Bounds.Max, Footprint.Angle, new Vector3(0.57f, 0.49f, 0.36f));
            Deck.Width = Footprint.Width;
            Deck.Length = Delta.Length() + 4f;
            Deck.Position = new Vector3(Center, DeckLevel - (VillageDock.DeckTop - Bounds.Min.Y) * VillageDock.Meter);
            return Deck;
        }

        internal BuildingItem CreateSupport(Vector2 Center, float Bed)
        {
            BuildingItem Support = new BuildingItem();
            Support.Kind = BuildingKind.Floor;
            BoundingBox Bounds = VillageDock.SupportBounds;
            Support.FitModel(VillageDock.Support, Vector3.Zero, Bounds.Min, Bounds.Max, Footprint.Angle, new Vector3(0.47f, 0.39f, 0.28f));
            Support.Width = Footprint.Width;
            Support.Length = 7f;
            Support.Height = DeckLevel - (VillageDock.DeckTop - VillageDock.DeckBounds.Min.Y) * VillageDock.Meter - Bed;
            Support.Position = new Vector3(Center, Bed);
            return Support;
        }
    }
}
