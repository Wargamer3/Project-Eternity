using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character made an attack this turn, as a Strike or a Shove, or none when it is excluded.
    public sealed class CharacterAttackedThisTurnRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public CharacterAttackedThisTurnRequirement()
            : this(null)
        {
        }

        public CharacterAttackedThisTurnRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Attacked This Turn", Params)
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
            return Params.BattleContext.Self.Combat.StrikesThisTurn > 0 != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAttackedThisTurnRequirement NewRequirement = new CharacterAttackedThisTurnRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAttackedThisTurnRequirement CopyRequirement = (CharacterAttackedThisTurnRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Attack")]
        [Description("True for a character that made no attack this turn.")]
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
