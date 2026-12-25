using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The maneuvers of the spell do not count for the multiple attack penalty, as a Shove that is a part of the blow before it. Runs at the Spell Cast moment.
    public sealed class SpellManeuverSparesPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Maneuver Spares Penalty";

        public SpellManeuverSparesPenaltyEffect()
            : base(Name, false)
        {
        }

        public SpellManeuverSparesPenaltyEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.SparesManeuverPenalty = true;
            return "Spares the penalty";
        }

        protected override BaseEffect DoCopy()
        {
            SpellManeuverSparesPenaltyEffect NewEffect = new SpellManeuverSparesPenaltyEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
