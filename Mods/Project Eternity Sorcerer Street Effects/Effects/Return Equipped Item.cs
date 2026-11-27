using System.ComponentModel;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnEquippedItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Return Equipped Item";

        private SorcererStreetBattleContext.ItemRecyclingDestinations _Destination;
        private string _LeftAnimation = string.Empty;
        private string _RightAnimation = string.Empty;

        public ReturnEquippedItemEffect()
            : base(Name, false)
        {
        }

        public ReturnEquippedItemEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Destination = (SorcererStreetBattleContext.ItemRecyclingDestinations)BR.ReadByte();
            _LeftAnimation = BR.ReadString();
            _RightAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Destination);
            BW.Write(_LeftAnimation);
            BW.Write(_RightAnimation);
        }

        public override bool CanActivate()
        {
            return (_Destination == SorcererStreetBattleContext.ItemRecyclingDestinations.Hand || _Destination == SorcererStreetBattleContext.ItemRecyclingDestinations.Book)
                && Params.GlobalContext.SelfCreature.Item != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (!Context.Items.CanRecycleEquippedItem(SelfCreature))
            {
                return null;
            }

            bool ReturnToBook = _Destination == SorcererStreetBattleContext.ItemRecyclingDestinations.Book;
            List<Card> ListDestinationCard;
            int Capacity;
            if (ReturnToBook)
            {
                ListDestinationCard = SelfCreature.Owner.ListRemainingCardInDeck;
                Capacity = SelfCreature.Owner.ListCardInDeck.Count;
            }
            else if (_Destination == SorcererStreetBattleContext.ItemRecyclingDestinations.Hand)
            {
                ListDestinationCard = SelfCreature.Owner.ListCardInHand;
                Capacity = 6;
            }
            else
            {
                return null;
            }

            Card EquippedItem = SelfCreature.Item;
            if (ListDestinationCard.Count < Capacity)
            {
                // Return the card definition, without transient equipped-card modifiers.
                Card CardToReturn;
                if (EquippedItem is CreatureCard)
                {
                    CardToReturn = new CreatureCard(EquippedItem.Path, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                }
                else
                {
                    CardToReturn = new ItemCard(EquippedItem.Path, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                }
                CardToReturn.sprCard = EquippedItem.sprCard;
                int Position = ListDestinationCard.Count;
                if (ReturnToBook && Position > 0)
                {
                    Position = RandomHelper.Next(Position);
                }
                ListDestinationCard.Insert(Position, CardToReturn);
            }

            // A full destination still consumes the equipped item.
            SelfCreature.Item = null;
            string Animation = _RightAnimation;
            if (SelfCreature == Context.InvaderCreature)
            {
                Animation = _LeftAnimation;
            }

            if (Animation.Length > 0)
            {
                Context.AbilityPlayback.QueueSideOrientedAnimation(SelfCreature, Animation, EquippedItem);
            }

            return "Return Equipped Item";
        }

        protected override BaseEffect DoCopy()
        {
            ReturnEquippedItemEffect NewEffect = new ReturnEquippedItemEffect(Params);
            NewEffect._Destination = _Destination;
            NewEffect._LeftAnimation = _LeftAnimation;
            NewEffect._RightAnimation = _RightAnimation;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReturnEquippedItemEffect Source = (ReturnEquippedItemEffect)Copy;
            _Destination = Source._Destination;
            _LeftAnimation = Source._LeftAnimation;
            _RightAnimation = Source._RightAnimation;
        }

        #region Properties

        [Category("Effects")]
        [Description("Where the equipped card is returned.")]
        [DefaultValue(SorcererStreetBattleContext.ItemRecyclingDestinations.Hand)]
        public SorcererStreetBattleContext.ItemRecyclingDestinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        [Category("Animation")]
        [Description("The animation that shows the item leaving a creature on the left. Leave empty to play none.")]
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
        [Description("The animation that shows the item leaving a creature on the right. Leave empty to play none.")]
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

        #endregion
    }
}
