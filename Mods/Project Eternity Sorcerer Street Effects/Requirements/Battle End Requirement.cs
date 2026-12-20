using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetBattleEndRequirement : SorcererStreetRequirement
    {
        private bool _RunsWhenDefeatedOrSuppressed = false;

        public SorcererStreetBattleEndRequirement()
            : this(null)
        {
        }

        public SorcererStreetBattleEndRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleEndPhase.RequirementName, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_RunsWhenDefeatedOrSuppressed);
        }

        protected override void Load(BinaryReader BR)
        {
            _RunsWhenDefeatedOrSuppressed = BR.ReadBoolean();
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override bool CanActicateManually(string ManualActivationName)
        {
            if (ManualActivationName != SkillRequirementName)
            {
                return false;
            }

            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            return _RunsWhenDefeatedOrSuppressed || (BattleContext.CanUseEndBattleEffects && BattleContext.SelfCreature.FinalHP > 0);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetBattleEndRequirement NewRequirement = new SorcererStreetBattleEndRequirement(Params);
            NewRequirement._RunsWhenDefeatedOrSuppressed = _RunsWhenDefeatedOrSuppressed;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetBattleEndRequirement CopyRequirement = (SorcererStreetBattleEndRequirement)Copy;
            _RunsWhenDefeatedOrSuppressed = CopyRequirement._RunsWhenDefeatedOrSuppressed;
        }

        #region Properties

        [Category("Requirement")]
        [Description("Also runs when the creature was defeated or its battle abilities are suppressed, as a status enchantment does at the end of battle.")]
        [DefaultValue(false)]
        public bool RunsWhenDefeatedOrSuppressed
        {
            get
            {
                return _RunsWhenDefeatedOrSuppressed;
            }
            set
            {
                _RunsWhenDefeatedOrSuppressed = value;
            }
        }

        #endregion
    }
}
