using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the save is one of those listed, as a Will save.
    public sealed class SaveTypeRequirement : LifeSimRequirement
    {
        private string _SaveNames = "Will";

        public SaveTypeRequirement()
            : this(null)
        {
        }

        public SaveTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Type", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SaveNames);
        }

        public override bool CanActivatePassive()
        {
            string Save = Params.SaveContext.Save.Save;
            foreach (string ListedSave in _SaveNames.Split('|'))
            {
                if (string.Equals(ListedSave.Trim(), Save, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveTypeRequirement NewRequirement = new SaveTypeRequirement(Params);

            NewRequirement._SaveNames = _SaveNames;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveTypeRequirement CopyRequirement = (SaveTypeRequirement)Copy;

            _SaveNames = CopyRequirement._SaveNames;
        }

        #region Properties

        [Category("Save")]
        [Description("The saves, separated by |: Fortitude, Reflex, Will.")]
        [DefaultValue("Will")]
        public string SaveNames
        {
            get
            {
                return _SaveNames;
            }
            set
            {
                _SaveNames = value;
            }
        }

        #endregion
    }
}
