using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stage of an affliction: the damage a creature takes as it reaches the stage, the conditions it has while it stays there, and how long the stage lasts before the next save.
    public class AfflictionStage
    {
        private int _DurationValue;
        private Affliction.TimeUnits _DurationUnit;
        private readonly List<AfflictionDamage> _ListDamage;
        private readonly List<AfflictionCondition> _ListCondition;

        public AfflictionStage()
        {
            _DurationValue = 1;
            _DurationUnit = Affliction.TimeUnits.Rounds;
            _ListDamage = new List<AfflictionDamage>();
            _ListCondition = new List<AfflictionCondition>();
        }

        public AfflictionStage(BinaryReader BR)
            : this()
        {
            _DurationValue = BR.ReadInt32();
            _DurationUnit = (Affliction.TimeUnits)BR.ReadByte();
            byte DamageCount = BR.ReadByte();
            for (int D = 0; D < DamageCount; ++D)
            {
                _ListDamage.Add(new AfflictionDamage(BR));
            }

            byte ConditionCount = BR.ReadByte();
            for (int C = 0; C < ConditionCount; ++C)
            {
                _ListCondition.Add(new AfflictionCondition(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_DurationValue);
            BW.Write((byte)_DurationUnit);
            BW.Write((byte)_ListDamage.Count);
            foreach (AfflictionDamage SavedDamage in _ListDamage)
            {
                SavedDamage.Write(BW);
            }

            BW.Write((byte)_ListCondition.Count);
            foreach (AfflictionCondition SavedCondition in _ListCondition)
            {
                SavedCondition.Write(BW);
            }
        }

        public override string ToString()
        {
            return _ListDamage.Count + " damage, " + _ListCondition.Count + " conditions, " + _DurationValue + " " + _DurationUnit;
        }

        #region Properties

        [Category("Stage")]
        [Description("How long the stage lasts before the next save, in DurationUnit.")]
        [DefaultValue(1)]
        public int DurationValue
        {
            get
            {
                return _DurationValue;
            }
            set
            {
                _DurationValue = value;
            }
        }

        [Category("Stage")]
        [Description("The unit of the stage's duration.")]
        [DefaultValue(Affliction.TimeUnits.Rounds)]
        public Affliction.TimeUnits DurationUnit
        {
            get
            {
                return _DurationUnit;
            }
            set
            {
                _DurationUnit = value;
            }
        }

        [Category("Stage")]
        [Description("The damage a creature takes as it reaches the stage.")]
        public List<AfflictionDamage> Damages
        {
            get
            {
                return _ListDamage;
            }
        }

        [Category("Stage")]
        [Description("The conditions a creature has while it stays at the stage.")]
        public List<AfflictionCondition> Conditions
        {
            get
            {
                return _ListCondition;
            }
        }

        #endregion
    }
}
