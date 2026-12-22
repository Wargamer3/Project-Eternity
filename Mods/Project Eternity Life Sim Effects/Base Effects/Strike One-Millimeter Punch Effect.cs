using System;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Offers the character to push the target of its Strike away: the target makes a Fortitude save against the class DC.
    public sealed class StrikeOneMillimeterPunchEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike One-Millimeter Punch";

        private string _ClassDcProficiency = "";

        public StrikeOneMillimeterPunchEffect()
            : base(Name, false)
        {
        }

        public StrikeOneMillimeterPunchEffect(LifeSimCharacterParams Params)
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

            return BattleContext.Roll.ActivityActionCost > 0 && BattleContext.Opponent.CurrentHP > 0 && BattleContext.Self.Combat.CombatEncounter != null
                && BattleContext.Self.DicProficiencyLevelByName.ContainsKey(_ClassDcProficiency);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            int DifficultyClass = Attacker.DicProficiencyLevelByName[_ClassDcProficiency].GetValue(Attacker);
            Attacker.Combat.CombatEncounter.OfferCombatPushConfirmation(Attacker, Target, new PunchConfirmation(DifficultyClass, Params.BattleContext.Roll.ActivityActionCost));

            return "One-Millimeter Punch offered";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeOneMillimeterPunchEffect NewEffect = new StrikeOneMillimeterPunchEffect(Params);

            NewEffect._ClassDcProficiency = _ClassDcProficiency;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeOneMillimeterPunchEffect CopyEffect = (StrikeOneMillimeterPunchEffect)Copy;

            _ClassDcProficiency = CopyEffect._ClassDcProficiency;
        }

        private sealed class PunchConfirmation : CombatPushConfirmation
        {
            private readonly int DifficultyClass;
            private readonly int PaidActions;

            public PunchConfirmation(int DifficultyClass, int PaidActions)
                : base("Confirm to use One-Millimeter Punch, or cancel to leave the target in place.")
            {
                this.DifficultyClass = DifficultyClass;
                this.PaidActions = PaidActions;
            }

            public override void Confirm(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                int Penalty = Math.Max(Target.Combat.StatusPenalty("Fortitude"), Target.Combat.StatusPenalty("Save"));
                Penalty += Math.Max(Target.Combat.CircumstancePenalty("Fortitude"), Target.Combat.CircumstancePenalty("Save"));
                SaveEffect PunchEffect = new SaveEffect(Character, "One-Millimeter Punch", new List<string>(), new List<string>(), true, Target);
                DefensiveSave FortitudeSave = Encounter.Fight.RollDefensiveSave(PunchEffect, Target, "Fortitude", Natural, Target.Combat.Fortitude, Penalty, DifficultyClass, 0);
                Encounter.Fight.StartSequence(new PunchPush(Encounter, Character, Target, FortitudeSave, PaidActions), Character);
            }
        }

        // Pushes the target away once its Fortitude save is known.
        private sealed class PunchPush : EncounterSequence
        {
            private readonly OverworldEncounter Encounter;
            private readonly PlayerCharacter Attacker;
            private readonly PlayerCharacter Target;
            private readonly DefensiveSave FortitudeSave;
            private readonly int PaidActions;

            public PunchPush(OverworldEncounter Encounter, PlayerCharacter Attacker, PlayerCharacter Target, DefensiveSave FortitudeSave, int PaidActions)
            {
                this.Encounter = Encounter;
                this.Attacker = Attacker;
                this.Target = Target;
                this.FortitudeSave = FortitudeSave;
                this.PaidActions = PaidActions;
            }

            public override void PlayStages()
            {
                if (!FortitudeSave.HasResult())
                {
                    return;
                }

                IsComplete = true;
                StrikeDegree SaveDegree = FortitudeSave.GetResult().Degree;
                int Steps = GetPushSteps(SaveDegree);
                if (Steps > 0)
                {
                    Encounter.PushCombatantAway(Attacker, Target, Steps, PracticeMath.ToUnits(5f));
                }

                Encounter.Fight.ReportOutcome(new CombatLogLine().AddAction("One-Millimeter Punch").AddText(": ").AddAction("Fortitude").AddText(" ").AddDegree(SaveDegree).AddText("."));
            }

            private int GetPushSteps(StrikeDegree SaveDegree)
            {
                switch (SaveDegree)
                {
                    case StrikeDegree.CriticalFailure:
                        return PaidActions * 2;

                    case StrikeDegree.Failure:
                        return 2;

                    case StrikeDegree.Success:
                        return 1;

                    default:
                        return 0;
                }
            }
        }

        #region Properties

        [Category("Saving Throw")]
        [Description("Proficiency used as the DC for the target's Fortitude save.")]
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
