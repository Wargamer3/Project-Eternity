using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target is off-guard against the spell attack, as against one that falls on it from above. Runs at the Spell Cast moment.
    public sealed class SpellAttackOffGuardEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Off-Guard";

        public SpellAttackOffGuardEffect()
            : base(Name, false)
        {
        }

        public SpellAttackOffGuardEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.TargetIsOffGuard = true;
            return "Target off-guard";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAttackOffGuardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
