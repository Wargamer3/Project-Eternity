using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has fewer Hit Points than a number.
    public sealed class CharacterHitPointsBelowRequirement : LifeSimRequirement
    {
        private int _HitPoints = 20;

        public CharacterHitPointsBelowRequirement()
            : this(null)
        {
        }

        public CharacterHitPointsBelowRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Hit Points Below", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HitPoints = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_HitPoints);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.CurrentHP < _HitPoints;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHitPointsBelowRequirement NewRequirement = new CharacterHitPointsBelowRequirement(Params);
            NewRequirement._HitPoints = _HitPoints;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHitPointsBelowRequirement CopyRequirement = (CharacterHitPointsBelowRequirement)Copy;
            _HitPoints = CopyRequirement._HitPoints;
        }

        #region Properties

        [Category("Character")]
        [Description("The number the Hit Points of the character are below.")]
        [DefaultValue(20)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        #endregion
    }
}
