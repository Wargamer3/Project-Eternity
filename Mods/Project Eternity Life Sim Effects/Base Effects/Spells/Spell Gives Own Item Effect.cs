using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the user of the spell chose among its own things (Spell Offers Own Items) goes to the creature the spell is cast at: a weapon to its hand or at its feet,
    // another thing among those it carries.
    public sealed class SpellGivesOwnItemEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Own Item";

        public SpellGivesOwnItemEffect()
            : base(Name, false)
        {
        }

        public SpellGivesOwnItemEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellItemGiftFollowUp());
            return "Moves an item";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellGivesOwnItemEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
