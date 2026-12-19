using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Mining for the household at the resource node the activation context targets.
    /// </summary>
    public class MineEffect : ActionEffect
    {
        public const string MineEffectName = "Mine";

        public MineEffect()
            : base(MineEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new MineEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            return ActivationContext.TargetGatherNode != null && ActivationContext.TargetGatherNode.Skill == LifeSkill.Mining && ActivationContext.Session != null;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            ActivateAutomatedAction();
        }

        // The household's work order plans the walk and the work itself.
        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;

            DungeonOrders.WorkHere(ActivationContext.User, ActivationContext.TargetGatherNode, ActivationContext.Session.Home);
        }
    }
}
