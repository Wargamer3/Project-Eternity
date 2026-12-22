using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Critical specialization of the brawling group: the target of the Strike makes a Fortitude save against the class DC or is Slowed 1.
    public sealed class StrikeBrawlingSlowEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Brawling Slow";

        private string _ClassDcProficiency = "";

        public StrikeBrawlingSlowEffect()
            : base(Name, false)
        {
        }

        public StrikeBrawlingSlowEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ClassDcProficiency = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ClassDcProficiency);
        }

        public override bool CanActivate()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;

            return BattleContext.Fight.HasBegun && !BattleContext.Fight.IsComplete && !BattleContext.Opponent.Combat.Dead && BattleContext.Self.Combat.UseCriticalSpecialization
                && BattleContext.Self.DicProficiencyLevelByName.ContainsKey(_ClassDcProficiency);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            int DC = Attacker.DicProficiencyLevelByName[_ClassDcProficiency].GetValue(Attacker);
            int Penalty = Math.Max(Target.Combat.StatusPenalty("Fortitude"), Target.Combat.StatusPenalty("Save"));
            Penalty += Math.Max(Target.Combat.CircumstancePenalty("Fortitude"), Target.Combat.CircumstancePenalty("Save"));
            List<string> ListConditionName = new List<string>();
            ListConditionName.Add("Slowed");
            SaveEffect SlowEffect = new SaveEffect(Attacker, "Brawling critical specialization", new List<string>(), ListConditionName, false, Target);
            DefensiveSave FortitudeSave = Fight.RollDefensiveSave(SlowEffect, Target, "Fortitude", RandomHelper.Next(20) + 1, Target.Combat.Fortitude, Penalty, DC, 0);
            Fight.StartSequence(new BrawlingSlow(Fight, Attacker, Target, FortitudeSave), Attacker);

            return "Brawling critical specialization";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeBrawlingSlowEffect NewEffect = new StrikeBrawlingSlowEffect(Params);

            NewEffect._ClassDcProficiency = _ClassDcProficiency;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeBrawlingSlowEffect CopyEffect = (StrikeBrawlingSlowEffect)Copy;

            _ClassDcProficiency = CopyEffect._ClassDcProficiency;
        }

        // Slows the target once its Fortitude save is known.
        private sealed class BrawlingSlow : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly PlayerCharacter Attacker;
            private readonly PlayerCharacter Target;
            private readonly DefensiveSave FortitudeSave;

            public BrawlingSlow(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, DefensiveSave FortitudeSave)
            {
                this.Fight = Fight;
                this.Attacker = Attacker;
                this.Target = Target;
                this.FortitudeSave = FortitudeSave;
            }

            public override void PlayStages()
            {
                if (!FortitudeSave.HasResult())
                {
                    return;
                }

                IsComplete = true;
                StrikeDegree SaveDegree = FortitudeSave.GetResult().Degree;
                if (SaveDegree == StrikeDegree.Success || SaveDegree == StrikeDegree.CriticalSuccess)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction("Fortitude").AddText(" (DC ").AddNumber(FortitudeSave.DC).AddText("): ").AddDegree(SaveDegree).AddText("."));
                    return;
                }

                int SourceTurns = 1;
                if (Fight.Acting == Attacker)
                {
                    SourceTurns = 2;
                }

                Target.Combat.TakeCondition(new RollCondition { Name = "Slowed", Value = 1, Actions = 1, Clock = "SourceEnd", Rounds = SourceTurns }, Attacker);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction("Fortitude").AddText(" (DC ").AddNumber(FortitudeSave.DC).AddText("): ").AddDegree(SaveDegree).AddText(", and is ").AddCondition("slowed 1").AddText("."));
            }
        }

        #region Properties

        [Category("Critical Specialization")]
        [Description("Path to the character's class DC proficiency under Life Sim/Proficiencies.")]
        [DefaultValue("")]
        public string ClassDcProficiency
        {
            get
            {
                return _ClassDcProficiency;
            }
            set
            {
                _ClassDcProficiency = value;
            }
        }

        #endregion
    }
}
