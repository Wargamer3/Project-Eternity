using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments about a check, valid when it is one of these actions against a creature, as a Trip.
    public sealed class CheckActionRequirement : LifeSimRequirement
    {
        private string _ActionNames = "Trip";

        public CheckActionRequirement()
            : this(null)
        {
        }

        public CheckActionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Action", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ActionNames);
        }

        public override bool CanActivatePassive()
        {
            string CheckedAction = Params.SpellCastContext.Trigger.Check.ActionName;
            foreach (string ActionName in _ActionNames.Split('|'))
            {
                if (ActionName.Trim() == CheckedAction)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CheckActionRequirement NewRequirement = new CheckActionRequirement(Params);
            NewRequirement._ActionNames = _ActionNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckActionRequirement CopyRequirement = (CheckActionRequirement)Copy;
            _ActionNames = CopyRequirement._ActionNames;
        }

        #region Properties

        [Category("Check")]
        [Description("The names of the actions, separated by |: Disarm, Feint, Grapple, Reposition, Shove, Trip or Tumble Through.")]
        [DefaultValue("Trip")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }
            set
            {
                _ActionNames = value;
            }
        }

        #endregion
    }
}
