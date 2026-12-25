using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for good once damage takes the last temporary Hit Points of its user, as a cold calm that a wound breaks. Runs at the Spell Cast moment.
    public sealed class SpellEndsWithoutTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends Without Temporary Hit Points";

        public SpellEndsWithoutTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithoutTemporaryHitPointsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsWithoutTemporaryHitPoints = true;
            return "Ends without temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWithoutTemporaryHitPointsEffect NewEffect = new SpellEndsWithoutTemporaryHitPointsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
