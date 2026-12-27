using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The condition the opponent just gained comes from the character. At the Gains Condition moment.
    public sealed class GainedConditionFromCharacterRequirement : LifeSimRequirement
    {
        private string _SpellPath = "";

        public GainedConditionFromCharacterRequirement()
            : this(null)
        {
        }

        public GainedConditionFromCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Gained Condition From Character", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Params.BattleContext.Opponent == Self || (GainedCondition.OriginCreature != Self && GainedCondition.Source != Self))
            {
                return false;
            }

            if (_SpellPath.Length == 0)
            {
                return true;
            }

            return GainedCondition.OriginSpell != null && string.Equals(GainedCondition.OriginSpell.CastSpell.RelativePath, _SpellPath, StringComparison.OrdinalIgnoreCase);
        }

        public override BaseSkillRequirement Copy()
        {
            GainedConditionFromCharacterRequirement NewRequirement = new GainedConditionFromCharacterRequirement(Params);
            NewRequirement._SpellPath = _SpellPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            GainedConditionFromCharacterRequirement CopyRequirement = (GainedConditionFromCharacterRequirement)Copy;
            _SpellPath = CopyRequirement._SpellPath;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The only spell or action of the character it can come from, by its path under Life Sim/Spells. Empty for any.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }

            set
            {
                _SpellPath = value;
            }
        }

        #endregion
    }
}
