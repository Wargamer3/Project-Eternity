namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light a spell sheds or takes away while it lasts: around each creature it affects, or over its zones.
    // Bright light sheds dim light to twice its radius. Magical darkness keeps out the light of the world and the magical light of its rank or lower.
    public class SpellLight
    {
        public enum LightChanges : byte { ShedsBrightLight, DimsBrightLight, MagicalDarkness }

        public readonly LightChanges LightChange;
        // The radius of the light around each creature the spell affects. 0 for the light of the spell's zones.
        public readonly int RadiusFeet;
        // Creatures with darkvision, but not greater darkvision, treat targets seen through the darkness as concealed.
        public readonly bool ConcealsFromDarkvision;
        // It shines through magical darkness of its own rank too.
        public bool OvercomesOwnRank;

        public SpellLight(LightChanges LightChange, int RadiusFeet, bool ConcealsFromDarkvision)
        {
            this.LightChange = LightChange;
            this.RadiusFeet = RadiusFeet;
            this.ConcealsFromDarkvision = ConcealsFromDarkvision;
        }

        // True for magical darkness and for a spell that dims bright light: both are magical darkness that overcomes the magical light of their rank or lower.
        public bool IsDarkness()
        {
            return LightChange != LightChanges.ShedsBrightLight;
        }
    }
}
