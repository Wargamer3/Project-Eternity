using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Lifting a gate of a dungeon with an Athletics check. The noise calls the creatures that hear it.
    /// </summary>
    public class ForceGateEffect : DungeonGateEffect
    {
        public const string ForceGateEffectName = "Force Gate";

        public ForceGateEffect()
            : base(ForceGateEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ForceGateEffect();
        }

        public override void ActivateAutomatedAction()
        {
            EffectActivationContext ActivationContext = Params.ActivationContext;
            BelievedObject TargetGate = ActivationContext.TargetObject;

            ActivationContext.ListPlannedStep.Add(new ForceGateStep(ActivationContext.User, TargetGate.Chunk, TargetGate.Furniture));
        }
    }
}
