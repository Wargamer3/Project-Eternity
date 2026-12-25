using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character is wounded, or while it is not when excluded.
    public sealed class CharacterWoundedRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public CharacterWoundedRequirement()
            : this(null)
        {
        }

        public CharacterWoundedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Wounded", Params)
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
            bool IsWounded = Params.BattleContext.Self.Combat.Wounded > 0;
            return IsWounded != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWoundedRequirement NewRequirement = new CharacterWoundedRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWoundedRequirement CopyRequirement = (CharacterWoundedRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Condition")]
        [Description("Valid while the character is not wounded instead.")]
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
