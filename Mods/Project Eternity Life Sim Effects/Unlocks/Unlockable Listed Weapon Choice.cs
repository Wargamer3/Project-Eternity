using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one base weapon among some, which effects read by the name of the choice (Passive Weapon Familiarity, Passive Secured Weapon, Strike Chosen Weapon).
    public sealed class UnlockableListedWeaponChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Listed Weapon Choice";

        private string _ChoiceName = "";
        private string _WeaponPaths = "";

        public UnlockableListedWeaponChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            LevelUpChoice WeaponChoice = new LevelUpChoice(_ChoiceName);
            foreach (string WeaponPath in _WeaponPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                WeaponChoice.ListOption.Add(new LevelUpChoiceOption(WeaponPath, Feat.GetSubjectLabel(WeaponPath)));
            }

            WeaponUser.OfferLevelUpChoice(WeaponChoice);
            if (WeaponChoice.Allows(WeaponUser.GetLevelUpSelection(_ChoiceName)) && !WeaponUser.IsLevelUpChoiceApplied(_ChoiceName))
            {
                WeaponUser.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_WeaponPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableListedWeaponChoice NewUnlockable = new UnlockableListedWeaponChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._WeaponPaths = _WeaponPaths;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableListedWeaponChoice NewUnlockable = new UnlockableListedWeaponChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._WeaponPaths = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Choice")]
        [Description("The name of the choice, unique on the character.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Choice")]
        [Description("Paths of the offered base weapons relative to Life Sim/Weapons, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string WeaponPaths
        {
            get
            {
                return _WeaponPaths;
            }

            set
            {
                _WeaponPaths = value;
            }
        }

        #endregion
    }
}
