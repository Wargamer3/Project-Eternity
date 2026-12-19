using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character's class gives at most this many Hit Points per level, such as the 8 that a resiliency archetype feat asks for.
    public sealed class ClassHitPointsUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Class Hit Points";

        private int _MaximumHitPoints = 0;

        public ClassHitPointsUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            if (Params.Owner.Class == null)
            {
                return false;
            }

            return Params.Owner.Class.BaseHP <= _MaximumHitPoints;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_MaximumHitPoints);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new ClassHitPointsUnlockRequirementEvaluator { _MaximumHitPoints = _MaximumHitPoints };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new ClassHitPointsUnlockRequirementEvaluator { _MaximumHitPoints = BR.ReadInt32() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Most Hit Points per level the character's class can give, before the Constitution modifier.")]
        [DefaultValue(0)]
        public int MaximumHitPoints
        {
            get
            {
                return _MaximumHitPoints;
            }

            set
            {
                _MaximumHitPoints = value;
            }
        }

        #endregion
    }
}
