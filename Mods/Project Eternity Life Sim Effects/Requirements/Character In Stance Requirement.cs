using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character is in the stance, or while it is not.
    public sealed class CharacterInStanceRequirement : LifeSimRequirement
    {
        private string _StancePath = "";
        private bool _Excluded = false;

        public CharacterInStanceRequirement()
            : this(null)
        {
        }

        public CharacterInStanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character In Stance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.IsInStance(_StancePath) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterInStanceRequirement NewRequirement = new CharacterInStanceRequirement(Params);

            NewRequirement._StancePath = _StancePath;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterInStanceRequirement CopyRequirement = (CharacterInStanceRequirement)Copy;

            _StancePath = CopyRequirement._StancePath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("Capability path of the stance the character must be in.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Character")]
        [Description("Valid while the character is not in the stance instead.")]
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
