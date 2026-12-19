using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyOpponentItemEffect : SorcererStreetEffect
    {
        [Flags]
        public enum CardDestroyTypes { Weapon = 1, Scroll = 2, Tool = 4, Armor = 8, Creature = 16, All = Weapon | Scroll | Tool | Armor | Creature }

        public static string Name = "Sorcerer Street Destroy Opponent Item";

        private CardDestroyTypes _CardDestroyType = CardDestroyTypes.Weapon;
        private string _BattleAnimation = string.Empty;


        public DestroyOpponentItemEffect()
            : base(Name, false)
        {
        }

        public DestroyOpponentItemEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CardDestroyType = (CardDestroyTypes)BR.ReadByte();
            _BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_CardDestroyType);
            BW.Write(_BattleAnimation);
        }

        public override bool CanActivate()
        {
            return Params.GlobalContext.OpponentCreature.Item != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Card OpponentItem = LocalContext.OpponentCreature.Item;
            if (LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemProtection || !CanDestroyOpponentItem(OpponentItem))
            {
                return "Cannot destroy opponent's item.";
            }

            LocalContext.OpponentCreature.Item = null;
            Params.GlobalContext.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(LocalContext.OpponentCreature, _BattleAnimation, OpponentItem));

            return "Destroys opponent's item.";
        }

        private bool CanDestroyOpponentItem(Card OpponentItem)
        {
            if (OpponentItem is CreatureCard)
            {
                return (_CardDestroyType & CardDestroyTypes.Creature) != 0;
            }
            else if (OpponentItem is ItemCard { ItemType: ItemCard.ItemTypes.Weapon })
            {
                return (_CardDestroyType & CardDestroyTypes.Weapon) != 0;
            }
            else if (OpponentItem is ItemCard { ItemType: ItemCard.ItemTypes.Scrolls })
            {
                return (_CardDestroyType & CardDestroyTypes.Scroll) != 0;
            }
            else if (OpponentItem is ItemCard { ItemType: ItemCard.ItemTypes.Tools })
            {
                return (_CardDestroyType & CardDestroyTypes.Tool) != 0;
            }
            else if (OpponentItem is ItemCard { ItemType: ItemCard.ItemTypes.Armor })
            {
                return (_CardDestroyType & CardDestroyTypes.Armor) != 0;
            }
            else
            {
                return false;
            }
        }

        protected override BaseEffect DoCopy()
        {
            DestroyOpponentItemEffect NewEffect = new DestroyOpponentItemEffect(Params);

            NewEffect._CardDestroyType = _CardDestroyType;
            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyOpponentItemEffect CopyRequirement = (DestroyOpponentItemEffect)Copy;

            _CardDestroyType = CopyRequirement._CardDestroyType;
            _BattleAnimation = CopyRequirement._BattleAnimation;
        }

        #region Properties

        [Category("Effects")]
        [Description("The equipped card types this effect can destroy. Combine types to make one destruction attempt cover several kinds of item.")]
        [DefaultValue(CardDestroyTypes.Weapon)]
        public CardDestroyTypes CardDestroyType
        {
            get
            {
                return _CardDestroyType;
            }
            set
            {
                _CardDestroyType = value;
            }
        }

        [Category("Animation")]
        [Description("The battle animation that shows the item leaving the opponent's card. Leave empty to play none.")]
        [DefaultValue("")]
        public string BattleAnimation
        {
            get
            {
                return _BattleAnimation;
            }
            set
            {
                _BattleAnimation = value;
            }
        }

        #endregion
    }
}
