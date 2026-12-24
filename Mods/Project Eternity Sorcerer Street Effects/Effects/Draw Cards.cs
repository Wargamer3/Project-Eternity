using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DrawCardsEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent, SpellUser }

        public enum DrawModes { Count, FillHand, MagicRank }

        public enum EmptyBookPolicies { Refill, Stop }

        public static string Name = "Sorcerer Street Draw Cards";

        private Targets _Target;
        private byte _NumberOfCards;

        private DrawModes _Mode;
        private EmptyBookPolicies _EmptyBook;
        private int _HandLimit;
        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;
        private bool _ShowDrawnCard;

        public DrawCardsEffect()
            : base(Name, false)
        {
        }

        public DrawCardsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _NumberOfCards = BR.ReadByte();
            Mode = (DrawModes)BR.ReadByte();
            EmptyBook = (EmptyBookPolicies)BR.ReadByte();
            HandLimit = BR.ReadInt32();
            LeftAnimation = BR.ReadString();
            RightAnimation = BR.ReadString();
            ShowDrawnCard = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write(_NumberOfCards);
            BW.Write((byte)Mode);
            BW.Write((byte)EmptyBook);
            BW.Write(HandLimit);
            BW.Write(LeftAnimation);
            BW.Write(RightAnimation);
            BW.Write(ShowDrawnCard);
        }

        public override bool CanActivate()
        {
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo DrawingCreature = LocalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                DrawingCreature = LocalContext.OpponentCreature;
            }

            Player Owner = DrawingCreature.Owner;
            if (_Target == Targets.SpellUser)
            {
                Owner = LocalContext.SpellContext.SpellUser;
            }

            int Count = GetDrawCount(Owner, Owner.ListCardInHand.Count);
            if (Count == 0)
            {
                return null;
            }

            Card FirstDrawn = null;
            for (int C = 0; C < Count; C++)
            {
                Card Drawn = Owner.DrawCard(Params);
                if (FirstDrawn == null)
                {
                    FirstDrawn = Drawn;
                }
            }

            if (LocalContext.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                string Animation = LeftAnimation;
                if (DrawingCreature == LocalContext.DefenderCreature)
                {
                    Animation = RightAnimation;
                }
                if (Animation.Length > 0)
                {
                    Card DisplayedCard = null;
                    if (ShowDrawnCard)
                    {
                        DisplayedCard = FirstDrawn;
                    }
                    Params.GlobalContext.AbilityPlayback.QueueAnimation(new SideOrientedAbilityAnimation(DrawingCreature, Animation, DisplayedCard));
                }
            }

            if (Count == 1)
            {
                return "Drew 1 Card";
            }

            return "Drew " + Count + " Cards";
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;

            if (_Target == Targets.SpellUser && ResourceEstimates.SpellContext.Target != ResourceEstimates.SpellContext.SpellUser)
            {
                Player SpellUser = ResourceEstimates.SpellContext.SpellUser;
                ResourceEstimates.AddBoardGoldEstimate(GetDrawCount(SpellUser, SpellUser.ListCardInHand.Count) * SpellBoardValue.GetExpectedDrawValue(SpellUser.ListRemainingCardInDeck));
                return true;
            }

            Player TargetPlayer = ResourceEstimates.SpellContext.Target;
            int DrawCount = GetDrawCount(TargetPlayer, ResourceEstimates.TargetHandSize);
            ResourceEstimates.EstimateCardDraw(DrawCount, out bool DrawEstimated);
            return DrawEstimated;
        }

        private int GetDrawCount(Player Owner, int HandSize)
        {
            int DrawCount = _NumberOfCards;
            if (Mode == DrawModes.FillHand)
            {
                DrawCount = Math.Max(0, _NumberOfCards - HandSize);
            }
            else if (Mode == DrawModes.MagicRank)
            {
                DrawCount = Params.Map.GetMagicRank(Owner);
            }

            if (HandLimit > 0)
            {
                DrawCount = Math.Min(DrawCount, Math.Max(0, HandLimit - HandSize));
            }
            // The battle tester can have an empty book, so there are no cards to reshuffle.
            if (EmptyBook == EmptyBookPolicies.Stop || Owner.ListCardInDeck.Count == 0)
            {
                DrawCount = Math.Min(DrawCount, Owner.ListRemainingCardInDeck.Count);
            }
            return DrawCount;
        }

        protected override BaseEffect DoCopy()
        {
            DrawCardsEffect NewEffect = new DrawCardsEffect(Params);
            NewEffect._NumberOfCards = _NumberOfCards;
            NewEffect._Target = _Target;
            NewEffect.Mode = Mode;
            NewEffect.EmptyBook = EmptyBook;
            NewEffect.HandLimit = HandLimit;
            NewEffect.LeftAnimation = LeftAnimation;
            NewEffect.RightAnimation = RightAnimation;
            NewEffect.ShowDrawnCard = ShowDrawnCard;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DrawCardsEffect Source = (DrawCardsEffect)Copy;
            _NumberOfCards = Source._NumberOfCards;
            _Target = Source._Target;
            Mode = Source.Mode;
            EmptyBook = Source.EmptyBook;
            HandLimit = Source.HandLimit;
            LeftAnimation = Source.LeftAnimation;
            RightAnimation = Source.RightAnimation;
            ShowDrawnCard = Source.ShowDrawnCard;
        }



        #region Properties

        [Category("Effects")]
        [Description("Draw a fixed number of cards or draw up to the hand limit.")]
        [DefaultValue(DrawModes.Count)]
        public DrawModes Mode
        {
            get
            {
                return _Mode;
            }
            set
            {
                _Mode = value;
            }
        }

        [Category("Effects")]
        [Description("Refill the book or stop drawing when it runs out of cards.")]
        [DefaultValue(EmptyBookPolicies.Refill)]
        public EmptyBookPolicies EmptyBook
        {
            get
            {
                return _EmptyBook;
            }
            set
            {
                _EmptyBook = value;
            }
        }

        [Category("Effects")]
        [Description("Maximum hand size for this action; zero allows overflow.")]
        [DefaultValue(0)]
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

        [Category("Animation")]
        [Description("The animation played for the combatant on the left.")]
        [DefaultValue("")]
        public string LeftAnimation
        {
            get
            {
                return _LeftAnimation;
            }
            set
            {
                _LeftAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played for the combatant on the right.")]
        [DefaultValue("")]
        public string RightAnimation
        {
            get
            {
                return _RightAnimation;
            }
            set
            {
                _RightAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("Show the cards as they are drawn.")]
        [DefaultValue(false)]
        public bool ShowDrawnCard
        {
            get
            {
                return _ShowDrawnCard;
            }
            set
            {
                _ShowDrawnCard = value;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("Number of cards to draw."),
        DefaultValueAttribute(0)]
        public byte NumberOfCards
        {
            get
            {
                return _NumberOfCards;
            }
            set
            {
                _NumberOfCards = value;
            }
        }

        [CategoryAttribute(""),
        DescriptionAttribute("Target."),
        DefaultValueAttribute(0)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
