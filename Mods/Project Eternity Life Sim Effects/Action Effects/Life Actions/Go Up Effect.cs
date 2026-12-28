using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Taking the stairs of a dungeon to the floor above, with the whole group.
    /// </summary>
    public class GoUpEffect : DungeonFurnitureEffect
    {
        public const string GoUpEffectName = "Go Up";

        public GoUpEffect()
            : base(GoUpEffectName, DungeonStairs.UpName, DungeonStairs.UpDoorwayName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new GoUpEffect();
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetStairs = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new DungeonStairsStep(ActivationContext.User, TargetStairs.Chunk, TargetStairs.Furniture, DungeonStairs.Destinations.FloorAbove));
        }
    }
}
