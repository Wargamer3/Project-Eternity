using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a sense other than sight that only tells it about the creatures with a condition, as one that smells fear. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveSenseOfConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Sense Of Condition";

        private int _RangeFeet = 60;
        private bool _IsPrecise = false;
        private string _ConditionNames = "Frightened";

        public PassiveSenseOfConditionEffect()
            : base(Name, false)
        {
        }

        public PassiveSenseOfConditionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _IsPrecise = BR.ReadBoolean();
            _ConditionNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_IsPrecise);
            BW.Write(_ConditionNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPassiveSense.Add(new ActiveSpellSense(_RangeFeet, _IsPrecise, "", "", "", "", false, _ConditionNames, false));
            return "Senses " + _ConditionNames + " " + _RangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSenseOfConditionEffect NewEffect = new PassiveSenseOfConditionEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._IsPrecise = _IsPrecise;
            NewEffect._ConditionNames = _ConditionNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSenseOfConditionEffect CopyEffect = (PassiveSenseOfConditionEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _IsPrecise = CopyEffect._IsPrecise;
            _ConditionNames = CopyEffect._ConditionNames;
        }

        #region Properties

        [Category("Sense")]
        [Description("How far the sense reaches, in feet.")]
        [DefaultValue(60)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Sense")]
        [Description("The sense tells where a creature is as clear sight does.")]
        [DefaultValue(false)]
        public bool IsPrecise
        {
            get
            {
                return _IsPrecise;
            }

            set
            {
                _IsPrecise = value;
            }
        }

        [Category("Sense")]
        [Description("The names of the conditions, separated by |, one of which a creature needs to be sensed.")]
        [DefaultValue("Frightened")]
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
