using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Bypass battle bonus HP and terrain HP. Uses DealDamageEffect if you don't want to bypass it.
    public sealed class BattleHpLossEffect : SorcererStreetEffect
    {
        public enum Calculations { Fixed, PercentMaximumHP, ReceivedAttackDamage, OpponentST }

        public static string Name = "Sorcerer Street Battle HP Loss";

        private Calculations _Calculation;
        private int _HPLossAmount;
        private string _ItemActivationAnimationPath = string.Empty;
        private string _AnimationPath = string.Empty;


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
            _ItemActivationAnimationPath = BR.ReadString();
            _AnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Calculation);
            BW.Write(_HPLossAmount);
            BW.Write(_ItemActivationAnimationPath);
            BW.Write(_AnimationPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;

            if (Opponent.FinalHP <= 0)
            {
                return null;
            }

            long HPLoss = GetHPLoss(SelfCreature, Opponent);
            Opponent.Creature.CurrentHP = Math.Max(0, Opponent.Creature.CurrentHP + Math.Min(0, Opponent.BonusHP));
            Opponent.BonusHP = 0;

            int PreviousHP = Opponent.Creature.CurrentHP;
            Opponent.Creature.CurrentHP = Convert.ToInt32(Math.Max(0, PreviousHP - HPLoss));
            int HPLost = PreviousHP - Opponent.Creature.CurrentHP;
            if (Opponent.Creature.CurrentHP == 0)
            {
                Opponent.InstantKill();
            }

            if (SelfCreature.Item != null && !string.IsNullOrEmpty(_ItemActivationAnimationPath))
            {
                Context.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(SelfCreature, _ItemActivationAnimationPath, SelfCreature.Item));
            }
            if (!string.IsNullOrEmpty(_AnimationPath))
            {
                Context.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(Opponent, _AnimationPath));
            }

            Params.RemoveDeadBattleCreaturesFromBoard();

            return "HP-" + HPLost;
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

                case Calculations.OpponentST:
                    return Math.Max(0, Opponent.FinalST);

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

        [Category("Animation")]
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

        [Category("Animation")]
        [Description("The animation played on the creature losing HP.")]
        [DefaultValue("")]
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
