using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stunning Blows: the target of the two Strikes makes a Fortitude save against the class DC or is stunned.
    public sealed class StrikePairStunEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Pair Stun";

        private string _ClassDcProficiency = "";

        public StrikePairStunEffect()
            : base(Name, false)
        {
        }

        public StrikePairStunEffect(LifeSimCharacterParams Params)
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
            return Params.StrikePairContext.HitDamage > 0 && Params.BattleContext.Opponent.CurrentHP > 0 && Params.BattleContext.Self.DicProficiencyLevelByName.ContainsKey(_ClassDcProficiency);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            int DC = Attacker.DicProficiencyLevelByName[_ClassDcProficiency].GetValue(Attacker);
            int Penalty = Math.Max(Target.Combat.StatusPenalty("Fortitude"), Target.Combat.StatusPenalty("Save"));
            Penalty += Math.Max(Target.Combat.CircumstancePenalty("Fortitude"), Target.Combat.CircumstancePenalty("Save"));
            int Natural = RandomHelper.Next(20) + 1;
            StrikeDegree SaveDegree = Target.Combat.GetSaveDegree("Fortitude", Natural, Target.Combat.Fortitude, Penalty, DC);
            // A target of a higher level is offered its reroll only against a critical failure.
            if (Target.Level <= Attacker.Level || SaveDegree == StrikeDegree.CriticalFailure)
            {
                List<string> ListConditionName = new List<string>();
                ListConditionName.Add("Stunned");
                SaveEffect StunEffect = new SaveEffect(Attacker, "Stunning Blows", new List<string>(), ListConditionName, true, Target);
                DefensiveSave FortitudeSave = Fight.RollDefensiveSave(StunEffect, Target, "Fortitude", Natural, Target.Combat.Fortitude, Penalty, DC, 0);
                Fight.StartSequence(new StunSave(Fight, Attacker, Target, FortitudeSave), Attacker);
            }
            else
            {
                StunSave.ApplyStun(Fight, Attacker, Target, SaveDegree, DC);
            }

            return "Stunning Blows";
        }

        protected override BaseEffect DoCopy()
        {
            StrikePairStunEffect NewEffect = new StrikePairStunEffect(Params);

            NewEffect._ClassDcProficiency = _ClassDcProficiency;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePairStunEffect CopyEffect = (StrikePairStunEffect)Copy;

            _ClassDcProficiency = CopyEffect._ClassDcProficiency;
        }

        // Stuns the target once its Fortitude save is known.
        private sealed class StunSave : EncounterSequence
        {
            private readonly Skirmish Fight;
            private readonly PlayerCharacter Attacker;
            private readonly PlayerCharacter Target;
            private readonly DefensiveSave FortitudeSave;

            public StunSave(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, DefensiveSave FortitudeSave)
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
                ApplyStun(Fight, Attacker, Target, FortitudeSave.GetResult().Degree, FortitudeSave.DC);
            }

            public static void ApplyStun(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, StrikeDegree SaveDegree, int DC)
            {
                if (Target.Level > Attacker.Level)
                {
                    switch (SaveDegree)
                    {
                        case StrikeDegree.CriticalFailure:
                            SaveDegree = StrikeDegree.Failure;
                            break;

                        case StrikeDegree.Failure:
                            SaveDegree = StrikeDegree.Success;
                            break;

                        case StrikeDegree.Success:
                            SaveDegree = StrikeDegree.CriticalSuccess;
                            break;
                    }
                }

                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction("Fortitude").AddText(" against ").AddAction("Stunning Blows").AddText(" (DC ").AddNumber(DC).AddText("): ").AddDegree(SaveDegree).AddText("."));
                if (SaveDegree == StrikeDegree.Failure || SaveDegree == StrikeDegree.CriticalFailure)
                {
                    int Value = 1;
                    if (SaveDegree == StrikeDegree.CriticalFailure)
                    {
                        Value = 3;
                    }

                    Target.Combat.TakeCondition(new RollCondition
                    {
                        Name = "Stunned",
                        Value = Value,
                        Actions = Value,
                        ActionLossOverlap = "Slowed",
                        Clock = "ActionRecovery",
                        LosesReaction = true,
                    }, Attacker);

                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" is ").AddCondition("stunned " + Value).AddText("."));
                }
            }
        }

        #region Properties

        [Category("Stunning Blows")]
        [Description("Proficiency asset whose current calculated value sets the Fortitude DC.")]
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
