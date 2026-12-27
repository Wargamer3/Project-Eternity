using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Changes the result of the checks others make against the character for some actions, as a failure to Grapple it that is always a critical one.
    public sealed class PassiveOpponentCheckChangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Opponent Check Change";

        private string _ActionNames = "Grapple";
        private string _RolledDegrees = "Failure";
        private StrikeDegree _FinalDegree = StrikeDegree.CriticalFailure;
        private string _DailyUseName = "";

        public PassiveOpponentCheckChangeEffect()
            : base(Name, false)
        {
        }

        public PassiveOpponentCheckChangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionNames = BR.ReadString();
            _RolledDegrees = BR.ReadString();
            _FinalDegree = (StrikeDegree)BR.ReadByte();
            _DailyUseName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionNames);
            BW.Write(_RolledDegrees);
            BW.Write((byte)_FinalDegree);
            BW.Write(_DailyUseName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListOpponentCheckChange.Add(new OpponentCheckChange(_ActionNames, _RolledDegrees, _FinalDegree, _DailyUseName));
            return "Changes " + _ActionNames;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveOpponentCheckChangeEffect NewEffect = new PassiveOpponentCheckChangeEffect(Params);
            NewEffect._ActionNames = _ActionNames;
            NewEffect._RolledDegrees = _RolledDegrees;
            NewEffect._FinalDegree = _FinalDegree;
            NewEffect._DailyUseName = _DailyUseName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveOpponentCheckChangeEffect CopyEffect = (PassiveOpponentCheckChangeEffect)Copy;
            _ActionNames = CopyEffect._ActionNames;
            _RolledDegrees = CopyEffect._RolledDegrees;
            _FinalDegree = CopyEffect._FinalDegree;
            _DailyUseName = CopyEffect._DailyUseName;
        }

        #region Properties

        [Category("Check")]
        [Description("The actions the checks are for, separated by |.")]
        [DefaultValue("Grapple")]
        public string ActionNames
        {
            get
            {
                return _ActionNames;
            }

            set
            {
                _ActionNames = value;
            }
        }

        [Category("Check")]
        [Description("The degrees that change, separated by |, as Failure|CriticalFailure.")]
        [DefaultValue("Failure")]
        public string RolledDegrees
        {
            get
            {
                return _RolledDegrees;
            }

            set
            {
                _RolledDegrees = value;
            }
        }

        [Category("Check")]
        [Description("What they become.")]
        [DefaultValue(StrikeDegree.CriticalFailure)]
        public StrikeDegree FinalDegree
        {
            get
            {
                return _FinalDegree;
            }

            set
            {
                _FinalDegree = value;
            }
        }

        [Category("Check")]
        [Description("The name of an ability that does so once a day. Empty for each check.")]
        [DefaultValue("")]
        public string DailyUseName
        {
            get
            {
                return _DailyUseName;
            }

            set
            {
                _DailyUseName = value;
            }
        }

        #endregion
    }
}
