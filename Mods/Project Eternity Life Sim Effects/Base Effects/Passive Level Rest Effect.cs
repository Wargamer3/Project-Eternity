using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A night of rest gives the character more Hit Points, by its level.
    public sealed class PassiveLevelRestEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Level Rest";

        private int _HitPointsPerLevel = 1;

        public PassiveLevelRestEffect()
            : base(Name, false)
        {
        }

        public PassiveLevelRestEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPointsPerLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPointsPerLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterHealthRecovery HealthRecovery = Params.BattleContext.Self.HealthRecovery;
            HealthRecovery.SleepHitPointsPerLevel = Math.Max(HealthRecovery.SleepHitPointsPerLevel, _HitPointsPerLevel);
            return "Rests better";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLevelRestEffect NewEffect = new PassiveLevelRestEffect(Params);
            NewEffect._HitPointsPerLevel = _HitPointsPerLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLevelRestEffect CopyEffect = (PassiveLevelRestEffect)Copy;
            _HitPointsPerLevel = CopyEffect._HitPointsPerLevel;
        }

        #region Properties

        [Category("Rest")]
        [Description("The Hit Points a night of 8 hours adds for each level.")]
        [DefaultValue(1)]
        public int HitPointsPerLevel
        {
            get
            {
                return _HitPointsPerLevel;
            }

            set
            {
                _HitPointsPerLevel = value;
            }
        }

        #endregion
    }
}
