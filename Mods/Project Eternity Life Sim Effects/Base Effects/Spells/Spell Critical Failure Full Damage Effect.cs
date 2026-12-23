using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that critically fails its save against the spell takes the damage of a failure instead of double.
    public sealed class SpellCriticalFailureFullDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Critical Failure Full Damage";

        public SpellCriticalFailureFullDamageEffect()
            : base(Name, false)
        {
        }

        public SpellCriticalFailureFullDamageEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.CriticalFailureTakesFullDamage = true;
            return "No double damage";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCriticalFailureFullDamageEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
