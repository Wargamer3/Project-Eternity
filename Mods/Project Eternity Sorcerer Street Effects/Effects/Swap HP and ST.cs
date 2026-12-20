using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SwapHPAndSTEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Swap HP and ST";
        private const int EnemiesOnlyEffectiveness = 7;
        private const int MinimumOwnST = 50;
        private const int MinimumHPGap = 20;
        private const int MaximumOwnMaxHP = 30;

        private Targets _Target;


        public SwapHPAndSTEffect()
            : base(Name, false)
        {
            _Target = Targets.Opponent;
        }

        public SwapHPAndSTEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Target = Targets.Opponent;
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

            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext != null && ExpectedCreatureState.Owner == Preview.SpellContext.SpellUser && !IsOwnSwapWorthAI(ExpectedCreatureState, Preview.SpellUserPreferences.SpellEffectiveness))
            {
                Preview.TargetExcludedByAI = true;
            }

            int OriginalST = ExpectedCreatureState.ST;
            ExpectedCreatureState.ST = ExpectedCreatureState.HP;
            ExpectedCreatureState.HP = OriginalST;
            ExpectedCreatureState.MaxHP = OriginalST;
            return true;
        }

        private static bool IsOwnSwapWorthAI(AIExpectedCreatureState ExpectedCreatureState, int SpellEffectiveness)
        {
            if (SpellEffectiveness >= EnemiesOnlyEffectiveness)
            {
                return false;
            }

            return ExpectedCreatureState.ST >= MinimumOwnST && ExpectedCreatureState.HP + MinimumHPGap < ExpectedCreatureState.ST && ExpectedCreatureState.MaxHP < MaximumOwnMaxHP;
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

            int OriginalST = FinalTarget.CurrentST;
            int OriginalHP = FinalTarget.CurrentHP;

            FinalTarget.CurrentST = OriginalHP;
            if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle
                && FinalTarget.IsHPProtected(LocalContext.EffectActivationPhase))
            {
                return "HP protected, ST changed";
            }

            FinalTarget.CurrentHP = OriginalST;
            FinalTarget.MaxHP = OriginalST;

            return "Ability Value Exchange";
        }

        protected override BaseEffect DoCopy()
        {
            SwapHPAndSTEffect NewEffect = new SwapHPAndSTEffect(Params);

            NewEffect._Target = _Target;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SwapHPAndSTEffect CopyRequirement = (SwapHPAndSTEffect)Copy;

            _Target = CopyRequirement._Target;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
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
