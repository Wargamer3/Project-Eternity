using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The dead creatures the spell reaches come back to life as it is cast, before the rest of what it does. Its target check says which of the dead it can reach, with
    // Opponent Dead. Runs at the Spell Cast moment.
    public sealed class SpellRaisesDeadEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Dead";

        private int _HitPoints = 1;
        private int _AddedWounds = 0;
        private string _ConditionName = "";
        private int _ConditionValue = 1;
        private int _ConditionRounds = 0;

        public SpellRaisesDeadEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesDeadEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
            _AddedWounds = BR.ReadInt32();
            _ConditionName = BR.ReadString();
            _ConditionValue = BR.ReadInt32();
            _ConditionRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
            BW.Write(_AddedWounds);
            BW.Write(_ConditionName);
            BW.Write(_ConditionValue);
            BW.Write(_ConditionRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.DeadRaise = new SpellDeadRaise(_HitPoints, _AddedWounds, _ConditionName, _ConditionValue, _ConditionRounds);
            return "Raises the dead";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesDeadEffect NewEffect = new SpellRaisesDeadEffect(Params);
            NewEffect._HitPoints = _HitPoints;
            NewEffect._AddedWounds = _AddedWounds;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._ConditionValue = _ConditionValue;
            NewEffect._ConditionRounds = _ConditionRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesDeadEffect CopyEffect = (SpellRaisesDeadEffect)Copy;
            _HitPoints = CopyEffect._HitPoints;
            _AddedWounds = CopyEffect._AddedWounds;
            _ConditionName = CopyEffect._ConditionName;
            _ConditionValue = CopyEffect._ConditionValue;
            _ConditionRounds = CopyEffect._ConditionRounds;
        }

        #region Properties

        [Category("Effects")]
        [Description("The Hit Points they come back with. 0 to have them unconscious until something heals them, as the healing of the same spell.")]
        [DefaultValue(1)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Effects")]
        [Description("How much more wounded they are.")]
        [DefaultValue(0)]
        public int AddedWounds
        {
            get
            {
                return _AddedWounds;
            }

            set
            {
                _AddedWounds = value;
            }
        }

        [Category("Effects")]
        [Description("The name of a condition they come back with. Empty for none.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Effects")]
        [Description("Its value.")]
        [DefaultValue(1)]
        public int ConditionValue
        {
            get
            {
                return _ConditionValue;
            }

            set
            {
                _ConditionValue = value;
            }
        }

        [Category("Effects")]
        [Description("How many rounds it lasts, as 14400 for a day. 0 for no end.")]
        [DefaultValue(0)]
        public int ConditionRounds
        {
            get
            {
                return _ConditionRounds;
            }

            set
            {
                _ConditionRounds = value;
            }
        }

        #endregion
    }
}
