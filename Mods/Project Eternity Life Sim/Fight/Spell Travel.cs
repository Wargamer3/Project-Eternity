namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a spell takes its user outside an encounter, gathered from the effects of its Spell Cast moment, such as to a town within 100 miles.
    public sealed class SpellTravel
    {
        // 0 when the spell does not travel.
        public int MaxDistanceFeet;

        public bool IsRequested()
        {
            return MaxDistanceFeet > 0;
        }

        public void Clear()
        {
            MaxDistanceFeet = 0;
        }
    }
}
