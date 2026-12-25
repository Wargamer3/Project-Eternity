using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Opening a gate of a dungeon with a key found on its floor.
    /// </summary>
    public class UnlockGateEffect : DungeonGateEffect
    {
        public const string UnlockGateEffectName = "Unlock Gate";

        public UnlockGateEffect()
            : base(UnlockGateEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new UnlockGateEffect();
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return base.CanActivate(ActionToExecute) && GetPlace().Floor.KeyCount > 0;
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetGate = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new UnlockGateStep(ActivationContext.User, TargetGate.Chunk, TargetGate.Furniture));
        }
    }
}
