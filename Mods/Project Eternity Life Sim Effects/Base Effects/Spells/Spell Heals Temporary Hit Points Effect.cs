using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell reaches regain as many Hit Points as the temporary Hit Points it gives them. Runs at the Spell Cast moment, after the effects that give them.
    public sealed class SpellHealsTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heals Temporary Hit Points";

        public SpellHealsTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellHealsTemporaryHitPointsEffect(LifeSimCharacterParams Params)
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
            if (SpellCastContext.TemporaryHitPoints <= 0)
            {
                return "No temporary Hit Points";
            }

            DamageExpression SpellHealing = new DamageExpression();
            SpellHealing.Count = 0;
            SpellHealing.Faces = 1;
            SpellHealing.Bonus = SpellCastContext.TemporaryHitPoints;
            SpellCastContext.ListHealing.Add(SpellHealing);
            return "Heals " + SpellHealing.Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealsTemporaryHitPointsEffect NewEffect = new SpellHealsTemporaryHitPointsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
