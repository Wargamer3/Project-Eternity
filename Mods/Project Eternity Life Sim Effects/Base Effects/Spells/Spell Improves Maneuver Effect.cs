using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A success of the maneuvers the spell has its user make is a critical success. Runs at the Spell Cast moment.
    public sealed class SpellImprovesManeuverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Improves Maneuver";

        public SpellImprovesManeuverEffect()
            : base(Name, false)
        {
        }

        public SpellImprovesManeuverEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ImprovesManeuverSuccess = true;
            return "Better maneuvers";
        }

        protected override BaseEffect DoCopy()
        {
            SpellImprovesManeuverEffect NewEffect = new SpellImprovesManeuverEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
