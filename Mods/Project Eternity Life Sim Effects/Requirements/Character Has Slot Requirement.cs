using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character has a spell slot left, whatever spell it holds.
    public sealed class CharacterHasSlotRequirement : LifeSimRequirement
    {
        private int _MinimumRank = 1;

        public CharacterHasSlotRequirement()
            : this(null)
        {
        }

        public CharacterHasSlotRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Slot", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumRank);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Combat.GetHighestUnspentSlotRank() >= _MinimumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasSlotRequirement NewRequirement = new CharacterHasSlotRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasSlotRequirement CopyRequirement = (CharacterHasSlotRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Slot")]
        [Description("The lowest rank of the slot.")]
        [DefaultValue(1)]
        public int MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
