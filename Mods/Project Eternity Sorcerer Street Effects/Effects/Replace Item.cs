using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReplaceItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Item";

        private string _BattleAnimation = string.Empty;

        public ReplaceItemEffect()
            : base(Name, false)
        {
        }

        public ReplaceItemEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BattleAnimation);
        }

        public override bool CanActivate()
        {
            return Params.GlobalContext.SelfCreature.Item != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (LocalContext.SelfCreature.Item == null || LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemProtection)
            {
                return "Cannot Replace Item";
            }

            Card Item = LocalContext.SelfCreature.Item;
            LocalContext.OpponentCreature.Item = Item;
            LocalContext.SelfCreature.Item = null;
            BattleItemAnimationHelper.QueueItemAnimation(Params.GlobalContext, _BattleAnimation, Item, LocalContext.SelfCreature, LocalContext.OpponentCreature);

            return "Replace Item";
        }

        protected override BaseEffect DoCopy()
        {
            ReplaceItemEffect NewEffect = new ReplaceItemEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReplaceItemEffect SourceEffect = (ReplaceItemEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The battle animation that shows the item moving from this creature's card to the opponent's card. Leave empty to play none.")]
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
