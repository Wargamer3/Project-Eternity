using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The temporary Hit Points of the spell add up with those the creature already has instead of replacing them, and it keeps the others once the spell ends. Added at the
    // Spell Cast moment, with the effect that gives them.
    public sealed class SpellAddsTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Adds Temporary Hit Points";

        public SpellAddsTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellAddsTemporaryHitPointsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.AddsTemporaryHitPoints = true;
            return "Adds up temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAddsTemporaryHitPointsEffect NewEffect = new SpellAddsTemporaryHitPointsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
