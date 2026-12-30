using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a dungeon sounds like: a loop under everything, named after its theme or after what is heard under the open sky, what is heard now and then from afar, its fires and its water. The loops are sounds of
    // Content/SFX/Life Sim/Ambience, and the rest effects of Content/Animations/Life Sim/Ambience.
    public static class DungeonSounds
    {
        public const string Folder = "Ambience/";
        public const string GateRising = "Gate Rising";
        public const string ChestOpening = "Chest Opening";
        private const string LoopRoot = "Content/SFX/Life Sim/Ambience/";
        private const string SmallFire = "Torch";
        private const string LargeFire = "Hearth";
        private const string RunningWater = "Fountain";
        private const float SmallFireMeters = 8f;
        private const float LargeFireMeters = 12f;
        private const float WaterMeters = 13f;

        public static string GetLoopPath(string LoopName)
        {
            return LoopRoot + LoopName + ".wav";
        }

        // What is heard from afar there: one of its takes each time.
        public static string GetDistantName(DungeonTheme Theme)
        {
            return WorldBursts.GetVariantName(Folder + Theme.Name + " Distant");
        }

        // The pieces that burn crackle. A candle makes no sound.
        public static void GiveSounds(List<FurnitureItem> ListFurniture)
        {
            foreach (FurnitureItem Piece in ListFurniture)
            {
                CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
                if (Card == null || Card.FireAnimation == null)
                {
                    continue;
                }

                switch (Card.FireAnimation)
                {
                    case "Hearthvale Brazier Fire":
                    case "Hearthvale Torch Flame":
                        GiveLoop(Piece, SmallFire, SmallFireMeters);
                        break;

                    case "Hearthvale Campfire Fire":
                    case "Hearthvale Hearth Fire":
                    case "Tavern Fire":
                        GiveLoop(Piece, LargeFire, LargeFireMeters);
                        break;
                }
            }
        }

        public static void GiveWater(FurnitureItem Fountain, bool IsDry)
        {
            if (IsDry)
            {
                Fountain.SoundFile = string.Empty;
            }
            else
            {
                GiveLoop(Fountain, RunningWater, WaterMeters);
            }
        }

        private static void GiveLoop(FurnitureItem Piece, string LoopName, float Meters)
        {
            Piece.SoundFile = GetLoopPath(LoopName);
            Piece.SoundRadius = Meters * PracticeMath.UnitsPerMeter;
        }

        // WorldPoint: its height last.
        public static void Show(string EffectName, Vector3 WorldPoint)
        {
            WorldBursts.Add(WorldBursts.GetVariantName(Folder + EffectName), new Vector3(WorldPoint.X, WorldPoint.Z, WorldPoint.Y));
        }
    }
}
