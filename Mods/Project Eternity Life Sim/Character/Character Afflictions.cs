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
            Advance(HoursPerRound, Fight);
        }

        // Outside an encounter, the hours of the world go by. In one, the rounds count instead.
        public void AdvanceWorldTime(double Hours)
        {
            if (ListAffliction.Count > 0 && !Owner.Combat.IsInCombat && !Owner.Combat.Dead)
            {
                Advance(Hours, null);
            }
        }

        private void Advance(double Hours, Skirmish Fight)
        {
            for (int A = ListAffliction.Count - 1; A >= 0; A--)
            {
                ActiveAffliction HeldAffliction = ListAffliction[A];
                if (HeldAffliction.HasMaximumDuration)
                {
                    HeldAffliction.HoursLeft -= Hours;
                    if (HeldAffliction.HoursLeft <= TimeOver)
                    {
                        End(HeldAffliction, Fight, " wears off.");
                        continue;
                    }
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

                // Hours that cover several stages, such as a night of sleep, bring a save at the end of each.
                HeldAffliction.HoursUntilSave -= Hours;
                while (ListAffliction.Contains(HeldAffliction) && HeldAffliction.HoursUntilSave <= TimeOver)
                {
                    SaveAgainstStage(HeldAffliction, Fight);
                }
            }
        }

        private void SaveAgainstStage(ActiveAffliction HeldAffliction, Skirmish Fight)
        {
            Affliction Asset = HeldAffliction.Asset;
            double HoursOver = HeldAffliction.HoursUntilSave;
            int Modifier = Owner.Combat.GetSaveModifier(Asset.Save, 0);
            StrikeDegree Degree = Owner.Combat.GetSaveResult(Asset.Save, RandomHelper.Next(20) + 1, Modifier, 0, HeldAffliction.DifficultyClass).Degree;
            if (HeldAffliction.IncapacitationRank > 0 && Owner.Level > HeldAffliction.IncapacitationRank * 2)
            {
                Degree = PracticeMath.Improve(Degree);
            }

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
                    FightRoll.AddPersistentPacket(Owner, StagePacket, HeldAffliction.IsMagical);
                }
                else
                {
                    int ResistedDamage = FightRoll.ApplyResistance(Owner, StagePacket.Type, FightRoll.PacketAmount(StagePacket, 0, false), HeldAffliction.IsMagical);
                    Damage += FightRoll.ApplyHurt(Owner, ResistedDamage, false);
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
                ActiveCondition GivenCondition = Owner.Combat.AddIndependentCondition(StageCondition.CreateCondition(), HeldAffliction.SourceCreature);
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
