using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bonuses the spell gives to attacks count only for the next attack the creature makes with the weapon, spell or ability of the attack that triggered
    // the reaction spell, and the spell ends once that attack is rolled, as a bonus to an ally's next Strike with the weapon a spell reloaded.
    // Added at the Spell Cast moment of a spell cast as the reaction to an attack.
    public sealed class SpellLastsForNextAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts For Next Attack";

        public SpellLastsForNextAttackEffect()
            : base(Name, false)
        {
        }

        public SpellLastsForNextAttackEffect(LifeSimCharacterParams Params)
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
            // The cast is checked before its trigger is known, as whether its user can cast it: the restriction comes with the trigger.
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.Trigger != null)
            {
                SpellCastContext.LastingSpell.AttackSource = SpellCastContext.Trigger.AttackSource;
            }

            return "Lasts for the next attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastsForNextAttackEffect NewEffect = new SpellLastsForNextAttackEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
