namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A parameter of a material: the step of its graph whose value holds it, which a game sets for each thing it draws with the material.
    /// A scalar parameter fills every lane of the step's value.
    /// </summary>
    public sealed class SceneryMaterialParameterStep
    {
        public readonly string Name;
        public readonly int Step;

        public SceneryMaterialParameterStep(string Name, int Step)
        {
            this.Name = Name;
            this.Step = Step;
        }
    }
}
