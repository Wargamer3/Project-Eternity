using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends at the end of the turn in progress, whoever's it is, as a creature dispersed into air until then (EncounterTurnEnd). Added at the Spell Cast
    // moment.
    public sealed class SpellEndsWithTurnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends With Turn";

        public SpellEndsWithTurnEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithTurnEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsWithTurnInProgress = true;

            return "Ends with the turn";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWithTurnEffect NewEffect = new SpellEndsWithTurnEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
