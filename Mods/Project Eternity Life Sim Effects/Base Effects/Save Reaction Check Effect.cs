using System.IO;
using ProjectEternity.Core;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reactor rolls a skill check, as a Performance against a song, and the creatures the reaction reaches (SaveReaction) use its degree against the save's DC
    // when it is better than their save's. Added at the Before Save moment.
    public sealed class SaveReactionCheckEffect : LifeSimEffect
    {
        public enum Skills : byte { Acrobatics, Athletics, Performance, Stealth }

        public const string Name = "Life Sim Save Reaction Check";

        private Skills _Skill = Skills.Performance;

        public SaveReactionCheckEffect()
            : base(Name, false)
        {
        }

        public SaveReactionCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skill = (Skills)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Skill);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Reactor = Params.BattleContext.Self;
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            UsedReaction.HasCheck = true;
            UsedReaction.CheckNatural = LifeSimCombatOperations.RollCheckNatural(Reactor, CheckEvent.CheckKinds.Skill, _Skill.ToString(), RandomHelper.Next(20) + 1);
            UsedReaction.CheckModifier = Reactor.Combat.GetSkillCheckModifier(_Skill.ToString());
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" rolls ").AddAction(_Skill.ToString()).AddText(": ")
                .AddNumber(UsedReaction.CheckNatural + UsedReaction.CheckModifier).AddText("."));
            // The check stands against the DC of the save it helps.
            StrikeDegree CheckDegree = PracticeMath.Degree(UsedReaction.CheckNatural, UsedReaction.CheckModifier, 0, Params.SaveContext.Save.DC);
            LifeSimCombatOperations.OfferCheckResult(new CheckEvent(Reactor, CheckEvent.CheckKinds.Skill, _Skill.ToString(), CheckDegree));

            return "Save check";
        }

        // The AI rolls its check for the save of a creature that isn't its foe.
        public override bool PreviewForAI()
        {
            DefensiveSave Save = Params.SaveContext.Save;
            return !Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Save.Defender);
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionCheckEffect NewEffect = new SaveReactionCheckEffect(Params);

            NewEffect._Skill = _Skill;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionCheckEffect CopyEffect = (SaveReactionCheckEffect)Copy;

            _Skill = CopyEffect._Skill;
        }

        #region Properties

        [Category("Save")]
        [Description("The skill of the check the reactor rolls.")]
        [DefaultValue(Skills.Performance)]
        public Skills Skill
        {
            get
            {
                return _Skill;
            }
            set
            {
                _Skill = value;
            }
        }

        #endregion
    }
}
