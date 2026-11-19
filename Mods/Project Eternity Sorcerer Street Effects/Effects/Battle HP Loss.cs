using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Base HP loss bypasses battle bonus HP and terrain HP.
    // Ordinary attack damage uses DealDamageEffect.
    public sealed class BattleHpLossEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Battle HP Loss";

        private Calculations _Calculation;
        private int _HPLossAmount;
        private bool _ApplyNegativeBonusHP;
        private bool _RequiresUserBeingAlive;
        private string _ItemActivationAnimationPath = string.Empty;
        private string _AnimationPath = "Sorcerer Street/Creature Destruction Ability 3D";

        public enum Calculations { Fixed, PercentMaximumHP, ReceivedAttackDamage }

        public BattleHpLossEffect()
            : base(Name, false)
        {
        }

        public BattleHpLossEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Calculation = (Calculations)BR.ReadByte();
            _HPLossAmount = BR.ReadInt32();
            _ApplyNegativeBonusHP = BR.ReadBoolean();
            _RequiresUserBeingAlive = BR.ReadBoolean();
            _ItemActivationAnimationPath = BR.ReadString();
            _AnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Calculation);
            BW.Write(_HPLossAmount);
            BW.Write(_ApplyNegativeBonusHP);
            BW.Write(_RequiresUserBeingAlive);
            BW.Write(_ItemActivationAnimationPath);
            BW.Write(_AnimationPath);
        }

        public override bool CanActivate()
        {
            return _HPLossAmount >= 0;
        }

        protected override string DoExecuteEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;

            if (Opponent.FinalHP <= 0 || (_RequiresUserBeingAlive && SelfCreature.FinalHP <= 0))
            {
                return null;
            }

            long HPLoss = GetHPLoss(SelfCreature, Opponent);
            if (_ApplyNegativeBonusHP)
            {
                Opponent.Creature.CurrentHP = Math.Max(0, Opponent.Creature.CurrentHP + Math.Min(0, Opponent.BonusHP));
                Opponent.BonusHP = 0;
            }

            int PreviousHP = Opponent.Creature.CurrentHP;
            Opponent.Creature.CurrentHP = Convert.ToInt32(Math.Max(0, PreviousHP - HPLoss));
            int HPLost = PreviousHP - Opponent.Creature.CurrentHP;
            if (Opponent.Creature.CurrentHP == 0)
            {
                Opponent.InstantKill();
            }

            if (SelfCreature.Item != null && !string.IsNullOrEmpty(_ItemActivationAnimationPath))
            {
                Context.QueueBattleAnimation(SelfCreature, _ItemActivationAnimationPath, SelfCreature.Item);
            }
            if (!string.IsNullOrEmpty(_AnimationPath))
            {
                Context.QueueBattleAnimation(Opponent, _AnimationPath);
            }

            ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);

            return "Lost " + HPLost + " HP";
        }

        private long GetHPLoss(BattleCreatureInfo SelfCreature, BattleCreatureInfo Opponent)
        {
            switch (_Calculation)
            {
                case Calculations.Fixed:
                    return Convert.ToUInt32(_HPLossAmount);

                case Calculations.PercentMaximumHP:
                    long PercentHPLoss = Convert.ToInt64(Opponent.Creature.MaxHP) * Convert.ToUInt32(_HPLossAmount) / 100;
                    return Math.Clamp(PercentHPLoss, 0, int.MaxValue);

                default:
                    return Math.Clamp(SelfCreature.AttackDamageReceived, 0, int.MaxValue);
            }
        }

        protected override BaseEffect DoCopy()
        {
            BattleHpLossEffect NewEffect = new BattleHpLossEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            BattleHpLossEffect Source = (BattleHpLossEffect)Copy;
            _Calculation = Source._Calculation;
            _HPLossAmount = Source._HPLossAmount;
            _ApplyNegativeBonusHP = Source._ApplyNegativeBonusHP;
            _RequiresUserBeingAlive = Source._RequiresUserBeingAlive;
            _ItemActivationAnimationPath = Source._ItemActivationAnimationPath;
            _AnimationPath = Source._AnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("How to calculate the amount of HP lost.")]
        [DefaultValue(Calculations.Fixed)]
        public Calculations Calculation
        {
            get
            {
                return _Calculation;
            }
            set
            {
                _Calculation = value;
            }
        }

        [Category("Effects")]
        [Description("The fixed HP loss or the percentage used to calculate it.")]
        [DefaultValue(0)]
        public int HPLossAmount
        {
            get
            {
                return _HPLossAmount;
            }
            set
            {
                _HPLossAmount = value;
            }
        }

        [Category("Effects")]
        [Description("Apply negative bonus HP to current HP and clear the bonus before subtracting the loss.")]
        [DefaultValue(false)]
        public bool ApplyNegativeBonusHP
        {
            get
            {
                return _ApplyNegativeBonusHP;
            }
            set
            {
                _ApplyNegativeBonusHP = value;
            }
        }

        [Category("Effects")]
        [Description("Require the creature using the effect to be alive.")]
        [DefaultValue(false)]
        public bool RequiresUserBeingAlive
        {
            get
            {
                return _RequiresUserBeingAlive;
            }
            set
            {
                _RequiresUserBeingAlive = value;
            }
        }

        [Category("Presentation")]
        [Description("The animation played on the creature using an equipped item. Leave blank to skip it.")]
        [DefaultValue("")]
        public string ItemActivationAnimationPath
        {
            get
            {
                return _ItemActivationAnimationPath;
            }
            set
            {
                _ItemActivationAnimationPath = value;
            }
        }

        [Category("Presentation")]
        [Description("The animation played on the creature losing HP.")]
        [DefaultValue("Sorcerer Street/Creature Destruction Ability 3D")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        #endregion
    }
}
