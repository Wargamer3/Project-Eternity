using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action gives as many temporary Hit Points as the spell that gave it stored, as life stolen for one's allies. They are lost when the action's effect ends. Added
    // at the
    // Spell Cast moment.
    public sealed class SpellStoredTemporaryHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Stored Temporary Hit Points";

        public SpellStoredTemporaryHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellStoredTemporaryHitPointsEffect(LifeSimCharacterParams Params)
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
            ActiveSpell GivingSpell = SpellCastContext.GetGivingSpell();
            if (GivingSpell != null)
            {
                SpellCastContext.TemporaryHitPoints = GivingSpell.StoredDamage;
                SpellCastContext.LastingSpell.TemporaryHitPoints = SpellCastContext.TemporaryHitPoints;
            }

            return "Stored temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellStoredTemporaryHitPointsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
