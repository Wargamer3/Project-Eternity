using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the roll made against the character is of the kind and has the degree asked, as a save it fails without failing critically.
    public sealed class DefensiveRollDegreeRequirement : LifeSimRequirement
    {
        private DefensiveRollKinds _RollKind = DefensiveRollKinds.Save;
        private StrikeDegree _Degree = StrikeDegree.Failure;

        public DefensiveRollDegreeRequirement()
            : this(null)
        {
        }

        public DefensiveRollDegreeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Defensive Roll Degree", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RollKind = (DefensiveRollKinds)BR.ReadByte();
            _Degree = (StrikeDegree)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_RollKind);
            BW.Write((byte)_Degree);
        }

        public override bool CanActivatePassive()
        {
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            return RollContext.RollKind == _RollKind && RollContext.Degree == _Degree;
        }

        public override BaseSkillRequirement Copy()
        {
            DefensiveRollDegreeRequirement NewRequirement = new DefensiveRollDegreeRequirement(Params);

            NewRequirement._RollKind = _RollKind;
            NewRequirement._Degree = _Degree;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DefensiveRollDegreeRequirement CopyRequirement = (DefensiveRollDegreeRequirement)Copy;

            _RollKind = CopyRequirement._RollKind;
            _Degree = CopyRequirement._Degree;
        }

        #region Properties

        [Category("Roll")]
        [Description("The kind of roll made against the character: an attack against it, or its saving throw.")]
        [DefaultValue(DefensiveRollKinds.Save)]
        public DefensiveRollKinds RollKind
        {
            get
            {
                return _RollKind;
            }
            set
            {
                _RollKind = value;
            }
        }

        [Category("Roll")]
        [Description("The degree the roll must have, from the side of whoever rolled it: Failure for a save the character fails without failing critically.")]
        [DefaultValue(StrikeDegree.Failure)]
        public StrikeDegree Degree
        {
            get
            {
                return _Degree;
            }
            set
            {
                _Degree = value;
            }
        }

        #endregion
    }
}
