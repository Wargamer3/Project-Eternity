using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The resident leaves their work and follows the one who asked, for a pay every day. Close friends and family do it for nothing.
    /// </summary>
    public sealed class HireFavorEffect : FavorEffect
    {
        public const string HireFavorEffectName = "Hire Favor";

        private int _Coins = 2;
        private int _CoinsPerLevel = 2;
        private string _StatBlocks = string.Empty;

        public HireFavorEffect()
            : base(HireFavorEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            base.DoWrite(BW);
            BW.Write(_Coins);
            BW.Write(_CoinsPerLevel);
            BW.Write(_StatBlocks);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            HireFavorEffect LoadedEffect = new HireFavorEffect();
            LoadedEffect.ReadFavor(BR);
            LoadedEffect._Coins = BR.ReadInt32();
            LoadedEffect._CoinsPerLevel = BR.ReadInt32();
            LoadedEffect._StatBlocks = BR.ReadString();
            return LoadedEffect;
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Listener = Params.ActivationContext.Target;
            TownPerson Resident = WorkSchedule.GetPerson(Listener);
            return TownLife.Game.HasCrimes && Resident != null && Resident.Town >= 0 && Resident.Job != TownPerson.Jobs.Guard && !Companions.IsHired(Listener) && Companions.HasRoom()
                && HouseholdPurse.CanPay(Params.ActivationContext.User, GetPrice());
        }

        public override void ActivateAutomatedAction()
        {
            string StatBlockPath = StatBlockChoice.GetPath(_StatBlocks, StatBlockChoice.GetHighestPlayerLevel());
            Companions.Hire(Params.ActivationContext.Target, Params.ActivationContext.User, GetPrice(), StatBlockPath);
        }

        // For a day.
        private int GetPrice()
        {
            RelationshipStatus Bond = Params.ActivationContext.Target.RelationshipWith(Params.ActivationContext.User).Status;
            if (Bond != RelationshipStatus.Hated && Bond != RelationshipStatus.Neutral && Bond != RelationshipStatus.Friendly)
            {
                return 0;
            }

            return _Coins + _CoinsPerLevel * StatBlockChoice.GetHighestPlayerLevel();
        }

        #region Properties

        [Category("Pay")]
        [Description("The coins the person wants for each day.")]
        [DefaultValue(2)]
        public int Coins
        {
            get
            {
                return _Coins;
            }

            set
            {
                _Coins = value;
            }
        }

        [Category("Pay")]
        [Description("The coins the person wants for each day on top of that, for each level of the best character the players lead.")]
        [DefaultValue(2)]
        public int CoinsPerLevel
        {
            get
            {
                return _CoinsPerLevel;
            }

            set
            {
                _CoinsPerLevel = value;
            }
        }

        [Category("Fights")]
        [Description("The creatures the person can fight like, as paths in the bestiary separated by |. The best one that isn't above the level of the characters the players lead is used.")]
        [DefaultValue("")]
        public string StatBlocks
        {
            get
            {
                return _StatBlocks;
            }

            set
            {
                _StatBlocks = value;
            }
        }

        #endregion
    }
}
