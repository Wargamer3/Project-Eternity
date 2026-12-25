using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is a companion of the character's own, of the class given, or when it is any other creature: a familiar can't shelter itself.
    public sealed class OpponentOwnCompanionRequirement : LifeSimRequirement
    {
        private string _CompanionClassPath = "";
        private bool _Excluded = false;

        public OpponentOwnCompanionRequirement()
            : this(null)
        {
        }

        public OpponentOwnCompanionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Own Companion", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionClassPath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            bool IsOwnCompanion = Opponent.Combat.Owner == Params.BattleContext.Self && (_CompanionClassPath.Length == 0 || Opponent.Class.RelativePath == _CompanionClassPath);
            return IsOwnCompanion != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentOwnCompanionRequirement NewRequirement = new OpponentOwnCompanionRequirement(Params);

            NewRequirement._CompanionClassPath = _CompanionClassPath;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentOwnCompanionRequirement CopyRequirement = (OpponentOwnCompanionRequirement)Copy;

            _CompanionClassPath = CopyRequirement._CompanionClassPath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Companion")]
        [Description("The class of the companion, such as the familiar class. Empty for any companion of the character.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }
            set
            {
                _CompanionClassPath = value;
            }
        }

        [Category("Companion")]
        [Description("True when the opponent must not be such a companion, as a familiar a spell has fly to another creature.")]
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
