using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against can give one of the conditions, as one that would make the creature sickened.
    public sealed class SaveEffectConditionRequirement : LifeSimRequirement
    {
        private string _ConditionNames = "Sickened";

        public SaveEffectConditionRequirement()
            : this(null)
        {
        }

        public SaveEffectConditionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Condition", Params)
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
            foreach (string ListedName in _ConditionNames.Split('|'))
            {
                foreach (string EffectConditionName in Params.SaveContext.Save.Effect.ListConditionName)
                {
                    if (string.Equals(ListedName.Trim(), EffectConditionName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectConditionRequirement NewRequirement = new SaveEffectConditionRequirement(Params);

            NewRequirement._ConditionNames = _ConditionNames;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectConditionRequirement CopyRequirement = (SaveEffectConditionRequirement)Copy;

            _ConditionNames = CopyRequirement._ConditionNames;
        }

        #region Properties

        [Category("Save")]
        [Description("The condition names, separated by |, such as Clumsy|Doomed|Enfeebled|Petrified|Sickened.")]
        [DefaultValue("Sickened")]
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
