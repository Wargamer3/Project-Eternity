using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacker rolls the triggering attack twice and keeps the worse result. Runs at the Before Targeted By Attack moment.
    public sealed class TargetedAttackMisfortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Misfortune";

        public TargetedAttackMisfortuneEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackMisfortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.ImposesMisfortune = true;
            return "Misfortune on the attack";
        }

        protected override BaseEffect DoCopy()
        {
            return new TargetedAttackMisfortuneEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
