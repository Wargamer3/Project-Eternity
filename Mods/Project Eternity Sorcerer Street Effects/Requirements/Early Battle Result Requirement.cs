using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetEarlyBattleResultRequirement : SorcererStreetRequirement
    {

        public enum BattleResults { Victory, Defeat }

        private BattleResults _BattleResult = BattleResults.Victory;

        public SorcererStreetEarlyBattleResultRequirement()
            : this(null)
        {
        }

        public SorcererStreetEarlyBattleResultRequirement(SorcererStreetBattleParams Params)
            : base(ActionPanelBattleEarlyResultPhase.RequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BattleResult = (BattleResults)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_BattleResult);
        }

        public override bool CanActivatePassive()
        {
            return false;
        }

        public override bool CanActicateManually(string Name)
        {
            if (Name != SkillRequirementName)
            {
                return false;
            }

            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            if (_BattleResult == BattleResults.Victory)
            {
                return BattleContext.SelfCreature.FinalHP > 0 && BattleContext.OpponentCreature.FinalHP <= 0;
            }

            return _BattleResult == BattleResults.Defeat && BattleContext.SelfCreature.FinalHP <= 0 && BattleContext.OpponentCreature.FinalHP > 0 && BattleContext.CanUseEndBattleEffects;
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetEarlyBattleResultRequirement NewRequirement = new SorcererStreetEarlyBattleResultRequirement(Params);
            NewRequirement._BattleResult = _BattleResult;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetEarlyBattleResultRequirement CopyRequirement = (SorcererStreetEarlyBattleResultRequirement)Copy;
            _BattleResult = CopyRequirement._BattleResult;
        }

        #region Properties

        [Category("Requirement"),
        Description("The result the creature must have before battle recovery."),
        DefaultValue(BattleResults.Victory)]
        public BattleResults BattleResult
        {
            get
            {
                return _BattleResult;
            }
            set
            {
                _BattleResult = value;
            }
        }

        #endregion
    }
}
