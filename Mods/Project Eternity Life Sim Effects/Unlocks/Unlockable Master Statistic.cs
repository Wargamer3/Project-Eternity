using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Statistics of a companion that follow its master instead of its own attributes, such as a familiar's saves and AC equal to its master's,
    // or its Stealth equal to its level plus 3, or plus its master's spellcasting attribute modifier when that is higher.
    public class UnlockableMasterStatistic : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Master Statistic";

        private string _StatisticNames = "";
        private MasterStatistic.Sources _Source = MasterStatistic.Sources.MasterValue;
        private int _LevelBonus = 0;
        private bool _UsesSpellcastingAttribute = false;

        public UnlockableMasterStatistic()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            MasterStatistic FollowedStatistic = new MasterStatistic(_Source, _LevelBonus, _UsesSpellcastingAttribute);
            foreach (string StatisticName in _StatisticNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.Owner.MasterStatistics.SetMasterStatistic(StatisticName, FollowedStatistic);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StatisticNames);
            BW.Write((byte)_Source);
            BW.Write(_LevelBonus);
            BW.Write(_UsesSpellcastingAttribute);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableMasterStatistic { _StatisticNames = _StatisticNames, _Source = _Source, _LevelBonus = _LevelBonus, _UsesSpellcastingAttribute = _UsesSpellcastingAttribute };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableMasterStatistic { _StatisticNames = BR.ReadString(), _Source = (MasterStatistic.Sources)BR.ReadByte(), _LevelBonus = BR.ReadInt32(), _UsesSpellcastingAttribute = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Master Statistic")]
        [Description("Names of the statistics that follow the master, separated by |: AC or a proficiency name, such as Fortitude or Stealth.")]
        [DefaultValue("")]
        public string StatisticNames
        {
            get
            {
                return _StatisticNames;
            }

            set
            {
                _StatisticNames = value;
            }
        }

        [Category("Master Statistic")]
        [Description("MasterValue copies the master's own value of each statistic. Level uses the companion's level plus the level bonus.")]
        [DefaultValue(MasterStatistic.Sources.MasterValue)]
        public MasterStatistic.Sources Source
        {
            get
            {
                return _Source;
            }

            set
            {
                _Source = value;
            }
        }

        [Category("Master Statistic")]
        [Description("Bonus added to the companion's level when the source is Level, such as 3 for a familiar's Perception.")]
        [DefaultValue(0)]
        public int LevelBonus
        {
            get
            {
                return _LevelBonus;
            }

            set
            {
                _LevelBonus = value;
            }
        }

        [Category("Master Statistic")]
        [Description("When the source is Level, uses the master's highest spellcasting attribute modifier instead of the level bonus when it is higher.")]
        [DefaultValue(false)]
        public bool UsesSpellcastingAttribute
        {
            get
            {
                return _UsesSpellcastingAttribute;
            }

            set
            {
                _UsesSpellcastingAttribute = value;
            }
        }

        #endregion
    }
}
