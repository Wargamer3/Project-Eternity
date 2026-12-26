using System;
using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells the character learned with Learn a Spell, and the spells it failed to learn at a level.
    // The learned spells stay through the unlocks: each pass, a prepared source knows them again, and a spontaneous source can choose them when it learns spells.
    public sealed class StudiedSpells
    {
        private readonly List<StudiedSpell> ListStudiedSpell;
        private readonly List<FailedSpellStudy> ListFailedStudy;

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

        // The student failed to learn the spell at its level, and it isn't time yet to try again for one that doesn't wait for the next level.
        public bool MustWait(PlayerCharacter Student, string SpellPath, string SourceName)
        {
            bool WaitsForTime = Student.Combat.StudyRetryDays > 0;
            return HasFailedAtLevel(SpellPath, SourceName, Student.Level) && (!WaitsForTime || Student.Combat.HasTimedCooldown(GetRetryKey(SpellPath, SourceName)));
        }

        private static string GetRetryKey(string SpellPath, string SourceName)
        {
            return "Learn " + SpellPath + " " + SourceName;
        }

        private bool HasFailedAtLevel(string SpellPath, string SourceName, int Level)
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

        // A critical success spends half the materials and a success all of them to learn the spell. A failure spends none and a critical failure half of them,
        // and the character can try again once it gains a level.
        public void ApplyStudyDegree(PlayerCharacter Student, SpellStudy CompletedStudy, StrikeDegree CheckDegree)
        {
            if (CheckDegree == StrikeDegree.Success && Student.Combat.ImprovesStudySuccess)
            {
                CheckDegree = StrikeDegree.CriticalSuccess;
            }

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
                string RetryText = "at the next level.";
                if (Student.Combat.StudyRetryDays > 0)
                {
                    Student.Combat.StartTimedCooldown(GetRetryKey(CompletedStudy.StudiedSpell.RelativePath, CompletedStudy.SourceName), Student.Combat.StudyRetryDays * 24d);
                    RetryText = "in " + Student.Combat.StudyRetryDays + " days or at the next level.";
                }

                Student.Logs.AddLog("Failed to learn " + CompletedStudy.StudiedSpell.Name + " (" + SpentCoins + " coins). It can be tried again " + RetryText);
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
