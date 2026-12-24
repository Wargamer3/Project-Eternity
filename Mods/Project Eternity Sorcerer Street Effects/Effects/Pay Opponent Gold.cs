using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The owner of the creature gives gold to the opponent's owner.
    /// </summary>
    public sealed class PayOpponentGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Pay Opponent Gold";

        private int _Gold = 100;

        public PayOpponentGoldEffect()
            : this(null)
        {
        }

        public PayOpponentGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player PayingPlayer = LocalContext.SelfCreature.Owner;
            Player PaidPlayer = LocalContext.OpponentCreature.Owner;
            int GoldPaid = Math.Clamp(PayingPlayer.Gold, 0, _Gold);
            PayingPlayer.Gold -= GoldPaid;
            PaidPlayer.Gold += GoldPaid;
            if (Params.Map != null)
            {
                Params.Map.UpdateTotalMagic();
            }

            Params.GlobalContext.AbilityPlayback.QueueAnimation(new BattleCreatureMessage(LocalContext.SelfCreature, "Lost " + GoldPaid + "G"));
            return "Lost " + GoldPaid + "G";
        }

        protected override BaseEffect DoCopy()
        {
            PayOpponentGoldEffect NewEffect = new PayOpponentGoldEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PayOpponentGoldEffect Source = (PayOpponentGoldEffect)Copy;
            _Gold = Source._Gold;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold given to the opponent.")]
        [DefaultValue(100)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
