using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Taking the stairs of a dungeon to the floor below, with the whole group.
    /// </summary>
    public class GoDownEffect : DungeonFurnitureEffect
    {
        public const string GoDownEffectName = "Go Down";

        public GoDownEffect()
            : base(GoDownEffectName, DungeonStairs.DownName, DungeonStairs.DownDoorwayName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new GoDownEffect();
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetStairs = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new DungeonStairsStep(ActivationContext.User, TargetStairs.Chunk, TargetStairs.Furniture, DungeonStairs.Destinations.FloorBelow));
        }
    }
}
