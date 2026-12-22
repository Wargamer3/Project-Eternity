using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit that triggered the reaction spell is rolled, but its damage and every other effect wait until the spell ends, by its duration or when Dismissed.
    // Added at the Spell Cast moment of a spell cast as the reaction to a hit.
    public sealed class SpellDelaysTriggeringAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Delays Triggering Attack";

        public SpellDelaysTriggeringAttackEffect()
            : base(Name, false)
        {
        }

        public SpellDelaysTriggeringAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.DelaysTriggeringAttack = true;

            return "Delays the attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDelaysTriggeringAttackEffect NewEffect = new SpellDelaysTriggeringAttackEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
