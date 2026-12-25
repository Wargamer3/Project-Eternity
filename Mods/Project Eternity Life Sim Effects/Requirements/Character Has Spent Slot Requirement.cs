using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character cast a spell from a slot today, at a rank that far below its highest spell slot at most. Its slots are those an effect that
    // recovers a slot can give back.
    public sealed class CharacterHasSpentSlotRequirement : LifeSimRequirement
    {
        private int _RanksBelowHighest = 0;

        public CharacterHasSpentSlotRequirement()
            : this(null)
        {
        }

        public CharacterHasSpentSlotRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Spent Slot", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RanksBelowHighest = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_RanksBelowHighest);
        }

        public override bool CanActivatePassive()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            return Combat.GetSpentSlotNames(Combat.GetHighestDailySpellSlotRank() - _RanksBelowHighest).Count > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasSpentSlotRequirement NewRequirement = new CharacterHasSpentSlotRequirement(Params);
            NewRequirement._RanksBelowHighest = _RanksBelowHighest;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasSpentSlotRequirement CopyRequirement = (CharacterHasSpentSlotRequirement)Copy;
            _RanksBelowHighest = CopyRequirement._RanksBelowHighest;
        }

        #region Properties

        [Category("Slot")]
        [Description("How many ranks below the highest spell slot the spent slot is at least. 0 for any.")]
        [DefaultValue(0)]
        public int RanksBelowHighest
        {
            get
            {
                return _RanksBelowHighest;
            }

            set
            {
                _RanksBelowHighest = value;
            }
        }

        #endregion
    }
}
