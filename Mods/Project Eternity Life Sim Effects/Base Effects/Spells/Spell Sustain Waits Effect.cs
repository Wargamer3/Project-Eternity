using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell can't be Sustained in the turn it is cast, as one an apparition lends a single time each round. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellSustainWaitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Sustain Waits";

        public SpellSustainWaitsEffect()
            : base(Name, false)
        {
        }

        public SpellSustainWaitsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.SustainedThisTurn = true;
            return "Can't be Sustained this turn";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSustainWaitsEffect NewEffect = new SpellSustainWaitsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
