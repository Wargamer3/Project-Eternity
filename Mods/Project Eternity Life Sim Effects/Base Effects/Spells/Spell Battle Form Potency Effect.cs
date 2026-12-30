using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The item bonus of a potency rune counts for the attacks of the battle form, which use the numbers of the creature itself. Added at the Spell Cast moment.
    public sealed class SpellBattleFormPotencyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Potency";

        public SpellBattleFormPotencyEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormPotencyEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.Form == null)
            {
                LastingSpell.Form = new BattleForm();
            }

            LastingSpell.Form.AllowsPotency = true;
            return "Potency counts";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellBattleFormPotencyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
