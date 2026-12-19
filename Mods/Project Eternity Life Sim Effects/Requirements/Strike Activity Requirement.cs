using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike is part of an activity.
    public sealed class StrikeActivityRequirement : LifeSimRequirement
    {
        private string _Activity = "";

        public StrikeActivityRequirement()
            : this(null)
        {
        }

        public StrikeActivityRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Activity", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Activity = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Activity);
        }

        public override bool CanActivatePassive()
        {
            return _Activity.Length > 0 && Params.BattleContext.Roll.Activity == _Activity;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeActivityRequirement NewRequirement = new StrikeActivityRequirement(Params);

            NewRequirement._Activity = _Activity;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeActivityRequirement CopyRequirement = (StrikeActivityRequirement)Copy;

            _Activity = CopyRequirement._Activity;
        }

        #region Properties

        [Category("Strike")]
        [Description("Name of the activity the Strike must be part of.")]
        [DefaultValue("")]
        public string Activity
        {
            get
            {
                return _Activity;
            }
            set
            {
                _Activity = value;
            }
        }

        #endregion
    }
}
