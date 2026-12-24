using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can use an action for free on its opponent right after the moment, as the study of a foe its weapon has just wounded (FreeActionOffer). The action is one
    // that reads what it costs on a creature, as Recall Knowledge. The wait starts once the character uses the action: the Life Sim Character Ability Ready requirement reads it.
    public sealed class FreeActionOfferEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Free Action Offer";

        private const double RoundsPerHour = 600d;

        private string _CapabilityPath = "";
        private bool _UsesAttackItemBonus = false;
        private int _CriticalCircumstanceBonus = 0;
        private string _CooldownKey = "";
        private int _CooldownRounds = 0;

        public FreeActionOfferEffect()
            : base(Name, false)
        {
        }

        public FreeActionOfferEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
            _UsesAttackItemBonus = BR.ReadBoolean();
            _CriticalCircumstanceBonus = BR.ReadInt32();
            _CooldownKey = BR.ReadString();
            _CooldownRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
            BW.Write(_UsesAttackItemBonus);
            BW.Write(_CriticalCircumstanceBonus);
            BW.Write(_CooldownKey);
            BW.Write(_CooldownRounds);
        }

        // A creature that fell leaves nothing to act on.
        public override bool CanActivate()
        {
            return Params.BattleContext.Opponent.CurrentHP > 0;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            int ItemBonus = 0;
            if (_UsesAttackItemBonus)
            {
                ItemBonus = BattleContext.Roll.Potency;
            }

            int CircumstanceBonus = 0;
            if (BattleContext.Roll.Critical)
            {
                CircumstanceBonus = _CriticalCircumstanceBonus;
            }

            AbilityCooldown Cooldown = null;
            if (_CooldownRounds > 0)
            {
                Cooldown = new AbilityCooldown(_CooldownKey, _CooldownRounds, _CooldownRounds / RoundsPerHour);
            }

            FreeActionOffer Offer = new FreeActionOffer(_CapabilityPath, BattleContext.Opponent, ItemBonus, CircumstanceBonus, Cooldown);
            Offer.Open(BattleContext.Fight, BattleContext.Self);
            return "Offers " + _CapabilityPath;
        }

        protected override BaseEffect DoCopy()
        {
            FreeActionOfferEffect NewEffect = new FreeActionOfferEffect(Params);

            NewEffect._CapabilityPath = _CapabilityPath;
            NewEffect._UsesAttackItemBonus = _UsesAttackItemBonus;
            NewEffect._CriticalCircumstanceBonus = _CriticalCircumstanceBonus;
            NewEffect._CooldownKey = _CooldownKey;
            NewEffect._CooldownRounds = _CooldownRounds;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FreeActionOfferEffect CopyEffect = (FreeActionOfferEffect)Copy;

            _CapabilityPath = CopyEffect._CapabilityPath;
            _UsesAttackItemBonus = CopyEffect._UsesAttackItemBonus;
            _CriticalCircumstanceBonus = CopyEffect._CriticalCircumstanceBonus;
            _CooldownKey = CopyEffect._CooldownKey;
            _CooldownRounds = CopyEffect._CooldownRounds;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action, relative to the Capabilities folder and without its extension.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }
            set
            {
                _CapabilityPath = value;
            }
        }

        [Category("Check")]
        [Description("True when the item bonus of the attack counts for the check of the action, over the one the character has for it.")]
        [DefaultValue(false)]
        public bool UsesAttackItemBonus
        {
            get
            {
                return _UsesAttackItemBonus;
            }
            set
            {
                _UsesAttackItemBonus = value;
            }
        }

        [Category("Check")]
        [Description("The circumstance bonus to the check of the action after a critical hit.")]
        [DefaultValue(0)]
        public int CriticalCircumstanceBonus
        {
            get
            {
                return _CriticalCircumstanceBonus;
            }
            set
            {
                _CriticalCircumstanceBonus = value;
            }
        }

        [Category("Cooldown")]
        [Description("The key of the ability, the same as in the requirement that waits for it.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        [Category("Cooldown")]
        [Description("Rounds before the action can be offered again once it is used, such as 10 for a minute. 0 for no wait.")]
        [DefaultValue(0)]
        public int CooldownRounds
        {
            get
            {
                return _CooldownRounds;
            }
            set
            {
                _CooldownRounds = value;
            }
        }

        #endregion
    }
}
