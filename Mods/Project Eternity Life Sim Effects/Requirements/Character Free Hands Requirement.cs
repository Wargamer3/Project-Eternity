using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has this many free hands or more, as a spell that makes a shield in a free hand. At the Spell Cast Check moment, the spell user.
    public sealed class CharacterFreeHandsRequirement : LifeSimRequirement
    {
        private int _Hands = 1;

        public CharacterFreeHandsRequirement()
            : this(null)
        {
        }

        public CharacterFreeHandsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Free Hands", Params)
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
            return Params.BattleContext.Self.Combat.GetFreeHandCount() >= _Hands;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterFreeHandsRequirement NewRequirement = new CharacterFreeHandsRequirement(Params);

            NewRequirement._Hands = _Hands;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterFreeHandsRequirement CopyRequirement = (CharacterFreeHandsRequirement)Copy;

            _Hands = CopyRequirement._Hands;
        }

        #region Properties

        [Category("Character")]
        [Description("The free hands the character needs.")]
        [DefaultValue(1)]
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
