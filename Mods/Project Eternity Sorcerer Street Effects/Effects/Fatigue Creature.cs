using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature becomes fatigued, except when it is vigorous.
    /// </summary>
    public sealed class FatigueCreatureEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent }

        public static string Name = "Sorcerer Street Fatigue Creature";

        private Targets _Target = Targets.Self;

        public FatigueCreatureEffect()
            : this(null)
        {
        }

        public FatigueCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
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
            if (Params.AIEffectPreview.SpellContext == null || ExpectedCreatureState == null)
            {
                return false;
            }

            long LostCommandValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(Params.AIEffectPreview.SpellContext, -GetCommandValueAI(ExpectedCreatureState.Territory));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(LostCommandValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard TargetCreature = LocalContext.SelfCreature.Creature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = LocalContext.OpponentCreature.Creature;
            }

            TargetCreature.BecomeFatigued();
            return "Fatigued";
        }

        /// <summary>
        /// What a territory command on the land is worth to its owner.
        /// </summary>
        public static long GetCommandValueAI(TerrainSorcererStreet Territory)
        {
            if (Territory.DefendingCreature.TerritoryAbility != null)
            {
                return Territory.CurrentValue / 4;
            }

            return Territory.CurrentValue / 10;
        }

        protected override BaseEffect DoCopy()
        {
            FatigueCreatureEffect NewEffect = new FatigueCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FatigueCreatureEffect Source = (FatigueCreatureEffect)Copy;
            _Target = Source._Target;
        }

        #region Properties

        [Category("Effects")]
        [Description("The creature that becomes fatigued.")]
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
