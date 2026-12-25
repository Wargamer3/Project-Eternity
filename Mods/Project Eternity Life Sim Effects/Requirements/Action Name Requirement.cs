using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the action that starts has one of these names, as Stand. For the moments a creature answers an action of its own, one against it, or a maneuver of a creature
    // it watches.
    public sealed class ActionNameRequirement : LifeSimRequirement
    {
        private string _ActionNames = "Stand";

        public ActionNameRequirement()
            : this(null)
        {
        }

        public ActionNameRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Action Name", Params)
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
            CreatureAction StartedAction = Params.BattleContext.TriggeringAction;
            if (StartedAction == null)
            {
                return false;
            }

            foreach (string ActionName in _ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (ActionName == StartedAction.Name)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            ActionNameRequirement NewRequirement = new ActionNameRequirement(Params);
            NewRequirement._ActionNames = _ActionNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ActionNameRequirement CopyRequirement = (ActionNameRequirement)Copy;
            _ActionNames = CopyRequirement._ActionNames;
        }

        #region Properties

        [Category("Action")]
        [Description("The names of the actions, separated by |.")]
        [DefaultValue("Stand")]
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
