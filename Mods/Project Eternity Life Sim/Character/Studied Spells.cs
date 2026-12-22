using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells the character learned with Learn a Spell, the spells it failed to learn at a level, and the study it is spending hours on.
    // The learned spells stay through the unlocks: each pass, a prepared source knows them again, and a spontaneous source can choose them when it learns spells.
    public sealed class StudiedSpells
    {
        private readonly List<StudiedSpell> ListStudiedSpell;
        private readonly List<FailedSpellStudy> ListFailedStudy;
        private SpellStudy CurrentStudy;
        private Vector3 StudyPosition;
        private MapInfo StudyMap;
        private double StudyEndHour;

        public StudiedSpells()
        {
            ListStudiedSpell = new List<StudiedSpell>();
            ListFailedStudy = new List<FailedSpellStudy>();
        }

        public bool HasStudied(string SpellPath, string SourceName)
        {
            foreach (StudiedSpell OwnedStudiedSpell in ListStudiedSpell)
            {
                if (string.Equals(OwnedStudiedSpell.LearnedSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(OwnedStudiedSpell.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasFailedAtLevel(string SpellPath, string SourceName, int Level)
        {
            foreach (FailedSpellStudy FailedStudy in ListFailedStudy)
            {
                if (FailedStudy.Level == Level && string.Equals(FailedStudy.SpellPath, SpellPath, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(FailedStudy.SourceName, SourceName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public List<StudiedSpell> GetStudiedSpells()
        {
            return ListStudiedSpell;
        }

        // A prepared source knows the spells learned for it again after the unlocks cleared what the character knows.
        public void LearnStudiedSpells(PlayerCharacter Student)
        {
            foreach (StudiedSpell OwnedStudiedSpell in ListStudiedSpell)
            {
                if (Student.Combat.HasSpellcastingSource(OwnedStudiedSpell.SourceName)
                    && Student.Combat.GetSpellcastingSource(OwnedStudiedSpell.SourceName).Preparation != SpellcastingSource.Preparations.Spontaneous)
                {
                    Student.Spells.Learn(OwnedStudiedSpell.LearnedSpell, OwnedStudiedSpell.SourceName, 0);
                }
            }
        }

        public bool CanBeginStudy(PlayerCharacter Student)
        {
            return CurrentStudy == null && Student.Combat.CombatEncounter == null && Student.CurrentHP > 0 && !Student.Life.Away.Busy;
        }

        public void BeginStudy(PlayerCharacter Student, SpellStudy Study)
        {
            CurrentStudy = Study;
            StudyPosition = Student.Position;
            StudyMap = Student.SharedMapContex.CurrentMapInfo;
            StudyEndHour = Student.SimHour + Study.Hours;
            if (Study.Hours == 1)
            {
                Student.Logs.AddLog("Learning " + Study.StudiedSpell.Name + " for 1 hour.");
            }
            else
            {
                Student.Logs.AddLog("Learning " + Study.StudiedSpell.Name + " for " + Study.Hours + " hours.");
            }
        }

        // The study stops when the character fights, leaves, moves or no longer has the writing. At the end of its hours, the character attempts the skill check.
        public void UpdateStudy(PlayerCharacter Student)
        {
            if (CurrentStudy == null)
            {
                return;
            }

            if (Student.Combat.CombatEncounter != null || Student.CurrentHP <= 0 || Student.Life.Away.Busy || Student.SharedMapContex.CurrentMapInfo != StudyMap
                || Vector3.DistanceSquared(StudyPosition, Student.Position) > 1f || !Student.Inventory.CarriesItem(CurrentStudy.SourceWriting))
            {
                Student.Logs.AddLog("Learning " + CurrentStudy.StudiedSpell.Name + " interrupted.");
                CurrentStudy = null;
                return;
            }

            if (Student.SimHour < StudyEndHour)
            {
                return;
            }

            SpellStudy CompletedStudy = CurrentStudy;
            CurrentStudy = null;
            if (Student.Inventory.GetCarriedCoins() < CompletedStudy.Price)
            {
                Student.Logs.AddLog("Could not learn " + CompletedStudy.StudiedSpell.Name + ": the materials cost " + CompletedStudy.Price + " coins.");
                return;
            }

            StrikeDegree CheckDegree = FightRoll.RollCheck(Student, CheckEvent.CheckKinds.Skill, CompletedStudy.SkillProficiency, RandomHelper.Next(20) + 1, CompletedStudy.GetCheckModifier(Student), 0, CompletedStudy.Difficulty);
            ApplyStudyDegree(Student, CompletedStudy, CheckDegree);
        }

        // A critical success spends half the materials and a success all of them to learn the spell. A failure spends none and a critical failure half of them,
        // and the character can try again once it gains a level.
        public void ApplyStudyDegree(PlayerCharacter Student, SpellStudy CompletedStudy, StrikeDegree CheckDegree)
        {
            int SpentCoins = 0;
            if (CheckDegree == StrikeDegree.CriticalSuccess || CheckDegree == StrikeDegree.CriticalFailure)
            {
                SpentCoins = CompletedStudy.Price / 2;
            }
            else if (CheckDegree == StrikeDegree.Success)
            {
                SpentCoins = CompletedStudy.Price;
            }

            Student.Inventory.SetCarriedCoins(Student.Inventory.GetCarriedCoins() - SpentCoins);
            if (CheckDegree == StrikeDegree.CriticalSuccess || CheckDegree == StrikeDegree.Success)
            {
                ListStudiedSpell.Add(new StudiedSpell(CompletedStudy.StudiedSpell.RelativePath, CompletedStudy.SourceName));
                Student.Logs.AddLog("Learned " + CompletedStudy.StudiedSpell.Name + " for " + CompletedStudy.SourceName + " (" + SpentCoins + " coins).");
                Student.UpdateStats();
            }
            else
            {
                ListFailedStudy.Add(new FailedSpellStudy(CompletedStudy.StudiedSpell.RelativePath, CompletedStudy.SourceName, Student.Level));
                Student.Logs.AddLog("Failed to learn " + CompletedStudy.StudiedSpell.Name + " (" + SpentCoins + " coins). It can be tried again at the next level.");
            }
        }

        public void CopyFrom(StudiedSpells Source)
        {
            ListStudiedSpell.Clear();
            ListStudiedSpell.AddRange(Source.ListStudiedSpell);
            ListFailedStudy.Clear();
            ListFailedStudy.AddRange(Source.ListFailedStudy);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(ListStudiedSpell.Count);
            foreach (StudiedSpell SavedStudiedSpell in ListStudiedSpell)
            {
                BW.Write(SavedStudiedSpell.LearnedSpell.RelativePath);
                BW.Write(SavedStudiedSpell.SourceName);
            }

            BW.Write(ListFailedStudy.Count);
            foreach (FailedSpellStudy FailedStudy in ListFailedStudy)
            {
                BW.Write(FailedStudy.SpellPath);
                BW.Write(FailedStudy.SourceName);
                BW.Write(FailedStudy.Level);
            }
        }

        public void Read(BinaryReader BR)
        {
            ListStudiedSpell.Clear();
            int StudiedSpellCount = BR.ReadInt32();
            for (int S = 0; S < StudiedSpellCount; S++)
            {
                string SpellPath = BR.ReadString();
                ListStudiedSpell.Add(new StudiedSpell(SpellPath, BR.ReadString()));
            }

            ListFailedStudy.Clear();
            int FailedStudyCount = BR.ReadInt32();
            for (int F = 0; F < FailedStudyCount; F++)
            {
                string SpellPath = BR.ReadString();
                string SourceName = BR.ReadString();
                ListFailedStudy.Add(new FailedSpellStudy(SpellPath, SourceName, BR.ReadInt32()));
            }
        }
    }
}
