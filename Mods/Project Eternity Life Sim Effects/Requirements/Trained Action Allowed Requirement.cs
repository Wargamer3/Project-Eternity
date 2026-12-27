using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for a character that can attempt an action that asks for training in a skill: it is trained in it, or knows how to do without.
    public sealed class TrainedActionAllowedRequirement : LifeSimRequirement
    {
        private string _ProficiencyPath = "";

        public TrainedActionAllowedRequirement()
            : this(null)
        {
        }

        public TrainedActionAllowedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Trained Action Allowed", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ProficiencyPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ProficiencyPath);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.CanUseTrainedAction(_ProficiencyPath);
        }

        public override BaseSkillRequirement Copy()
        {
            TrainedActionAllowedRequirement NewRequirement = new TrainedActionAllowedRequirement(Params);
            NewRequirement._ProficiencyPath = _ProficiencyPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TrainedActionAllowedRequirement CopyRequirement = (TrainedActionAllowedRequirement)Copy;
            _ProficiencyPath = CopyRequirement._ProficiencyPath;
        }

        #region Properties

        [Category("Character")]
        [Description("Path of the skill, under Life Sim/Proficiencies, as Medicine.")]
        [DefaultValue("")]
        public string ProficiencyPath
        {
            get
            {
                return _ProficiencyPath;
            }

            set
            {
                _ProficiencyPath = value;
            }
        }

        #endregion
    }
}
