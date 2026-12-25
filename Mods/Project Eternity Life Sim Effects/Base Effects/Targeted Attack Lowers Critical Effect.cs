using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack the reaction answers hits, but not critically. Runs at the Targeted Attack Would Hit moment.
    public sealed class TargetedAttackLowersCriticalEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Lowers Critical";

        public TargetedAttackLowersCriticalEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackLowersCriticalEffect(LifeSimCharacterParams Params)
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
            Params.TargetedAttackContext.UsedReaction.LowersCriticalHit = true;
            return "No critical hit";
        }

        // The AI uses a reaction that gives this whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackLowersCriticalEffect NewEffect = new TargetedAttackLowersCriticalEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
