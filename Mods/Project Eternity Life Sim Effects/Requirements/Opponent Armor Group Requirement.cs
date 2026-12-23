using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent wears an armor of one of the groups, as chain or plate for a creature in metal.
    public sealed class OpponentArmorGroupRequirement : LifeSimRequirement
    {
        private string _ArmorGroups = "Chain|Plate";
        private bool _Excluded = false;

        public OpponentArmorGroupRequirement()
            : this(null)
        {
        }

        public OpponentArmorGroupRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Armor Group", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ArmorGroups = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ArmorGroups);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            Armor WornArmor = Params.BattleContext.Opponent.Combat.WornArmor;
            bool WearsListedArmor = WornArmor != null && Array.IndexOf(_ArmorGroups.Split('|', StringSplitOptions.TrimEntries), WornArmor.Group) >= 0;
            return WearsListedArmor != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentArmorGroupRequirement NewRequirement = new OpponentArmorGroupRequirement(Params);
            NewRequirement._ArmorGroups = _ArmorGroups;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentArmorGroupRequirement CopyRequirement = (OpponentArmorGroupRequirement)Copy;
            _ArmorGroups = CopyRequirement._ArmorGroups;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The names of the armor groups, separated by |.")]
        [DefaultValue("Chain|Plate")]
        public string ArmorGroups
        {
            get
            {
                return _ArmorGroups;
            }
            set
            {
                _ArmorGroups = value;
            }
        }

        [Category("Opponent")]
        [Description("True when the opponent must not be so.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
