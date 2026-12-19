using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ResetStatsEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Reset Stats";

        private Targets _Target;

        public ResetStatsEffect()
            : base(Name, false)
        {
            _Target = Targets.Self;
        }

        public ResetStatsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Target = Targets.Self;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.ST = ExpectedCreatureState.Creature.OriginalST;
            ExpectedCreatureState.MaxHP = ExpectedCreatureState.Creature.OriginalMaxHP;
            ExpectedCreatureState.HP = ExpectedCreatureState.MaxHP;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard FinalTarget;
            if (_Target == Targets.Self)
            {
                FinalTarget = LocalContext.SelfCreature.Creature;
            }
            else
            {
                FinalTarget = LocalContext.OpponentCreature.Creature;
            }

            FinalTarget.CurrentST = FinalTarget.OriginalST;
            FinalTarget.CurrentHP = FinalTarget.MaxHP = FinalTarget.OriginalMaxHP;

            return "Original stats restored";
        }

        protected override BaseEffect DoCopy()
        {
            ResetStatsEffect NewEffect = new ResetStatsEffect(Params);

            NewEffect._Target = _Target;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ResetStatsEffect CopyRequirement = (ResetStatsEffect)Copy;

            _Target = CopyRequirement._Target;
        }

        #region Properties

        [Category("Effects")]
        [Description("The creature whose original ST and maximum HP are restored and whose HP is refilled.")]
        [DefaultValue(Targets.Self)]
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
