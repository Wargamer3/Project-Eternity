using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has fewer free hands than a number.
    public sealed class CharacterFreeHandsBelowRequirement : LifeSimRequirement
    {
        private int _Hands = 2;

        public CharacterFreeHandsBelowRequirement()
            : this(null)
        {
        }

        public CharacterFreeHandsBelowRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Free Hands Below", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Hands = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Hands);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.GetFreeHandCount() < _Hands;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFreeHandsBelowRequirement NewRequirement = new CharacterFreeHandsBelowRequirement(Params);
            NewRequirement._Hands = _Hands;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterFreeHandsBelowRequirement CopyRequirement = (CharacterFreeHandsBelowRequirement)Copy;
            _Hands = CopyRequirement._Hands;
        }

        #region Properties

        [Category("Character")]
        [Description("The number its free hands are below.")]
        [DefaultValue(2)]
        public int Hands
        {
            get
            {
                return _Hands;
            }

            set
            {
                _Hands = value;
            }
        }

        #endregion
    }
}
