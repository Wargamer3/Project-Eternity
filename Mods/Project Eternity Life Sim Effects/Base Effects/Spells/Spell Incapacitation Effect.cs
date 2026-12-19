using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell has incapacitation: a creature of a level above twice the cast rank comes out one degree better from its save, and a spell attack against it
    // one degree worse. Added at each moment whose skills roll against the creatures, such as the Spell Cast moment.
    public sealed class SpellIncapacitationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Incapacitation";

        public SpellIncapacitationEffect()
            : base(Name, false)
        {
        }

        public SpellIncapacitationEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Outcome.HasIncapacitation = true;
            SpellCastContext.Outcome.IncapacitationRank = SpellCastContext.CastRank;
            return "Incapacitation";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellIncapacitationEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
