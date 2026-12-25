using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class LookAtBookEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Look At Book";

        private int _CardCount = 6;

        private sealed class BookView : ActionPanelSpellCardChoice
        {
            private readonly List<Card> ListVisibleCard;

            public BookView(SorcererStreetMap Map, Player SpellUser, Player BookOwner, List<Card> ListVisibleCard)
                : base(Map, SpellUser, null, "Next cards of " + BookOwner.Name + "'s book", ListVisibleCard.Count)
            {
                this.ListVisibleCard = ListVisibleCard;
            }

            protected override Card GetChoiceCard(int ChoiceIndex)
            {
                return ListVisibleCard[ChoiceIndex];
            }

            protected override void Choose(int ChoiceIndex)
            {
            }
        }

        public LookAtBookEffect()
            : this(null)
        {
        }

        public LookAtBookEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CardCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CardCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            int VisibleCardCount = Math.Min(_CardCount, SpellContext.Target.ListRemainingCardInDeck.Count);
            if (VisibleCardCount > 0 && !SpellContext.SpellUser.IsAIControlled())
            {
                List<Card> ListVisibleCard = SpellContext.Target.ListRemainingCardInDeck.GetRange(0, VisibleCardCount);
                SpellContext.FollowUp.AddEffectChoice(new BookView(Params.Map, SpellContext.SpellUser, SpellContext.Target, ListVisibleCard));
            }

            return "Look at " + VisibleCardCount + " cards";
        }

        protected override BaseEffect DoCopy()
        {
            LookAtBookEffect NewEffect = new LookAtBookEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LookAtBookEffect SourceEffect = (LookAtBookEffect)Copy;
            _CardCount = SourceEffect._CardCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("Number of cards shown from the top of the target player's book.")]
        [DefaultValue(6)]
        public int CardCount
        {
            get
            {
                return _CardCount;
            }
            set
            {
                _CardCount = value;
            }
        }

        #endregion
    }
}
