namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell does for the breath of the creatures it affects.
    public sealed class SpellBreathGift
    {
        // They need no air at all, as one in a bubble of it.
        public bool GivesAir;
        public bool GivesWaterBreath;
        // They float: the water never goes over their head.
        public bool KeepsAfloat;
        // How many more rounds they hold their breath.
        public int AddedRounds;
        // A critical hit doesn't take their breath away.
        public bool KeepsBreathWhenHit;
        // The rounds of air the words of a spell let out. 0 for all of them.
        public int SpokenRounds;

        public SpellBreathGift()
        {
        }
    }
}
