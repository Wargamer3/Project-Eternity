using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the level of the opponent is at most that of the character, or a few more.
    public sealed class OpponentLevelAtMostRequirement : LifeSimRequirement
    {
        private int _LevelsAbove = 0;

        public OpponentLevelAtMostRequirement()
            : this(null)
        {
        }

        public OpponentLevelAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Level At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LevelsAbove = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_LevelsAbove);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.Level <= Params.BattleContext.Self.Level + _LevelsAbove;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentLevelAtMostRequirement NewRequirement = new OpponentLevelAtMostRequirement(Params);
            NewRequirement._LevelsAbove = _LevelsAbove;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentLevelAtMostRequirement CopyRequirement = (OpponentLevelAtMostRequirement)Copy;
            _LevelsAbove = CopyRequirement._LevelsAbove;
        }

        #region Properties

        [Category("Opponent")]
        [Description("How many levels above that of the character it can be.")]
        [DefaultValue(0)]
        public int LevelsAbove
        {
            get
            {
                return _LevelsAbove;
            }

            set
            {
                _LevelsAbove = value;
            }
        }

        #endregion
    }
}
