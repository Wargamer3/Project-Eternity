using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character adds its level, or a little less, to the checks of the skills it isn't trained in. The highest one counts.
    public sealed class UnlockableUntrainedSkillBonus : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Untrained Skill Bonus";

        private int _LevelReduction = 0;

        public UnlockableUntrainedSkillBonus()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            AutomaticBonuses Bonuses = Params.Owner.AutomaticBonuses;
            Bonuses.UntrainedSkillBonus = Math.Max(Bonuses.UntrainedSkillBonus, Params.Owner.Level - _LevelReduction);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_LevelReduction);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableUntrainedSkillBonus NewUnlockable = new UnlockableUntrainedSkillBonus();
            NewUnlockable._LevelReduction = _LevelReduction;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableUntrainedSkillBonus NewUnlockable = new UnlockableUntrainedSkillBonus();
            NewUnlockable._LevelReduction = BR.ReadInt32();
            return NewUnlockable;
        }

        #region Properties

        [Category("Untrained Skill Bonus")]
        [Description("How much lower than its level the bonus is.")]
        [DefaultValue(0)]
        public int LevelReduction
        {
            get
            {
                return _LevelReduction;
            }

            set
            {
                _LevelReduction = value;
            }
        }

        #endregion
    }
}
