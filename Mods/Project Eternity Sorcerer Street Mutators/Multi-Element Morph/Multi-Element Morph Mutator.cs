namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MultiElementMorphMutator : SorcererStreetMutator
    {
        public MultiElementMorphMutator()
            : base("Multi-Element Morph", "A neutral creature turns a morph land into a multi-element land.")
        {
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.NeutralMorphElement = TerrainSorcererStreet.MultiElement;
        }
    }
}
