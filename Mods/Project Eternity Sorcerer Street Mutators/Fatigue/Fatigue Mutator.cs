namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class FatigueMutator : SorcererStreetMutator
    {
        public FatigueMutator()
            : base("Fatigue", "Creatures are fatigued after being placed, commanded or using their ability, until a lap or a stop on a fort or castle. Any land without a fatigued creature can be commanded.")
        {
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.HasFatigueRule = true;
        }
    }
}
