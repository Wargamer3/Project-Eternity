using System;
using ProjectEternity.Core;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A counteract check against the effect the character is about to save against, with its class DC or its best spell DC less 10 and a rank of half its level. When it
    // counteracts, the effect does nothing to the other creatures of the area; the character still saves. Runs at the Before Save moment.
    public sealed class SaveCounteractSparesOthersEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Counteract Spares Others";

        private string _ConditionName = "";

        public SaveCounteractSparesOthersEffect()
            : base(Name, false)
        {
        }

        public SaveCounteractSparesOthersEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Defender = BattleContext.Self;
            SaveEffect CounteredEffect = Params.SaveContext.Save.Effect;
            int CounteractRank = CounteractRules.GetCreatureCounteractRank(Defender.Level);
            int EffectRank = CounteractRules.GetCreatureCounteractRank(CounteredEffect.Source.Level);
            if (CounteredEffect.Spell != null)
            {
                EffectRank = CounteredEffect.Spell.CastRank;
            }

            int Modifier = Math.Max(ClassDifficulty.GetClassDC(Defender), Defender.Combat.GetBestSpellDifficultyClass()) - 10;
            StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Modifier, 0, Params.SaveContext.Save.DC);
            CombatLogLine CounteractLine = new CombatLogLine().AddCombatant(Defender).AddText(" draws in ").AddAction(CounteredEffect.EffectName).AddText(": ").AddDegree(Degree);
            if (CounteractRules.Counteracts(Degree, CounteractRank, EffectRank))
            {
                CounteredEffect.Reactions.SparingCreature = Defender;
                CounteractLine.AddText(", it spares the others");
                if (_ConditionName.Length > 0)
                {
                    RollCondition CostCondition = new RollCondition();
                    CostCondition.Name = _ConditionName;
                    BattleCondition.Ensure(CostCondition);
                    Defender.Combat.TakeCondition(CostCondition, Defender);
                }
            }

            BattleContext.Fight.ReportOutcome(CounteractLine.AddText("."));
            return "Counteract check";
        }

        protected override BaseEffect DoCopy()
        {
            SaveCounteractSparesOthersEffect NewEffect = new SaveCounteractSparesOthersEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveCounteractSparesOthersEffect CopyEffect = (SaveCounteractSparesOthersEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The condition the character has for it when it counteracts, with a value of 1. Empty for none.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
