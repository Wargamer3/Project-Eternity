using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character takes its turn in a fight, or during the turn of another creature when excluded.
    public sealed class CharacterOwnTurnRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public CharacterOwnTurnRequirement()
            : this(null)
        {
        }

        public CharacterOwnTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Own Turn", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Self.Combat.CombatEncounter == null)
            {
                return false;
            }

            return (Self.Combat.CombatEncounter.Fight.Acting == Self) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterOwnTurnRequirement NewRequirement = new CharacterOwnTurnRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterOwnTurnRequirement CopyRequirement = (CharacterOwnTurnRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Turn")]
        [Description("Valid during the turn of another creature instead.")]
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
