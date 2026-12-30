using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Mends a broken thing its user carries, which it chooses as it casts the spell. Without any, the spell can't be cast.
    public sealed class SpellRepairsItemEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Repairs Item";

        public SpellRepairsItemEffect()
            : base(Name, false)
        {
        }

        public SpellRepairsItemEffect(LifeSimCharacterParams Params)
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
            List<string> ListName = new List<string>();
            foreach (Item BrokenItem in BrokenItems.GetBrokenItems(LastingSpell.SpellUser))
            {
                SpellItemChoices.AddName(ListName, BrokenItem.Name);
            }

            Params.SpellCastContext.NeedsCastChoice = true;
            Params.SpellCastContext.ListCastChoice.AddRange(ListName);
            Params.SpellCastContext.Outcome.ListDeed.Add(new SpellItemRepair());
            return "Repairs an item";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellRepairsItemEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
