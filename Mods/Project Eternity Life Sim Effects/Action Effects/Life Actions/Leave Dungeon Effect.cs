using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Leaving a dungeon built in the world by the stair out, with the whole group.
    /// </summary>
    public class LeaveDungeonEffect : DungeonFurnitureEffect
    {
        public const string LeaveDungeonEffectName = "Leave Dungeon";

        public LeaveDungeonEffect()
            : base(LeaveDungeonEffectName, DungeonStairs.ExitName, DungeonStairs.ExitDoorwayName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new LeaveDungeonEffect();
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetStairs = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new DungeonStairsStep(ActivationContext.User, TargetStairs.Chunk, TargetStairs.Furniture, DungeonStairs.Destinations.Outside));
        }
    }
}
