using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The afflictions a creature has, and how they go on. At the end of each stage the creature saves: a critical success lowers the stage by 2, a success by 1,
    // a failure raises it by 1 and a critical failure by 2, up to the last stage. Reaching a stage deals its damage and gives its conditions in place of the previous stage's.
    // An affliction ends below its first stage or once its maximum duration is over. In an encounter its time goes by rounds, at the end of the creature's turns;
    // outside one, by the hours of the world.
    public sealed class CharacterAfflictions
    {
        private const double HoursPerRound = 6d / 3600d;
        // What is left of a duration once it is over, for the rounding of the hours.
        private const double TimeOver = 1e-9;

        private readonly PlayerCharacter Owner;
        public readonly List<ActiveAffliction> ListAffliction;

        public CharacterAfflictions(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            ListAffliction = new List<ActiveAffliction>();
        }

        public ActiveAffliction GetAffliction(Affliction Asset)
        {
            foreach (ActiveAffliction HeldAffliction in ListAffliction)
            {
                if (HeldAffliction.Asset == Asset)
                {
                    return HeldAffliction;
                }
            }

            return null;
        }

        // The creature is afflicted at the stage, after the onset if the affliction has one. An affliction it already has climbs that many stages when new exposures
        // add up, as a poison; otherwise nothing happens, as a disease. A creature immune to it is not afflicted.
        public void Afflict(Affliction Asset, int Stage, int DifficultyClass, int IncapacitationRank, bool IsMagical, PlayerCharacter Source, Skirmish Fight)
        {
            if (Asset.IsImmune(Owner))
            {
                Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText(" is immune to ").AddAction(Asset.Name).AddText("."));
                return;
            }

            ActiveAffliction HeldAffliction = GetAffliction(Asset);
            if (HeldAffliction != null)
            {
                if (Asset.StacksOnExposure)
                {
                    HeldAffliction.Stage = Math.Min(Asset.Stages.Count, HeldAffliction.Stage + Stage);
                    if (HeldAffliction.OnsetHoursLeft <= 0d)
                    {
                        EnterStage(HeldAffliction, Fight);
                    }
                }

                return;
            }

            ActiveAffliction NewAffliction = new ActiveAffliction(Asset, Source, DifficultyClass, IncapacitationRank, IsMagical, Math.Min(Asset.Stages.Count, Stage));
            NewAffliction.OnsetHoursLeft = Affliction.GetHours(Asset.OnsetValue, Asset.OnsetUnit);
            NewAffliction.HasMaximumDuration = Asset.MaximumDurationValue > 0;
            NewAffliction.HoursLeft = Affliction.GetHours(Asset.MaximumDurationValue, Asset.MaximumDurationUnit);
            ListAffliction.Add(NewAffliction);
            if (NewAffliction.OnsetHoursLeft <= 0d)
            {
                EnterStage(NewAffliction, Fight);
            }
            else
            {
                Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText(" is afflicted with ").AddAction(Asset.Name).AddText("."));
            }
        }

        // At the end of the creature's turn in an encounter, a round goes by.
        public void AdvanceRound(Skirmish Fight)
        {
            SaveWhileDue(Advance(HoursPerRound, Fight), Fight);
        }

        // A round goes by, as AdvanceRound, but the saves it brings are left to the caller, as a turn's end that rolls them with the reactions to them
        // (EncounterTurnEndSaves, ApplyStageSave). Returns the afflictions whose stage ended.
        public List<ActiveAffliction> AdvanceRoundToSaves(Skirmish Fight)
        {
            return Advance(HoursPerRound, Fight);
        }

        // Outside an encounter, the hours of the world go by. In one, the rounds count instead.
        public void AdvanceWorldTime(double Hours)
        {
            if (ListAffliction.Count > 0 && !Owner.Combat.IsInCombat && !Owner.Combat.Dead)
            {
                SaveWhileDue(Advance(Hours, null), null);
            }
        }

        // Hours that cover several stages, such as a night of sleep, bring a save at the end of each.
        private void SaveWhileDue(List<ActiveAffliction> ListDueAffliction, Skirmish Fight)
        {
            foreach (ActiveAffliction DueAffliction in ListDueAffliction)
            {
                while (ListAffliction.Contains(DueAffliction) && DueAffliction.HoursUntilSave <= TimeOver)
                {
                    SaveAgainstStage(DueAffliction, Fight, 0, 0);
                }
            }
        }

        // The hours go by for each affliction: its onset may end, or its maximum duration, which starts once the onset is over. Returns the afflictions whose stage ended, which bring a save.
        private List<ActiveAffliction> Advance(double Hours, Skirmish Fight)
        {
            List<ActiveAffliction> ListDueAffliction = new List<ActiveAffliction>();
            for (int A = ListAffliction.Count - 1; A >= 0; A--)
            {
                ActiveAffliction HeldAffliction = ListAffliction[A];
                if (HeldAffliction.HasMaximumDuration && HeldAffliction.OnsetHoursLeft <= 0d)
                {
                    HeldAffliction.HoursLeft -= Hours;
                    if (HeldAffliction.HoursLeft <= TimeOver)
                    {
                        End(HeldAffliction, Fight, " wears off.");
                        continue;
                    }
                }

                if (HeldAffliction.IsSuspended())
                {
                    AdvanceSuspension(HeldAffliction, Hours, Fight);
                    continue;
                }

                if (HeldAffliction.KeepsStage)
                {
                    continue;
                }

                if (HeldAffliction.OnsetHoursLeft > 0d)
                {
                    HeldAffliction.OnsetHoursLeft -= Hours;
                    if (HeldAffliction.OnsetHoursLeft <= TimeOver)
                    {
                        HeldAffliction.OnsetHoursLeft = 0d;
                        EnterStage(HeldAffliction, Fight);
                    }

                    continue;
                }

                HeldAffliction.HoursUntilSave -= Hours;
                if (HeldAffliction.HoursUntilSave <= TimeOver)
                {
                    ListDueAffliction.Add(HeldAffliction);
                }
            }

            return ListDueAffliction;
        }

        // StatusBonus and StatusPenalty: for this save only.
        private void SaveAgainstStage(ActiveAffliction HeldAffliction, Skirmish Fight, int StatusBonus, int StatusPenalty)
        {
            Affliction Asset = HeldAffliction.Asset;
            List<string> ListTraitPath = new List<string>();
            ListTraitPath.Add(Asset.ImmunityType);
            int Modifier = Owner.Combat.GetSaveModifier(Asset.Save, StatusPenalty);
            int CircumstanceBonus = Owner.ActiveSpells.GetCircumstanceDefense(ListTraitPath);
            StrikeDegree Degree = Owner.Combat.GetSaveResult(Asset.Save, RandomHelper.Next(20) + 1, Modifier, 0, HeldAffliction.DifficultyClass, StatusBonus, CircumstanceBonus).Degree;
            if (HeldAffliction.IncapacitationRank > 0 && Owner.Level > HeldAffliction.IncapacitationRank * 2)
            {
                Degree = PracticeMath.Improve(Degree);
            }

            if (Degree == StrikeDegree.Success && Owner.ActiveSpells.ImprovesSaveSuccess(ListTraitPath))
            {
                Degree = StrikeDegree.CriticalSuccess;
            }

            ApplyStageSave(HeldAffliction, Degree, Fight);
        }

        // The afflictions of the character of the types (Curse, Disease or Poison, separated by |), the most serious first, those held back excepted.
        public List<ActiveAffliction> GetAfflictions(string AfflictionTypes)
        {
            string[] ArrayType = AfflictionTypes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            List<ActiveAffliction> ListListedAffliction = new List<ActiveAffliction>();
            foreach (ActiveAffliction HeldAffliction in ListAffliction)
            {
                if (Array.IndexOf(ArrayType, HeldAffliction.Asset.ImmunityType) < 0 || HeldAffliction.IsSuspended())
                {
                    continue;
                }

                int AfflictionIndex = 0;
                while (AfflictionIndex < ListListedAffliction.Count && ListListedAffliction[AfflictionIndex].Asset.Level >= HeldAffliction.Asset.Level)
                {
                    AfflictionIndex++;
                }

                ListListedAffliction.Insert(AfflictionIndex, HeldAffliction);
            }

            return ListListedAffliction;
        }

        // The creature attempts its next save against the affliction at once, with a status bonus, or a penalty when negative.
        public void SaveNow(ActiveAffliction HeldAffliction, int StatusModifier, Skirmish Fight)
        {
            if (HeldAffliction.OnsetHoursLeft <= 0d && !HeldAffliction.KeepsStage)
            {
                HeldAffliction.HoursUntilSave = 0d;
                SaveAgainstStage(HeldAffliction, Fight, Math.Max(0, StatusModifier), Math.Max(0, -StatusModifier));
            }
        }

        // An affliction past its first stage goes down one stage. It can be lowered so only once.
        public void LowerStageOnce(ActiveAffliction HeldAffliction, Skirmish Fight)
        {
            if (HeldAffliction.HadStageLowered || HeldAffliction.Stage <= 1 || HeldAffliction.KeepsStage)
            {
                return;
            }

            HeldAffliction.HadStageLowered = true;
            HeldAffliction.Stage--;
            Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText("'s ").AddAction(HeldAffliction.Asset.Name).AddText(" goes down to stage ").AddNumber(HeldAffliction.Stage)
                .AddText("."));
            if (HeldAffliction.OnsetHoursLeft <= 0d)
            {
                RemoveStageConditions(HeldAffliction);
                GiveStageConditions(HeldAffliction);
                ConditionRules.RefreshDrainedHitPoints(Owner);
            }
        }

        // A counteracted affliction is cured, or held back for some hours.
        public void Counteract(ActiveAffliction HeldAffliction, double SuspensionHours, Skirmish Fight)
        {
            if (SuspensionHours <= 0d)
            {
                End(HeldAffliction, Fight, " is cured.");
                return;
            }

            HeldAffliction.SuspendedHoursLeft = SuspensionHours;
            HoldBack(HeldAffliction);
            Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText("'s ").AddAction(HeldAffliction.Asset.Name).AddText(" is held back."));
        }

        private void HoldBack(ActiveAffliction HeldAffliction)
        {
            RemoveStageConditions(HeldAffliction);
            ConditionRules.RefreshDrainedHitPoints(Owner);
        }

        // The hours an affliction is held back for go by, then it is back at its stage. One a spell draws away waits for the end of that spell.
        private void AdvanceSuspension(ActiveAffliction HeldAffliction, double Hours, Skirmish Fight)
        {
            if (HeldAffliction.DrawingSpell != null)
            {
                return;
            }

            HeldAffliction.SuspendedHoursLeft -= Hours;
            if (HeldAffliction.SuspendedHoursLeft <= TimeOver)
            {
                HeldAffliction.SuspendedHoursLeft = 0d;
                Resume(HeldAffliction, Fight);
            }
        }

        private void Resume(ActiveAffliction HeldAffliction, Skirmish Fight)
        {
            if (HeldAffliction.OnsetHoursLeft <= 0d)
            {
                GiveStageConditions(HeldAffliction);
                ConditionRules.RefreshDrainedHitPoints(Owner);
            }

            Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText("'s ").AddAction(HeldAffliction.Asset.Name).AddText(" is back."));
        }

        // The character takes the most serious affliction of the types it doesn't have from the other creature, at the same stage, for as long as the spell lasts. The
        // stage doesn't change meanwhile, and the other creature is free of it.
        public void DrawFrom(PlayerCharacter AfflictedCreature, string AfflictionTypes, ActiveSpell DrawingSpell, Skirmish Fight)
        {
            foreach (ActiveAffliction DrawnAffliction in AfflictedCreature.Afflictions.GetAfflictions(AfflictionTypes))
            {
                if (GetAffliction(DrawnAffliction.Asset) != null)
                {
                    continue;
                }

                ActiveAffliction OwnAffliction = new ActiveAffliction(DrawnAffliction.Asset, DrawnAffliction.SourceCreature, DrawnAffliction.DifficultyClass, DrawnAffliction.IncapacitationRank,
                    DrawnAffliction.IsMagical, DrawnAffliction.Stage);
                OwnAffliction.OnsetHoursLeft = DrawnAffliction.OnsetHoursLeft;
                OwnAffliction.HoursUntilSave = DrawnAffliction.HoursUntilSave;
                OwnAffliction.HasMaximumDuration = DrawnAffliction.HasMaximumDuration;
                OwnAffliction.HoursLeft = DrawnAffliction.HoursLeft;
                OwnAffliction.TiedSpell = DrawingSpell;
                OwnAffliction.KeepsStage = true;
                ListAffliction.Add(OwnAffliction);
                if (OwnAffliction.OnsetHoursLeft <= 0d)
                {
                    GiveStageConditions(OwnAffliction);
                    ConditionRules.RefreshDrainedHitPoints(Owner);
                }

                DrawnAffliction.DrawingSpell = DrawingSpell;
                AfflictedCreature.Afflictions.HoldBack(DrawnAffliction);
                Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText(" takes ").AddAction(DrawnAffliction.Asset.Name).AddText(" from ").AddCombatant(AfflictedCreature).AddText("."));
                return;
            }
        }

        // The affliction a spell gave ends with that spell.
        public void TieToSpell(Affliction Asset, ActiveSpell GivingSpell)
        {
            ActiveAffliction GivenAffliction = GetAffliction(Asset);
            if (GivenAffliction != null)
            {
                GivenAffliction.TiedSpell = GivingSpell;
            }
        }

        // As a spell ends for the character, the affliction tied to it ends, and the one it drew away is back.
        public void ReleaseSpell(ActiveSpell EndedSpell)
        {
            for (int A = ListAffliction.Count - 1; A >= 0; A--)
            {
                ActiveAffliction HeldAffliction = ListAffliction[A];
                if (HeldAffliction.TiedSpell == EndedSpell)
                {
                    End(HeldAffliction, GetFight(), " ends.");
                }
                else if (HeldAffliction.DrawingSpell == EndedSpell)
                {
                    HeldAffliction.DrawingSpell = null;
                    Resume(HeldAffliction, GetFight());
                }
            }
        }

        // The fight the character is in. Null outside one.
        private Skirmish GetFight()
        {
            if (Owner.Combat.CombatEncounter == null)
            {
                return null;
            }

            return Owner.Combat.CombatEncounter.Fight;
        }

        // What the creature saves against at the end of the affliction's stage: the affliction, with its kind as its trait, as Poison, the conditions its stages give,
        // and its incapacitation. Afflictions have a critical success and a critical failure outcome.
        public SaveEffect CreateStageSaveEffect(ActiveAffliction HeldAffliction)
        {
            Affliction Asset = HeldAffliction.Asset;
            List<string> ListTraitPath = new List<string>();
            if (Asset.ImmunityType.Length > 0)
            {
                ListTraitPath.Add(Asset.ImmunityType);
            }

            List<string> ListConditionName = new List<string>();
            foreach (AfflictionStage ActiveStage in Asset.Stages)
            {
                foreach (AfflictionCondition StageCondition in ActiveStage.Conditions)
                {
                    if (!ListConditionName.Contains(StageCondition.ConditionName))
                    {
                        ListConditionName.Add(StageCondition.ConditionName);
                    }
                }
            }

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Owner);
            return new SaveEffect(HeldAffliction.SourceCreature, Asset.Name, ListTraitPath, ListConditionName, true, false, ListTarget, HeldAffliction.IncapacitationRank * 2, null, null,
                false, null);
        }

        // The degree of the save at the end of the stage moves the affliction's stage, and the next stage starts.
        public void ApplyStageSave(ActiveAffliction HeldAffliction, StrikeDegree Degree, Skirmish Fight)
        {
            Affliction Asset = HeldAffliction.Asset;
            double HoursOver = HeldAffliction.HoursUntilSave;
            int StageChange = GetStageChange(HeldAffliction, Degree);
            int NextStage = Math.Min(Asset.Stages.Count, HeldAffliction.Stage + StageChange);
            Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText(" rolled ").AddAction(Asset.Save).AddText(" against ").AddAction(Asset.Name).AddText(": ").AddDegree(Degree)
                .AddText(", stage ").AddNumber(HeldAffliction.Stage).AddText(" to ").AddNumber(Math.Max(0, NextStage)).AddText("."));
            if (NextStage <= 0)
            {
                End(HeldAffliction, Fight, " is cured.");
                return;
            }

            HeldAffliction.Stage = NextStage;
            EnterStage(HeldAffliction, Fight);
            HeldAffliction.HoursUntilSave += HoursOver;
        }

        // How the save moves the stage. A virulent affliction needs two successes in a row to go down, and a critical success lowers it by 1 only.
        private static int GetStageChange(ActiveAffliction HeldAffliction, StrikeDegree Degree)
        {
            bool Virulent = HeldAffliction.Asset.Virulent;
            bool SucceededBefore = HeldAffliction.SucceededLastSave;
            HeldAffliction.SucceededLastSave = false;
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    if (Virulent)
                    {
                        return -1;
                    }

                    return -2;

                case StrikeDegree.Success:
                    if (!Virulent || SucceededBefore)
                    {
                        return -1;
                    }

                    HeldAffliction.SucceededLastSave = true;
                    return 0;

                case StrikeDegree.Failure:
                    return 1;

                default:
                    return 2;
            }
        }

        // The creature reaches the stage of the affliction: it takes the stage's damage, its conditions replace the previous stage's, and the stage's duration starts.
        private void EnterStage(ActiveAffliction HeldAffliction, Skirmish Fight)
        {
            RemoveStageConditions(HeldAffliction);
            AfflictionStage ReachedStage = HeldAffliction.Asset.Stages[HeldAffliction.Stage - 1];
            HeldAffliction.HoursUntilSave = Affliction.GetHours(ReachedStage.DurationValue, ReachedStage.DurationUnit);
            int Damage = 0;
            foreach (AfflictionDamage StageDamage in ReachedStage.Damages)
            {
                DamagePacket StagePacket = StageDamage.CreatePacket();
                if (StagePacket.When == "Persistent")
                {
                    FightRoll.AddPersistentPacket(Owner, StagePacket, HeldAffliction.IsMagical, null);
                }
                else
                {
                    StrikeRoll StageRoll = new StrikeRoll();
                    StageRoll.IsMagical = HeldAffliction.IsMagical;
                    int ResistedDamage = FightRoll.ApplyResistance(Owner, StagePacket.Type, FightRoll.PacketAmount(StagePacket, 0, false), StageRoll);
                    Damage += FightRoll.Hurt(Owner, ResistedDamage, false, null);
                }
            }

            GiveStageConditions(HeldAffliction);
            ConditionRules.RefreshDrainedHitPoints(Owner);
            CombatLogLine StageLine = new CombatLogLine().AddCombatant(Owner).AddText(" is at stage ").AddNumber(HeldAffliction.Stage).AddText(" of ").AddAction(HeldAffliction.Asset.Name);
            if (Damage > 0)
            {
                StageLine.AddText(", took ").AddNumber(Damage).AddText(" damage");
            }

            Report(Fight, StageLine.AddText("."));
        }

        private void GiveStageConditions(ActiveAffliction HeldAffliction)
        {
            foreach (AfflictionCondition StageCondition in HeldAffliction.Asset.Stages[HeldAffliction.Stage - 1].Conditions)
            {
                RollCondition StageRollCondition = StageCondition.CreateCondition();
                if (Owner.Combat.IsImmune(StageRollCondition.Name))
                {
                    continue;
                }

                ActiveCondition GivenCondition = Owner.Combat.AddIndependentCondition(StageRollCondition, HeldAffliction.SourceCreature);
                GivenCondition.SourceAffliction = HeldAffliction;
            }
        }

        // The afflictions saved with the character: the stage, the DC and the hours left. The creature that gave one isn't kept.
        public void Write(BinaryWriter BW)
        {
            BW.Write(ListAffliction.Count);
            foreach (ActiveAffliction SavedAffliction in ListAffliction)
            {
                BW.Write(SavedAffliction.Asset.RelativePath);
                BW.Write(SavedAffliction.DifficultyClass);
                BW.Write(SavedAffliction.IncapacitationRank);
                BW.Write(SavedAffliction.IsMagical);
                BW.Write(SavedAffliction.Stage);
                BW.Write(SavedAffliction.OnsetHoursLeft);
                BW.Write(SavedAffliction.HoursUntilSave);
                BW.Write(SavedAffliction.HasMaximumDuration);
                BW.Write(SavedAffliction.HoursLeft);
                BW.Write(SavedAffliction.SucceededLastSave);
            }
        }

        // Once its onset is over, a loaded affliction gives the conditions of its stage again, without dealing the stage's damage.
        public void Read(BinaryReader BR)
        {
            int AfflictionCount = BR.ReadInt32();
            for (int A = 0; A < AfflictionCount; A++)
            {
                Affliction SavedAsset = LifeSimCharacterParams.DicAfflictionByPath[BR.ReadString()];
                int DifficultyClass = BR.ReadInt32();
                int IncapacitationRank = BR.ReadInt32();
                bool IsMagical = BR.ReadBoolean();
                ActiveAffliction LoadedAffliction = new ActiveAffliction(SavedAsset, null, DifficultyClass, IncapacitationRank, IsMagical, BR.ReadInt32());
                LoadedAffliction.OnsetHoursLeft = BR.ReadDouble();
                LoadedAffliction.HoursUntilSave = BR.ReadDouble();
                LoadedAffliction.HasMaximumDuration = BR.ReadBoolean();
                LoadedAffliction.HoursLeft = BR.ReadDouble();
                LoadedAffliction.SucceededLastSave = BR.ReadBoolean();
                ListAffliction.Add(LoadedAffliction);
                if (LoadedAffliction.OnsetHoursLeft <= 0d)
                {
                    GiveStageConditions(LoadedAffliction);
                }
            }
        }

        private void End(ActiveAffliction HeldAffliction, Skirmish Fight, string Reason)
        {
            RemoveStageConditions(HeldAffliction);
            ListAffliction.Remove(HeldAffliction);
            ConditionRules.RefreshDrainedHitPoints(Owner);
            Report(Fight, new CombatLogLine().AddCombatant(Owner).AddText("'s ").AddAction(HeldAffliction.Asset.Name).AddText(Reason));
        }

        private void RemoveStageConditions(ActiveAffliction HeldAffliction)
        {
            bool SpeedChanged = false;
            for (int C = Owner.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition StageCondition = Owner.Combat.Conditions[C];
                if (StageCondition.SourceAffliction == HeldAffliction)
                {
                    SpeedChanged |= StageCondition.Speed > 0;
                    Owner.Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Owner.Combat.RefreshSpeed();
            }
        }

        // In an encounter the fight's log tells it; outside one, the creature's own log.
        private void Report(Skirmish Fight, CombatLogLine Line)
        {
            if (Fight != null)
            {
                Fight.ReportOutcome(Line);
            }
            else
            {
                Owner.Logs.AddLog(Line.GetPlainText());
            }
        }
    }
}
