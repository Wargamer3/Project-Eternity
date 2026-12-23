using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is Sustained without an action at one of its moments about damage its user or a creature it affects dealt, as spirits that smell a new wound.
    // It still counts as the one time it can be Sustained in the turn.
    public sealed class SpellAutomaticSustainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Automatic Sustain";

        public SpellAutomaticSustainEffect()
            : base(Name, false)
        {
        }

        public SpellAutomaticSustainEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.SustainsSpell = true;
            return "Sustained without an action";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAutomaticSustainEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
