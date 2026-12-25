using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening a gate of a dungeon with a Thievery check for each pin of its lock.
    /// </summary>
    public class PickGateLockEffect : DungeonGateEffect
    {
        public const string PickGateLockEffectName = "Pick Gate Lock";

        public PickGateLockEffect()
            : base(PickGateLockEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new PickGateLockEffect();
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return base.CanActivate(ActionToExecute) && DungeonLockRules.CanPick(Params.ActivationContext.User, GetLock());
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetGate = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new PickGateLockStep(ActivationContext.User, TargetGate.Chunk, TargetGate.Furniture));
        }
    }
}
