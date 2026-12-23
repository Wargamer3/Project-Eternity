using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user makes a melee Strike against the target as part of the cast, with the melee weapon in hand or else unarmed, once what lasts has started.
    // The Strike Made By Spell requirement tells this Strike from the later ones. Runs at the Spell Cast moment.
    public sealed class SpellMeleeStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Melee Strike";

        public SpellMeleeStrikeEffect()
            : base(Name, false)
        {
        }

        public SpellMeleeStrikeEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.MakesMeleeStrike = true;
            return "Melee Strike";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMeleeStrikeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
