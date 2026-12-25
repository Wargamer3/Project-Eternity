using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has as many Focus Points, or when it has fewer once Excluded is true.
    public sealed class CharacterHasFocusPointRequirement : LifeSimRequirement
    {
        private int _Points = 1;
        private bool _Excluded = false;

        public CharacterHasFocusPointRequirement()
            : this(null)
        {
        }

        public CharacterHasFocusPointRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Focus Point", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Points);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            bool HasPoints = Params.BattleContext.Self.Combat.Focus.Points >= _Points;
            return HasPoints != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasFocusPointRequirement NewRequirement = new CharacterHasFocusPointRequirement(Params);
            NewRequirement._Points = _Points;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasFocusPointRequirement CopyRequirement = (CharacterHasFocusPointRequirement)Copy;
            _Points = CopyRequirement._Points;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Focus")]
        [Description("How many Focus Points it needs.")]
        [DefaultValue(1)]
        public int Points
        {
            get
            {
                return _Points;
            }

            set
            {
                _Points = value;
            }
        }

        [Category("Focus")]
        [Description("The character must have fewer instead.")]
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
