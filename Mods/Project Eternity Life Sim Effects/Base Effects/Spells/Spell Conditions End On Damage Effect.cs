using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The conditions the spell gives end once the creature takes damage, as a weakness that counts for a single blow. Runs after the effects that give them, at the Spell Cast
    // moment.
    public sealed class SpellConditionsEndOnDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Conditions End On Damage";

        public SpellConditionsEndOnDamageEffect()
            : base(Name, false)
        {
        }

        public SpellConditionsEndOnDamageEffect(LifeSimCharacterParams Params)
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
            foreach (RollCondition GivenCondition in Params.SpellCastContext.ListCondition)
            {
                GivenCondition.EndsOnDamage = true;
            }

            return "Ends on damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionsEndOnDamageEffect NewEffect = new SpellConditionsEndOnDamageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
