using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Its user and the creatures the spell reaches use the best d20 any of them rolled for initiative, each with its own modifier. Runs at the Spell Cast moment of a spell
    // its user casts as it rolls initiative.
    public sealed class SpellSharesInitiativeRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Initiative Roll";

        public SpellSharesInitiativeRollEffect()
            : base(Name, false)
        {
        }

        public SpellSharesInitiativeRollEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.SharesInitiativeRoll = true;
            return "Shares the initiative roll";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSharesInitiativeRollEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
