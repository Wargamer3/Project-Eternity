using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class StealItemEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Steal Item";

        private string _BattleAnimation = string.Empty;

        public StealItemEffect()
            : base(Name, false)
        {
        }

        public StealItemEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.OpponentCreature.Item != null;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (LocalContext.OpponentCreature.Item == null || LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ItemProtection)
            {
                return "Item Destruction/Theft Nullified";
            }

            Card Item = LocalContext.OpponentCreature.Item;
            LocalContext.SelfCreature.Item = Item;
            LocalContext.OpponentCreature.Item = null;
            Params.GlobalContext.AbilityPlayback.QueueAnimation(new ItemTransferAnimation(LocalContext.OpponentCreature, _BattleAnimation, Item));

            return "Steal Item";
        }

        protected override BaseEffect DoCopy()
        {
            StealItemEffect NewEffect = new StealItemEffect(Params);

            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StealItemEffect SourceEffect = (StealItemEffect)Copy;

            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Animation")]
        [Description("The battle animation that shows the item moving from the opponent's card to this creature's card. Leave empty to play none.")]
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
