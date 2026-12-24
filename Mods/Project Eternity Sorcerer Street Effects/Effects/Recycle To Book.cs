using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RecycleToBookEffect : SorcererStreetEffect
    {
        public static string Name = EnchantHelper.RecycleToBookEffectName;

        public RecycleToBookEffect()
            : base(Name, false)
        {
        }

        public RecycleToBookEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;

            Card ReturnedSpell = SpellContext.CastingCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            SpellContext.SpellUser.ListRemainingCardInDeck.Add(ReturnedSpell);

            return "Recycle to Book";
        }

        protected override BaseEffect DoCopy()
        {
            return new RecycleToBookEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
