using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class DiceRoll
    {
        public readonly string DiceText;

        private int NumberOfDice;
        private int DiceValue;
        public string LastRollText;

        public DiceRoll(string DiceText)
        {
            this.DiceText = DiceText;

            if (DiceText.Contains("d"))
            {
                int IndexOfDiceValue = DiceText.IndexOf("d");
                DiceValue = int.Parse(DiceText.Substring(IndexOfDiceValue + 1));
                if (IndexOfDiceValue >= 1)
                {
                    NumberOfDice = int.Parse(DiceText.Substring(0, IndexOfDiceValue));
                }
            }
            else
            {
                NumberOfDice = 1;
                DiceValue = int.Parse(DiceText);
            }
        }

        public int Roll()
        {
            int RollValue = RollDice();
            LastRollText = "{{DiceRoll:" + NumberOfDice + "d" + DiceValue + "}}";
            return RollValue;
        }

        public int Roll(int ExtraValue)
        {
            int RollValue = RollDice();
            LastRollText = "{{DiceRoll:" + NumberOfDice + "d" + DiceValue + " + " + ExtraValue + "}}";
            return RollValue + ExtraValue;
        }

        int RollDice()
        {
            if (DiceValue < 1)
            {
                return 0;
            }

            int Count;
            if (NumberOfDice < 1)
            {
                Count = 1;
            }
            else
            {
                Count = NumberOfDice;
            }
            int RollValue = RandomHelper.Next(DiceValue) + 1;
            for (int D = 1; D < Count; ++D)
            {
                RollValue += RandomHelper.Next(DiceValue) + 1;
            }

            return RollValue;
        }
    }

    public class Proficiency
    {
        public enum ProficiencyRanks { None, Trained, Expert, Master, Legendary }
        public enum ProficiencyCategories { Skill, Lore, Weapon, Armor, Save, Perception, ClassDC, Spell }

        public string Name;
        public string Description;
        public byte BaseValue;
        public string DiceText;
        public DiceRoll DiceRoll;
        // What the proficiency measures. The rules that pick "a skill of your choice" read the Skill and Lore categories.
        public ProficiencyCategories Category = ProficiencyCategories.Skill;

        public const byte KeyAttributeStatSource = 7;
        public bool UsesKeyAttribute;
        public List<PlayerCharacter.CharacterStats> ListStatModifier;

        public List<CharacterCapability> ListBaseAction;
        public List<string> ListBaseActionRelativePath;

        public List<CharacterCapability> ListTrainedAction;
        public List<string> ListTrainedActionRelativePath;

        public List<CharacterCapability> ListExpertAction;
        public List<string> ListExpertActionRelativePath;

        public List<CharacterCapability> ListMasterAction;
        public List<string> ListMasterActionRelativePath;

        public List<CharacterCapability> ListLegendaryAction;
        public List<string> ListLegendaryActionRelativePath;

        public Proficiency()
        {
            Name = string.Empty;
            Description = string.Empty;
            DiceText = string.Empty;
            ListStatModifier = new List<PlayerCharacter.CharacterStats>();
            ListBaseAction = new List<CharacterCapability>();
            ListBaseActionRelativePath = new List<string>();
            ListTrainedAction = new List<CharacterCapability>();
            ListTrainedActionRelativePath = new List<string>();
            ListExpertAction = new List<CharacterCapability>();
            ListExpertActionRelativePath = new List<string>();
            ListMasterAction = new List<CharacterCapability>();
            ListMasterActionRelativePath = new List<string>();
            ListLegendaryAction = new List<CharacterCapability>();
            ListLegendaryActionRelativePath = new List<string>();
        }

        public Proficiency(string FilePath)
        {
            FileStream FS = new FileStream("Content/Life Sim/Proficiencies/" + FilePath + ".pep", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();
            BaseValue = BR.ReadByte();
            DiceText = BR.ReadString();
            DiceRoll = new DiceRoll(DiceText);

            byte ListStatModifierCount = BR.ReadByte();
            ListStatModifier = new List<PlayerCharacter.CharacterStats>(ListStatModifierCount);
            for (int S = 0; S < ListStatModifierCount; ++S)
            {
                byte StatSource = BR.ReadByte();
                if (StatSource == KeyAttributeStatSource)
                {
                    UsesKeyAttribute = true;
                }
                else if (Enum.TryParse(StatSource.ToString(), out PlayerCharacter.CharacterStats Attribute))
                {
                    ListStatModifier.Add(Attribute);
                }
            }

            byte ListBaseActionCount = BR.ReadByte();
            ListBaseAction = new List<CharacterCapability>(ListBaseActionCount);
            ListBaseActionRelativePath = new List<string>(ListBaseActionCount);
            for (int A = 0; A < ListBaseActionCount; ++A)
            {
                ListBaseActionRelativePath.Add(BR.ReadString());
            }

            byte ListTrainedActionCount = BR.ReadByte();
            ListTrainedAction = new List<CharacterCapability>(ListTrainedActionCount);
            ListTrainedActionRelativePath = new List<string>(ListTrainedActionCount);
            for (int A = 0; A < ListTrainedActionCount; ++A)
            {
                ListTrainedActionRelativePath.Add(BR.ReadString());
            }

            byte ListExpertActionCount = BR.ReadByte();
            ListExpertAction = new List<CharacterCapability>(ListExpertActionCount);
            ListExpertActionRelativePath = new List<string>(ListExpertActionCount);
            for (int A = 0; A < ListExpertActionCount; ++A)
            {
                ListExpertActionRelativePath.Add(BR.ReadString());
            }

            byte ListMasterActionCount = BR.ReadByte();
            ListMasterAction = new List<CharacterCapability>(ListMasterActionCount);
            ListMasterActionRelativePath = new List<string>(ListMasterActionCount);
            for (int A = 0; A < ListMasterActionCount; ++A)
            {
                ListMasterActionRelativePath.Add(BR.ReadString());
            }

            byte ListLegendaryActionCount = BR.ReadByte();
            ListLegendaryAction = new List<CharacterCapability>(ListLegendaryActionCount);
            ListLegendaryActionRelativePath = new List<string>(ListLegendaryActionCount);
            for (int A = 0; A < ListLegendaryActionCount; ++A)
            {
                ListLegendaryActionRelativePath.Add(BR.ReadString());
            }

            Category = (ProficiencyCategories)BR.ReadByte();

            BR.Close();
            FS.Close();
        }
    }

    public class ProficiencyLink
    {
        public Proficiency LinkedProficiency;
        public string LinkedProficiencyRelativePath;
        public Proficiency.ProficiencyRanks ProficiencyRank;

        private int StatBonus;
        // The modifier a stat block prints for the skill of a creature, which stands for its attribute, level and rank.
        public readonly bool HasPrintedModifier;
        private readonly int PrintedModifier;

        public ProficiencyLink(string LinkedProficiencyRelativePath)
        {
            this.LinkedProficiencyRelativePath = LinkedProficiencyRelativePath;
        }

        public ProficiencyLink(BestiarySkill PrintedSkill)
        {
            LinkedProficiencyRelativePath = PrintedSkill.SkillPath;
            LinkedProficiency = LifeSimCharacterParams.DicProficiencyByPath[PrintedSkill.SkillPath];
            ProficiencyRank = Proficiency.ProficiencyRanks.Trained;
            HasPrintedModifier = true;
            PrintedModifier = PrintedSkill.Modifier;
        }

        public ProficiencyLink(BinaryReader BR)
        {
            LinkedProficiencyRelativePath = BR.ReadString();
            ProficiencyRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            LinkedProficiency = new Proficiency(LinkedProficiencyRelativePath);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(LinkedProficiencyRelativePath);
            BW.Write((byte)ProficiencyRank);
        }

        public void ComputeStatBonuses(PlayerCharacter Owner)
        {
            if (Owner.MasterStatistics.HasMasterStatistic(LinkedProficiencyRelativePath))
            {
                StatBonus = Owner.MasterStatistics.GetMasterStatisticValue(LinkedProficiencyRelativePath) - LinkedProficiency.BaseValue;
                return;
            }

            if (HasPrintedModifier)
            {
                StatBonus = PrintedModifier - LinkedProficiency.BaseValue;
                return;
            }

            StatBonus = Owner.AutomaticBonuses.GetProficiencyBonus(LinkedProficiencyRelativePath);
            if (LinkedProficiency != null && LinkedProficiency.Category == Proficiency.ProficiencyCategories.ClassDC)
            {
                StatBonus += Owner.AutomaticBonuses.ClassDCBonus;
            }

            if (ProficiencyRank > Proficiency.ProficiencyRanks.None)
            {
                StatBonus += Owner.Level + PracticeMath.RankBonus(ProficiencyRank);

                if (LinkedProficiency != null && LinkedProficiency.UsesKeyAttribute)
                {
                    StatBonus += Owner.GetAttributeModifier(Owner.KeyAttribute);
                }
                else if (LinkedProficiency != null && LinkedProficiency.ListStatModifier != null)
                {
                    foreach (PlayerCharacter.CharacterStats ActiveStat in LinkedProficiency.ListStatModifier)
                    {
                        StatBonus += Owner.GetAttributeModifier(ActiveStat);
                    }
                }
            }
        }

        public int GetValue()
        {
            return LinkedProficiency.BaseValue + StatBonus;
        }

        public int GetValue(PlayerCharacter Character)
        {
            int Value = GetValue() + Character.GetProficiencyItemBonus(LinkedProficiencyRelativePath);
            if ((LinkedProficiency.UsesKeyAttribute && Character.KeyAttribute == PlayerCharacter.CharacterStats.DEX) ||
                (!LinkedProficiency.UsesKeyAttribute && LinkedProficiency.ListStatModifier.Contains(PlayerCharacter.CharacterStats.DEX)))
            {
                Value -= Character.Combat.StatusPenalty("DEX");
            }
            return Value;
        }

        // The modifier of a check with the skill: its value, the bonus of the spells on the character and the worst status penalty of the skill or of its attributes.
        public int GetCheckModifier(PlayerCharacter Character)
        {
            int StatusPenalty = Character.Combat.StatusPenalty(LinkedProficiencyRelativePath);
            foreach (PlayerCharacter.CharacterStats SkillAttribute in LinkedProficiency.ListStatModifier)
            {
                StatusPenalty = Math.Max(StatusPenalty, Character.Combat.StatusPenalty(SkillAttribute.ToString()));
            }

            return GetValue(Character) + Character.ActiveSpells.GetSkillBonus(LinkedProficiencyRelativePath) - StatusPenalty;
        }

        public int Roll()
        {
            return LinkedProficiency.BaseValue + StatBonus + LinkedProficiency.DiceRoll.Roll();
        }

        public override string ToString()
        {
            return LinkedProficiencyRelativePath + " - " + ProficiencyRank;
        }
    }
}
