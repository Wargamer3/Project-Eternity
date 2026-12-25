using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has uses left today of something it can only use so many times a day. The Spell Daily Use effect counts them.
    public sealed class CharacterDailyUsesLeftRequirement : LifeSimRequirement
    {
        private string _UseName = "";
        private int _UsesPerDay = 1;
        private bool _AddsLevel = false;

        public CharacterDailyUsesLeftRequirement()
            : this(null)
        {
        }

        public CharacterDailyUsesLeftRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Daily Uses Left", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _UseName = BR.ReadString();
            _UsesPerDay = BR.ReadInt32();
            _AddsLevel = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_UseName);
            BW.Write(_UsesPerDay);
            BW.Write(_AddsLevel);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Character = Params.BattleContext.Self;
            int MaximumUses = _UsesPerDay;
            if (_AddsLevel)
            {
                MaximumUses += Character.Level;
            }

            return Character.Combat.InnateUses.GetUseCount(_UseName) < MaximumUses;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterDailyUsesLeftRequirement NewRequirement = new CharacterDailyUsesLeftRequirement(Params);
            NewRequirement._UseName = _UseName;
            NewRequirement._UsesPerDay = _UsesPerDay;
            NewRequirement._AddsLevel = _AddsLevel;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterDailyUsesLeftRequirement CopyRequirement = (CharacterDailyUsesLeftRequirement)Copy;
            _UseName = CopyRequirement._UseName;
            _UsesPerDay = CopyRequirement._UsesPerDay;
            _AddsLevel = CopyRequirement._AddsLevel;
        }

        #region Properties

        [Category("Use")]
        [Description("What is used, the same as in the effect that counts its uses.")]
        [DefaultValue("")]
        public string UseName
        {
            get
            {
                return _UseName;
            }
            set
            {
                _UseName = value;
            }
        }

        [Category("Use")]
        [Description("How many times a day it can be used, besides those its level gives.")]
        [DefaultValue(1)]
        public int UsesPerDay
        {
            get
            {
                return _UsesPerDay;
            }
            set
            {
                _UsesPerDay = value;
            }
        }

        [Category("Use")]
        [Description("The character can use it as many times more as its level.")]
        [DefaultValue(false)]
        public bool AddsLevel
        {
            get
            {
                return _AddsLevel;
            }
            set
            {
                _AddsLevel = value;
            }
        }

        #endregion
    }
}
