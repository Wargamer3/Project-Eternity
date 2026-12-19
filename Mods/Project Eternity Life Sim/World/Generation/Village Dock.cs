using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class VillageDock
    {
        internal const string Name = "Village Dock";
        internal const string Deck = "Content/Life Sim/Assets/Models/Shoreline/Dock Deck.glb";
        const string Railing = "Content/Life Sim/Assets/Models/Shoreline/Dock Railing.glb";
        internal const string Support = "Content/Life Sim/Assets/Models/Shoreline/Dock Support 01.glb";
        internal const float Meter = PracticeMath.UnitsPerMeter;
        internal const float DeckTop = 0.10f;
        internal const float DeckLength = 4.13476f;
        const float DeckOverlap = 1.25f;
        internal const float Length = DeckLength * 2f - DeckOverlap;
        internal const float HalfWidth = 1.23f;

        internal static readonly BoundingBox DeckBounds;
        internal static readonly BoundingBox WalkBounds;
        static readonly BoundingBox RailingBounds;
        internal static readonly BoundingBox SupportBounds;

        internal readonly List<BuildingItem> Buildings;

        static VillageDock()
        {
            DeckBounds = new BoundingBox(new Vector3(-2.45597f, -0.06972f, -0.08176f), new Vector3(0.02323f, 0.1214f, 4.053f));
            WalkBounds = new BoundingBox(new Vector3(-2.393f, DeckBounds.Min.Y, DeckBounds.Min.Z), new Vector3(-0.04f, DeckTop, DeckBounds.Max.Z));
            RailingBounds = new BoundingBox(new Vector3(-0.04588f, -0.10335f, -0.69131f), new Vector3(0.04887f, 0.92057f, 0.70682f));
            SupportBounds = new BoundingBox(new Vector3(-3.55334f, -2.27257f, -0.21541f), new Vector3(3.55334f, 2.27257f, 0.21541f));
        }

        internal VillageDock()
        {
            Buildings = new List<BuildingItem>();
        }

        internal bool Build()
        {
            string Base = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(Base, Deck)) || !File.Exists(Path.Combine(Base, Railing)) || !File.Exists(Path.Combine(Base, Support)))
            {
                return false;
            }

            float CenterX = (DeckBounds.Min.X + DeckBounds.Max.X) * 0.5f;
            Add(Deck, DeckBounds, new Vector3(-CenterX, -DeckTop, -DeckBounds.Min.Z), 0f, BuildingKind.Floor);
            // The two uneven ends overlap with the outer section turned around.
            Add(Deck, DeckBounds, new Vector3(CenterX, -DeckTop + 0.012f, Length + DeckBounds.Min.Z), MathHelper.Pi, BuildingKind.Floor);

            // Leave the shore end clear. The rails run just inside the long edges of the deck.
            float RailSpan = RailingBounds.Max.Z - RailingBounds.Min.Z;
            for (int R = 0; R < 5; R++)
            {
                float RailZ = Length - (R + 1) * RailSpan - RailingBounds.Min.Z;
                Add(Railing, RailingBounds, new Vector3(-1.14f, 0.075f, RailZ), 0f, BuildingKind.Wall);
                Add(Railing, RailingBounds, new Vector3(1.14f, 0.075f, RailZ), 0f, BuildingKind.Wall);
            }
            Add(Railing, RailingBounds, new Vector3(-0.48f, 0.075f, Length - 0.12f), -MathHelper.PiOver2, BuildingKind.Wall);
            Add(Railing, RailingBounds, new Vector3(0.48f, 0.075f, Length - 0.12f), -MathHelper.PiOver2, BuildingKind.Wall);

            // The source frames run with the deck; their feet reach the bed below it.
            float SupportY = -DeckTop + DeckBounds.Min.Y - SupportBounds.Max.Y;
            float SupportZ = Length - 3.63f;
            Add(Support, SupportBounds, new Vector3(-0.84f, SupportY, SupportZ), MathHelper.PiOver2, BuildingKind.Floor);
            Add(Support, SupportBounds, new Vector3(0.84f, SupportY, SupportZ), MathHelper.PiOver2, BuildingKind.Floor);
            return true;
        }

        void Add(string Model, BoundingBox Bounds, Vector3 Origin, float Angle, BuildingKind Kind)
        {
            BuildingItem Piece = new BuildingItem();
            Piece.Kind = Kind;
            Piece.FitModel(Model, Origin, Bounds.Min, Bounds.Max, Angle, new Vector3(0.57f, 0.49f, 0.36f));
            Buildings.Add(Piece);
        }
    }
}

