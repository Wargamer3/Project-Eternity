using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast moment, the attacks the spell makes while it lasts have a multiple attack penalty of their own, apart from that of its user, as those of a weapon that strikes
    // alone. It starts again with each turn.
    public sealed class SpellAttacksByItselfEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attacks By Itself";

        public SpellAttacksByItselfEffect()
            : base(Name, false)
        {
        }

        public SpellAttacksByItselfEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.OwnAttacks = new SpellOwnAttacks();
            return "Its attacks count apart";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAttacksByItselfEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
