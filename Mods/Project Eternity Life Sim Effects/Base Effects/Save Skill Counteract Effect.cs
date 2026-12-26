using ProjectEternity.Core;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character attempts to counteract the effect it saves against with a skill, at a rank of half its level rounded up. A success spares the character alone. Goes with a
    // reaction before a save.
    public sealed class SaveSkillCounteractEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Skill Counteract";

        private string _Skill = "Intimidation";
        private string _ActionPath = "";

        public SaveSkillCounteractEffect()
            : base(Name, false)
        {
        }

        public SaveSkillCounteractEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skill = BR.ReadString();
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Skill);
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return Params.SaveContext.Save != null && Params.SaveContext.Save.Effect.Source != null;
        }

        // The AI scoffs at the effects of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SaveContext.Save.Effect.Source);
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Defender = BattleContext.Self;
            Skirmish Fight = BattleContext.Fight;
            DefensiveSave CounteredSave = Params.SaveContext.Save;
            TriggeringSpell CounteredSpell = CounteredSave.Effect.Spell;
            int EffectRank = PracticeMath.CantripRank(CounteredSave.Effect.Source.Level);
            if (CounteredSpell != null)
            {
                EffectRank = CounteredSpell.CastRank;
            }

            StrikeDegree Degree = FightRoll.RollCheck(Defender, CheckEvent.CheckKinds.Skill, _Skill, RandomHelper.Next(20) + 1, Defender.Combat.GetSkillCheckModifier(_Skill),
                Defender.Combat.CircumstancePenalty(_Skill), CounteredSave.DC);
            bool IsCountered = CounteractRules.Counteracts(Degree, PracticeMath.CantripRank(Defender.Level), EffectRank);
            CombatLogLine CounteractLine = new CombatLogLine().AddCombatant(Defender).AddText(" scoffs at ").AddAction(CounteredSave.Effect.EffectName).AddText(": ").AddDegree(Degree);
            if (IsCountered)
            {
                CounteredSave.IsSpared = true;
                CounteractLine.AddText(", it does nothing");
            }

            Fight.ReportOutcome(CounteractLine.AddText("."));
            if (IsCountered && _ActionPath.Length > 0)
            {
                Fight.StartSequence(new EncounterFollowUpAction(Fight, new CastableSpell(Defender, new Spell(_ActionPath)), CounteredSave.Effect.Source), Defender);
            }

            return _Skill + " counteract check";
        }

        protected override BaseEffect DoCopy()
        {
            SaveSkillCounteractEffect NewEffect = new SaveSkillCounteractEffect(Params);
            NewEffect._Skill = _Skill;
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveSkillCounteractEffect CopyEffect = (SaveSkillCounteractEffect)Copy;
            _Skill = CopyEffect._Skill;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Counteract")]
        [Description("The skill of the check.")]
        [DefaultValue("Intimidation")]
        public string Skill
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

        [Category("Counteract")]
        [Description("Path of the action used on the source of the effect after a success, under Life Sim/Spells without the extension. Empty for none.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
