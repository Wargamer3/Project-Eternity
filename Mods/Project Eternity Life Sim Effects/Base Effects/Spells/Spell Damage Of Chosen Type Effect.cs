using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the spell that was given no type takes the option of the cast as its type, such as Fire. Runs last at the Spell Cast moment, after Life Sim Spell Damage
    // with an empty type.
    public sealed class SpellDamageOfChosenTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Of Chosen Type";

        public SpellDamageOfChosenTypeEffect()
            : base(Name, false)
        {
        }

        public SpellDamageOfChosenTypeEffect(LifeSimCharacterParams Params)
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
            foreach (DamagePacket SpellDamage in SpellCastContext.ListDamage)
            {
                if (SpellDamage.Type.Length == 0)
                {
                    SpellDamage.Type = SpellCastContext.Choice;
                }
            }

            return "Damage of the chosen type";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageOfChosenTypeEffect NewEffect = new SpellDamageOfChosenTypeEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
