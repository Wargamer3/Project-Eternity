using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has at most a part of its Hit Points, as half of them.
    public sealed class CharacterHitPointsAtMostRequirement : LifeSimRequirement
    {
        private int _Percent = 50;

        public CharacterHitPointsAtMostRequirement()
            : this(null)
        {
        }

        public CharacterHitPointsAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Hit Points At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Character = Params.BattleContext.Self;
            return Character.CurrentHP * 100 <= Character.MaxHP * _Percent;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHitPointsAtMostRequirement NewRequirement = new CharacterHitPointsAtMostRequirement(Params);
            NewRequirement._Percent = _Percent;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHitPointsAtMostRequirement CopyRequirement = (CharacterHitPointsAtMostRequirement)Copy;
            _Percent = CopyRequirement._Percent;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The percentage of its maximum Hit Points.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
