using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RecycleToHandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Recycle To Hand";

        public RecycleToHandEffect()
            : base(Name, false)
        {
        }

        public RecycleToHandEffect(SorcererStreetBattleParams Params)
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
            SpellContext.SpellUser.ListCardInHand.Add(ReturnedSpell);

            return "Recycle to Hand";
        }

        protected override BaseEffect DoCopy()
        {
            return new RecycleToHandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
