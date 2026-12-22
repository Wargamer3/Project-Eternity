using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature gains a condition, valid when it is one of the conditions, as frightened.
    public sealed class GainedConditionRequirement : LifeSimRequirement
    {
        private string _ConditionNames = "Frightened";

        public GainedConditionRequirement()
            : this(null)
        {
        }

        public GainedConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Gained Condition", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
        }

        public override bool CanActivatePassive()
        {
            string GainedName = Params.SpellCastContext.Trigger.GainedCondition.Name;
            foreach (string ConditionName in _ConditionNames.Split('|'))
            {
                if (string.Equals(ConditionName.Trim(), GainedName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            GainedConditionRequirement NewRequirement = new GainedConditionRequirement(Params);

            NewRequirement._ConditionNames = _ConditionNames;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            GainedConditionRequirement CopyRequirement = (GainedConditionRequirement)Copy;

            _ConditionNames = CopyRequirement._ConditionNames;
        }

        #region Properties

        [Category("Condition")]
        [Description("The conditions, separated by |, as Frightened.")]
        [DefaultValue("Frightened")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }
            set
            {
                _ConditionNames = value;
            }
        }

        #endregion
    }
}
