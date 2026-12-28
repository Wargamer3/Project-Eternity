using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action restores as many Hit Points as the spell that gave it stored, as a seed that gives back the life it drew. Added at the Spell Cast moment.
    public sealed class SpellStoredHealingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Stored Healing";

        public SpellStoredHealingEffect()
            : base(Name, false)
        {
        }

        public SpellStoredHealingEffect(LifeSimCharacterParams Params)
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
                DamageExpression StoredHealing = new DamageExpression();
                StoredHealing.Bonus = GivingSpell.StoredDamage;
                SpellCastContext.ListHealing.Add(StoredHealing);
            }

            return "Stored healing";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellStoredHealingEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
