using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CastSelectedCardEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Cast Selected Card";

        private sealed class BorrowedSpellCast : ActionPanelSpellCardChoice
        {
            private readonly SorcererStreetBattleParams Params;
            private readonly Player SpellUser;
            private readonly Player CardOwner;
            private readonly SpellCard BorrowedSpell;

            public BorrowedSpellCast(SorcererStreetBattleParams Params, Player SpellUser, Player CardOwner, SpellCard BorrowedSpell)
                : base(Params.Map, SpellUser, null, "Cast this spell", 1)
            {
                this.Params = Params;
                this.SpellUser = SpellUser;
                this.CardOwner = CardOwner;
                this.BorrowedSpell = BorrowedSpell;
            }

            protected override Card GetChoiceCard(int ChoiceIndex)
            {
                return BorrowedSpell;
            }

            protected override void Choose(int ChoiceIndex)
            {
                SpellActivationContext BorrowedSpellContext = new SpellActivationContext(SpellUser, BorrowedSpell);
                BorrowedSpellContext.Source = new BorrowedSpellSource(SpellUser, CardOwner, BorrowedSpell);
                if (SpellUser.IsAIControlled())
                {
                    AISpellForecast Forecast = new AISpellForecast(Map, SpellUser, 0);
                    long SpellValue = Forecast.GetHandSpellValueForAI(BorrowedSpell, BorrowedSpellContext, 0, out SpellActivationContext AISelectedSpellContext);
                    if (SpellValue <= 0)
                    {
                        return;
                    }

                    Map.PendingAISpellContext = AISelectedSpellContext;
                }

                BorrowedSpell.OpenSpell(Map, BorrowedSpellContext);
            }
        }

        public CastSelectedCardEffect()
            : this(null)
        {
        }

        public CastSelectedCardEffect(SorcererStreetBattleParams Params)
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
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            Player SpellUser = Preview.SpellContext.SpellUser;
            Player CardOwner = Preview.SpellContext.Target;
            if (SpellBoardValue.IsUnknownToAI(Preview.SpellContext.SelectedCard, CardOwner, SpellUser))
            {
                Preview.TargetExcludedByAI = true;
                return true;
            }

            SpellCard BorrowedSpell = CardOwner.GetSpellInHand(CardOwner.ListCardInHand.IndexOf(Preview.SpellContext.SelectedCard));
            SpellActivationContext BorrowedSpellContext = new SpellActivationContext(SpellUser, BorrowedSpell);
            AISpellForecast Forecast = new AISpellForecast(Params.Map, SpellUser, 0);
            long BorrowedSpellValue = Forecast.GetHandSpellValueForAI(BorrowedSpell, BorrowedSpellContext, 0, out _);
            if (BorrowedSpellValue <= 0)
            {
                Preview.TargetExcludedByAI = true;
                return true;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(BorrowedSpellValue + SpellBoardValue.GetCardValueForAI(BorrowedSpell));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            SpellCard BorrowedSpell = SpellContext.Target.GetSpellInHand(SpellContext.Target.ListCardInHand.IndexOf(SpellContext.SelectedCard));
            SpellContext.FollowUp.AddEffectChoice(new BorrowedSpellCast(Params, SpellContext.SpellUser, SpellContext.Target, BorrowedSpell));
            return "Cast " + BorrowedSpell.Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new CastSelectedCardEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
