using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the effect is about to deal this much damage or less, or more when Excluded is true.
    public sealed class IncomingDamageAtMostRequirement : LifeSimRequirement
    {
        private int _Amount = 2;
        private int _LevelsPerPoint = 1;
        private bool _Excluded = false;

        public IncomingDamageAtMostRequirement()
            : this(null)
        {
        }

        public IncomingDamageAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Incoming Damage At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _LevelsPerPoint = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_LevelsPerPoint);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            int MostDamage = _Amount;
            if (_LevelsPerPoint > 0)
            {
                MostDamage += Params.BattleContext.Self.Level / _LevelsPerPoint;
            }

            int IncomingDamage = 0;
            foreach (KeyValuePair<string, int> TypeDamage in Params.DamageContext.DicDamageByType)
            {
                IncomingDamage += TypeDamage.Value;
            }

            bool IsAtMost = IncomingDamage <= MostDamage;
            return IsAtMost != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            IncomingDamageAtMostRequirement NewRequirement = new IncomingDamageAtMostRequirement(Params);
            NewRequirement._Amount = _Amount;
            NewRequirement._LevelsPerPoint = _LevelsPerPoint;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            IncomingDamageAtMostRequirement CopyRequirement = (IncomingDamageAtMostRequirement)Copy;
            _Amount = CopyRequirement._Amount;
            _LevelsPerPoint = CopyRequirement._LevelsPerPoint;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Damage")]
        [Description("The most damage, before the level of the character is added.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Damage")]
        [Description("How many levels of the character add 1 to the amount: 1 for its whole level. 0 when its level does not count.")]
        [DefaultValue(1)]
        public int LevelsPerPoint
        {
            get
            {
                return _LevelsPerPoint;
            }

            set
            {
                _LevelsPerPoint = value;
            }
        }

        [Category("Damage")]
        [Description("True for more damage than that.")]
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
