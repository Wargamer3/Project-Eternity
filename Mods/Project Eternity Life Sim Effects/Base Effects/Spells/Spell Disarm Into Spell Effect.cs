using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user attempts to Disarm each creature the spell reaches with a melee spell attack against its Reflex DC, with Disarm's degrees: a weapon knocked away
    // vanishes into the spell, which keeps it until it ends, then it falls at the spell user's feet. Added at the Spell Cast moment.
    public sealed class SpellDisarmIntoSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Disarm Into Spell";

        public SpellDisarmIntoSpellEffect()
            : base(Name, false)
        {
        }

        public SpellDisarmIntoSpellEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.DisarmsIntoSpell = true;

            return "Disarm";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDisarmIntoSpellEffect NewEffect = new SpellDisarmIntoSpellEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
