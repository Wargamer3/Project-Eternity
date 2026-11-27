using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player looks at the top cards of their book and draws the one they choose.
    public sealed class ChooseBookCardToDrawEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Choose Book Card To Draw";

        private int _CardCount = 3;
        private int _HandLimit = 6;

        private sealed class BookCardChoicePanel : ActionPanelSpellChoice
        {
            private readonly int ActivePlayerIndex;
            private readonly int CardCount;
            private readonly int AIChoiceIndex;

            public BookCardChoicePanel(SorcererStreetMap Map, int ActivePlayerIndex, int CardCount)
                : base(Map, Map.ListPlayer[ActivePlayerIndex], "Choose a card to draw", CardCount, false)
            {
                this.ActivePlayerIndex = ActivePlayerIndex;
                this.CardCount = CardCount;
                Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
                _ActiveInputManager = ActivePlayer.InputManager;
                if (!ActivePlayer.IsPlayerControlled)
                {
                    AIChoiceIndex = RandomHelper.Next(CardCount);
                }
            }

            protected override int GetPreferredChoiceIndex()
            {
                return AIChoiceIndex;
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                return Map.ListPlayer[ActivePlayerIndex].ListRemainingCardInDeck[ChoiceIndex].Name;
            }

            protected override void Choose(int ChoiceIndex)
            {
                Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
                Card DrawnCard = ActivePlayer.ListRemainingCardInDeck[ChoiceIndex];
                ActivePlayer.ListRemainingCardInDeck.RemoveAt(ChoiceIndex);
                ActivePlayer.ListCardInHand.Add(DrawnCard);
                SorcererStreetAudio.PlayDraw(Map, false, true);
                if (!ListActionMenuChoice.HasMainPanel)
                {
                    AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
                }
            }

            protected override ActionPanel Copy()
            {
                return new BookCardChoicePanel(Map, ActivePlayerIndex, CardCount);
            }
        }

        public ChooseBookCardToDrawEffect()
            : this(null)
        {
        }

        public ChooseBookCardToDrawEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CardCount = BR.ReadInt32();
            _HandLimit = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CardCount);
            BW.Write(_HandLimit);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player CardDrawer = LocalContext.SelfCreature.Owner;
            if (CardDrawer.ListRemainingCardInDeck.Count == 0 || CardDrawer.ListCardInHand.Count >= _HandLimit)
            {
                return null;
            }

            int CardDrawerIndex = Map.ListPlayer.IndexOf(CardDrawer);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new BookCardChoicePanel(Map, CardDrawerIndex, Math.Min(_CardCount, CardDrawer.ListRemainingCardInDeck.Count)));
            return "Choose a card to draw";
        }

        protected override BaseEffect DoCopy()
        {
            ChooseBookCardToDrawEffect NewEffect = new ChooseBookCardToDrawEffect(Params);
            NewEffect._CardCount = _CardCount;
            NewEffect._HandLimit = _HandLimit;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChooseBookCardToDrawEffect SourceEffect = (ChooseBookCardToDrawEffect)Copy;
            _CardCount = SourceEffect._CardCount;
            _HandLimit = SourceEffect._HandLimit;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many cards from the top of the book the player chooses from.")]
        [DefaultValue(3)]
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

        [Category("Effects")]
        [Description("No choice is offered when the player already holds this many cards.")]
        [DefaultValue(6)]
        public int HandLimit
        {
            get
            {
                return _HandLimit;
            }
            set
            {
                _HandLimit = value;
            }
        }

        #endregion
    }
}
