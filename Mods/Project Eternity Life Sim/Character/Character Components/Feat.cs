using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A feat a character takes in a feat slot. Its level and its traits say which slots offer it, and its prerequisites say which characters can take it.
    public class Feat
    {
        public readonly string RelativePath;
        // Null until the skills are read.
        private List<BaseAutomaticSkill> ListReadSkill;
        public string Name;
        public string Description;
        public byte Level = 1;
        public List<string> ListTraitsRelativePath;
        public List<UnlockRequirementEvaluator> ListPrerequisite;
        public string SkillChainName;
        public List<Unlockable> ListUnlockable;
        // A repeatable feat can be taken again for another subject, such as Additional Lore for another Lore.
        public bool IsRepeatable;
        // The subjects the feat is taken for: the proficiencies of these categories and the listed names.
        public List<Proficiency.ProficiencyCategories> ListSubjectCategory;
        public List<string> ListSubject;
        // Only the subjects the character is trained in are offered, as Assurance asks.
        public bool SubjectMustBeTrained;
        // The skills the feat is for: the proficiencies of these categories and the listed ones, such as Medicine for Battle Medicine.
        // A slot limited to skills of some attributes, such as the Skillful Lessons of the investigator, reads them.
        public List<Proficiency.ProficiencyCategories> ListSkillCategory;
        public List<string> ListSkillPath;
        // The subject this feat was taken for, empty for a feat without subjects.
        public readonly string Subject;

        public List<BaseAutomaticSkill> ListActiveSkill
        {
            get
            {
                if (ListReadSkill == null)
                {
                    LoadSkillChain();
                }

                return ListReadSkill;
            }
        }

        public Feat()
        {
            RelativePath = string.Empty;
            Subject = string.Empty;
            ListSubjectCategory = new List<Proficiency.ProficiencyCategories>();
            ListSubject = new List<string>();
            ListSkillCategory = new List<Proficiency.ProficiencyCategories>();
            ListSkillPath = new List<string>();
            Name = string.Empty;
            Description = string.Empty;
            ListTraitsRelativePath = new List<string>();
            ListPrerequisite = new List<UnlockRequirementEvaluator>();
            SkillChainName = string.Empty;
            ListReadSkill = new List<BaseAutomaticSkill>();
            ListUnlockable = new List<Unlockable>();
        }

        public Feat(string FilePath, string Subject)
            : this(FilePath)
        {
            this.Subject = Subject;
        }

        // A feat that is about to be used, read with its skills.
        public Feat(string FilePath)
            : this(FilePath, true)
        {
        }

        // The catalog leaves the skills of its thousands of feats for when they are asked for: most are only offered.
        public Feat(string FilePath, bool ReadsSkills)
        {
            RelativePath = FilePath.Replace('\\', '/');
            Subject = string.Empty;
            FileStream FS = new FileStream(WorldRules.ContentFolderPath + LifeSimCharacterParams.Rules.GetReadPath("Feats/" + FilePath) + ".peft", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();
            Level = BR.ReadByte();

            byte ListTraitsCount = BR.ReadByte();
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }

            byte ListPrerequisiteCount = BR.ReadByte();
            ListPrerequisite = new List<UnlockRequirementEvaluator>(ListPrerequisiteCount);
            for (int P = 0; P < ListPrerequisiteCount; ++P)
            {
                string RequirementName = BR.ReadString();
                ListPrerequisite.Add(LifeSimCharacterParams.DicRequirementByName[RequirementName].LoadCopy(BR));
            }

            SkillChainName = BR.ReadString();

            byte ListUnlockableCount = BR.ReadByte();
            ListUnlockable = new List<Unlockable>(ListUnlockableCount);
            for (int U = 0; U < ListUnlockableCount; ++U)
            {
                ListUnlockable.Add(new Unlockable(BR));
            }

            IsRepeatable = BR.ReadBoolean();
            byte ListSubjectCategoryCount = BR.ReadByte();
            ListSubjectCategory = new List<Proficiency.ProficiencyCategories>(ListSubjectCategoryCount);
            for (int C = 0; C < ListSubjectCategoryCount; ++C)
            {
                ListSubjectCategory.Add((Proficiency.ProficiencyCategories)BR.ReadByte());
            }

            byte ListSubjectCount = BR.ReadByte();
            ListSubject = new List<string>(ListSubjectCount);
            for (int S = 0; S < ListSubjectCount; ++S)
            {
                ListSubject.Add(BR.ReadString());
            }

            SubjectMustBeTrained = BR.ReadBoolean();

            byte ListSkillCategoryCount = BR.ReadByte();
            ListSkillCategory = new List<Proficiency.ProficiencyCategories>(ListSkillCategoryCount);
            for (int C = 0; C < ListSkillCategoryCount; ++C)
            {
                ListSkillCategory.Add((Proficiency.ProficiencyCategories)BR.ReadByte());
            }

            byte ListSkillPathCount = BR.ReadByte();
            ListSkillPath = new List<string>(ListSkillPathCount);
            for (int S = 0; S < ListSkillPathCount; ++S)
            {
                ListSkillPath.Add(BR.ReadString());
            }

            BR.Close();
            FS.Close();

            if (ReadsSkills)
            {
                LoadSkillChain();
            }
        }

        // Without reading them.
        public bool HasSkills()
        {
            if (ListReadSkill == null)
            {
                return !string.IsNullOrEmpty(SkillChainName);
            }

            return ListReadSkill.Count > 0;
        }

        // The name of a subject, without the mark that sets its file apart from another one of the same name: Fire for the domain Fire [0099cb4006].
        public static string GetSubjectLabel(string Subject)
        {
            string SubjectName = Path.GetFileName(Subject);
            int MarkStart = SubjectName.IndexOf(" [", StringComparison.Ordinal);
            if (MarkStart < 0)
            {
                return SubjectName;
            }

            return SubjectName.Substring(0, MarkStart);
        }

        public bool HasSubjects()
        {
            return ListSubjectCategory.Count > 0 || ListSubject.Count > 0;
        }

        // The listed subjects, then the proficiencies of the subject categories.
        public List<string> GetSubjects()
        {
            List<string> ListAvailableSubject = new List<string>(ListSubject);
            ListAvailableSubject.AddRange(LifeSimCharacterParams.GetProficiencyPathsInCategories(ListSubjectCategory));
            return ListAvailableSubject;
        }

        // The listed skills, then the proficiencies of the skill categories.
        public List<string> GetSkillPaths()
        {
            List<string> ListFeatSkillPath = new List<string>(ListSkillPath);
            ListFeatSkillPath.AddRange(LifeSimCharacterParams.GetProficiencyPathsInCategories(ListSkillCategory));
            return ListFeatSkillPath;
        }

        private void LoadSkillChain()
        {
            ListReadSkill = new List<BaseAutomaticSkill>();
            if (string.IsNullOrEmpty(SkillChainName))
            {
                return;
            }

            FileStream FS = new FileStream("Content/Life Sim/Effect Chains/" + SkillChainName + ".pesc", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            int SkillCount = BR.ReadInt32();
            for (int S = 0; S < SkillCount; ++S)
            {
                BaseAutomaticSkill LoadedSkill = new BaseAutomaticSkill(BR, LifeSimCharacterParams.DicRequirement, LifeSimCharacterParams.DicEffect, LifeSimCharacterParams.DicAutomaticSkillTarget);
                ListReadSkill.Add(LoadedSkill);
            }

            BR.Close();
            FS.Close();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Description);
            BW.Write(Level);

            BW.Write(Convert.ToByte(ListTraitsRelativePath.Count));
            foreach (string ActiveTraitPath in ListTraitsRelativePath)
            {
                BW.Write(ActiveTraitPath);
            }

            BW.Write(Convert.ToByte(ListPrerequisite.Count));
            foreach (UnlockRequirementEvaluator ActivePrerequisite in ListPrerequisite)
            {
                ActivePrerequisite.Write(BW);
            }

            BW.Write(SkillChainName);

            BW.Write(Convert.ToByte(ListUnlockable.Count));
            foreach (Unlockable ActiveUnlockable in ListUnlockable)
            {
                ActiveUnlockable.Write(BW);
            }

            BW.Write(IsRepeatable);
            BW.Write(Convert.ToByte(ListSubjectCategory.Count));
            foreach (Proficiency.ProficiencyCategories ActiveCategory in ListSubjectCategory)
            {
                BW.Write((byte)ActiveCategory);
            }

            BW.Write(Convert.ToByte(ListSubject.Count));
            foreach (string ActiveSubject in ListSubject)
            {
                BW.Write(ActiveSubject);
            }

            BW.Write(SubjectMustBeTrained);

            BW.Write(Convert.ToByte(ListSkillCategory.Count));
            foreach (Proficiency.ProficiencyCategories ActiveCategory in ListSkillCategory)
            {
                BW.Write((byte)ActiveCategory);
            }

            BW.Write(Convert.ToByte(ListSkillPath.Count));
            foreach (string ActiveSkillPath in ListSkillPath)
            {
                BW.Write(ActiveSkillPath);
            }
        }

        public override string ToString()
        {
            if (Subject.Length > 0)
            {
                return Name + " (" + GetSubjectLabel(Subject) + ")";
            }

            return Name;
        }
    }
}
