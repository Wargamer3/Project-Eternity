using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rules a world plays with: what a proficiency rank adds, what every character gains as it levels up and how its items count.
    // A world without a rules file plays with the printed rules, which are the values new rules start with.
    public sealed class WorldRules
    {
        public const string ContentFolderPath = "Content/Life Sim/";
        public const string FolderPath = ContentFolderPath + "Rules/";
        public const string FileExtension = ".perules";

        private string _Name;
        private string _Description;
        private int _TrainedBonus = 2;
        private int _ExpertBonus = 4;
        private int _MasterBonus = 6;
        private int _LegendaryBonus = 8;
        private int _ExpertSpecializationDamage = 2;
        private int _MasterSpecializationDamage = 3;
        private int _LegendarySpecializationDamage = 4;
        private int _GreaterExpertSpecializationDamage = 4;
        private int _GreaterMasterSpecializationDamage = 6;
        private int _GreaterLegendarySpecializationDamage = 8;
        private bool _ItemsUseCharacterDC = false;
        private int _BonusWeaponChance = 100;
        private int _LightArmorDexterityBonus = 0;
        private string _ReactionLossConditions = "";
        private string _ResistedIncapacitationCondition = "";
        private int _ResistedIncapacitationValue = 1;
        private string _SpellRankName = "rank";
        private string _CantripName = "Cantrip";
        private readonly AttributeNames _AttributeNames;
        // The traits of weapons that do nothing, such as the striking runes when every character gains their dice.
        public readonly List<string> ListIgnoredWeaponTraitPath;
        // The folders under World Rules whose feats and spells the world offers.
        public readonly List<string> ListContentFolder;
        // The feats, spells and traits the world reads from other files, such as its own version of a printed feat.
        public readonly List<ContentReplacement> ListContentReplacement;
        // What every character gains, each from a level on. There is no last level.
        public readonly List<LevelGain> ListLevelGain;

        public WorldRules()
        {
            _Name = string.Empty;
            _Description = string.Empty;
            _AttributeNames = new AttributeNames();
            ListIgnoredWeaponTraitPath = new List<string>();
            ListContentFolder = new List<string>();
            ListContentReplacement = new List<ContentReplacement>();
            ListLevelGain = new List<LevelGain>();
        }

        public WorldRules(string RulesPath)
            : this()
        {
            using FileStream FS = new FileStream(FolderPath + RulesPath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();

            _TrainedBonus = BR.ReadInt32();
            _ExpertBonus = BR.ReadInt32();
            _MasterBonus = BR.ReadInt32();
            _LegendaryBonus = BR.ReadInt32();

            _ExpertSpecializationDamage = BR.ReadInt32();
            _MasterSpecializationDamage = BR.ReadInt32();
            _LegendarySpecializationDamage = BR.ReadInt32();
            _GreaterExpertSpecializationDamage = BR.ReadInt32();
            _GreaterMasterSpecializationDamage = BR.ReadInt32();
            _GreaterLegendarySpecializationDamage = BR.ReadInt32();

            _ItemsUseCharacterDC = BR.ReadBoolean();
            _BonusWeaponChance = BR.ReadInt32();
            _LightArmorDexterityBonus = BR.ReadInt32();

            _ReactionLossConditions = BR.ReadString();
            _ResistedIncapacitationCondition = BR.ReadString();
            _ResistedIncapacitationValue = BR.ReadInt32();

            _SpellRankName = BR.ReadString();
            _CantripName = BR.ReadString();
            _AttributeNames.Read(BR);

            int IgnoredTraitCount = BR.ReadInt32();
            for (int T = 0; T < IgnoredTraitCount; T++)
            {
                ListIgnoredWeaponTraitPath.Add(BR.ReadString());
            }

            int ContentFolderCount = BR.ReadInt32();
            for (int F = 0; F < ContentFolderCount; F++)
            {
                ListContentFolder.Add(BR.ReadString());
            }

            int ContentReplacementCount = BR.ReadInt32();
            for (int C = 0; C < ContentReplacementCount; C++)
            {
                ListContentReplacement.Add(new ContentReplacement(BR));
            }

            LevelGain.ReadList(BR, ListLevelGain);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);

            BW.Write(_TrainedBonus);
            BW.Write(_ExpertBonus);
            BW.Write(_MasterBonus);
            BW.Write(_LegendaryBonus);

            BW.Write(_ExpertSpecializationDamage);
            BW.Write(_MasterSpecializationDamage);
            BW.Write(_LegendarySpecializationDamage);
            BW.Write(_GreaterExpertSpecializationDamage);
            BW.Write(_GreaterMasterSpecializationDamage);
            BW.Write(_GreaterLegendarySpecializationDamage);

            BW.Write(_ItemsUseCharacterDC);
            BW.Write(_BonusWeaponChance);
            BW.Write(_LightArmorDexterityBonus);

            BW.Write(_ReactionLossConditions);
            BW.Write(_ResistedIncapacitationCondition);
            BW.Write(_ResistedIncapacitationValue);

            BW.Write(_SpellRankName);
            BW.Write(_CantripName);
            _AttributeNames.Write(BW);

            BW.Write(ListIgnoredWeaponTraitPath.Count);
            foreach (string IgnoredTraitPath in ListIgnoredWeaponTraitPath)
            {
                BW.Write(IgnoredTraitPath);
            }

            BW.Write(ListContentFolder.Count);
            foreach (string ContentFolder in ListContentFolder)
            {
                BW.Write(ContentFolder);
            }

            BW.Write(ListContentReplacement.Count);
            foreach (ContentReplacement ActiveReplacement in ListContentReplacement)
            {
                ActiveReplacement.Write(BW);
            }

            LevelGain.WriteList(BW, ListLevelGain);
        }

        public int GetRankBonus(Proficiency.ProficiencyRanks Rank)
        {
            switch (Rank)
            {
                case Proficiency.ProficiencyRanks.Trained:
                    return _TrainedBonus;

                case Proficiency.ProficiencyRanks.Expert:
                    return _ExpertBonus;

                case Proficiency.ProficiencyRanks.Master:
                    return _MasterBonus;

                case Proficiency.ProficiencyRanks.Legendary:
                    return _LegendaryBonus;
            }

            return 0;
        }

        // The damage a weapon specialization adds with a weapon of a rank. That of the greater one replaces the first.
        public int GetSpecializationDamage(Proficiency.ProficiencyRanks Rank, bool IsGreater)
        {
            switch (Rank)
            {
                case Proficiency.ProficiencyRanks.Expert:
                    if (IsGreater)
                    {
                        return _GreaterExpertSpecializationDamage;
                    }

                    return _ExpertSpecializationDamage;

                case Proficiency.ProficiencyRanks.Master:
                    if (IsGreater)
                    {
                        return _GreaterMasterSpecializationDamage;
                    }

                    return _MasterSpecializationDamage;

                case Proficiency.ProficiencyRanks.Legendary:
                    if (IsGreater)
                    {
                        return _GreaterLegendarySpecializationDamage;
                    }

                    return _LegendarySpecializationDamage;
            }

            return 0;
        }

        // The file a feat, a spell or a trait is read from: its own, or the one that takes its place in this world.
        public string GetReadPath(string ContentPath)
        {
            foreach (ContentReplacement ActiveReplacement in ListContentReplacement)
            {
                if (string.Equals(ActiveReplacement.PrintedPath, ContentPath.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase))
                {
                    return ActiveReplacement.ReplacementPath;
                }
            }

            return ContentPath;
        }

        public bool Replaces(string ContentPath)
        {
            return GetReadPath(ContentPath) != ContentPath;
        }

        // Whether a creature with the condition has no reaction, however many actions the condition leaves it.
        public bool StopsReactions(string ConditionName)
        {
            return BattleCondition.Listed(_ReactionLossConditions, ConditionName);
        }

        public string GetSpellRankText(int Rank)
        {
            return _SpellRankName + " " + Rank;
        }

        public bool IgnoresWeaponTrait(string TraitPath)
        {
            foreach (string IgnoredTraitPath in ListIgnoredWeaponTraitPath)
            {
                if (string.Equals(IgnoredTraitPath, TraitPath.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        #region Properties

        [Category("General")]
        [Description("Name shown when a world is given these rules.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }

            set
            {
                _Name = value;
            }
        }

        [Category("General")]
        [Description("What these rules change, shown under the name.")]
        [DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }

            set
            {
                _Description = value;
            }
        }

        [Category("Proficiency Ranks")]
        [Description("What the Trained rank adds to a check or a DC, on top of the level.")]
        [DefaultValue(2)]
        public int TrainedBonus
        {
            get
            {
                return _TrainedBonus;
            }

            set
            {
                _TrainedBonus = value;
            }
        }

        [Category("Proficiency Ranks")]
        [Description("What the Expert rank adds to a check or a DC, on top of the level.")]
        [DefaultValue(4)]
        public int ExpertBonus
        {
            get
            {
                return _ExpertBonus;
            }

            set
            {
                _ExpertBonus = value;
            }
        }

        [Category("Proficiency Ranks")]
        [Description("What the Master rank adds to a check or a DC, on top of the level.")]
        [DefaultValue(6)]
        public int MasterBonus
        {
            get
            {
                return _MasterBonus;
            }

            set
            {
                _MasterBonus = value;
            }
        }

        [Category("Proficiency Ranks")]
        [Description("What the Legendary rank adds to a check or a DC, on top of the level.")]
        [DefaultValue(8)]
        public int LegendaryBonus
        {
            get
            {
                return _LegendaryBonus;
            }

            set
            {
                _LegendaryBonus = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("Damage Weapon Specialization adds with a weapon the character is an Expert with.")]
        [DefaultValue(2)]
        public int ExpertSpecializationDamage
        {
            get
            {
                return _ExpertSpecializationDamage;
            }

            set
            {
                _ExpertSpecializationDamage = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("Damage Weapon Specialization adds with a weapon the character is a Master with.")]
        [DefaultValue(3)]
        public int MasterSpecializationDamage
        {
            get
            {
                return _MasterSpecializationDamage;
            }

            set
            {
                _MasterSpecializationDamage = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("Damage Weapon Specialization adds with a weapon the character is Legendary with.")]
        [DefaultValue(4)]
        public int LegendarySpecializationDamage
        {
            get
            {
                return _LegendarySpecializationDamage;
            }

            set
            {
                _LegendarySpecializationDamage = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("The whole damage Greater Weapon Specialization adds with a weapon the character is an Expert with.")]
        [DefaultValue(4)]
        public int GreaterExpertSpecializationDamage
        {
            get
            {
                return _GreaterExpertSpecializationDamage;
            }

            set
            {
                _GreaterExpertSpecializationDamage = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("The whole damage Greater Weapon Specialization adds with a weapon the character is a Master with.")]
        [DefaultValue(6)]
        public int GreaterMasterSpecializationDamage
        {
            get
            {
                return _GreaterMasterSpecializationDamage;
            }

            set
            {
                _GreaterMasterSpecializationDamage = value;
            }
        }

        [Category("Weapon Specialization")]
        [Description("The whole damage Greater Weapon Specialization adds with a weapon the character is Legendary with.")]
        [DefaultValue(8)]
        public int GreaterLegendarySpecializationDamage
        {
            get
            {
                return _GreaterLegendarySpecializationDamage;
            }

            set
            {
                _GreaterLegendarySpecializationDamage = value;
            }
        }

        [Category("Items")]
        [Description("A target that saves against an item saves against the class DC or the spell DC of the character who uses it when it is higher than the DC of the item.")]
        [DefaultValue(false)]
        public bool ItemsUseCharacterDC
        {
            get
            {
                return _ItemsUseCharacterDC;
            }

            set
            {
                _ItemsUseCharacterDC = value;
            }
        }

        [Category("Items")]
        [Description("What light armor adds to the most Dexterity it lets its wearer add to the Armor Class.")]
        [DefaultValue(0)]
        public int LightArmorDexterityBonus
        {
            get
            {
                return _LightArmorDexterityBonus;
            }

            set
            {
                _LightArmorDexterityBonus = value;
            }
        }

        [Category("Items")]
        [Description("How many times out of 100 a chest can hold a weapon with a bonus of its own, such as a +1 weapon. 100 for the usual treasure, 0 for never.")]
        [DefaultValue(100)]
        public int BonusWeaponChance
        {
            get
            {
                return _BonusWeaponChance;
            }

            set
            {
                _BonusWeaponChance = value;
            }
        }

        [Category("Conditions")]
        [Description("Conditions separated by commas that leave a creature without reactions until they end, such as Stunned.")]
        [DefaultValue("")]
        public string ReactionLossConditions
        {
            get
            {
                return _ReactionLossConditions;
            }

            set
            {
                _ReactionLossConditions = value;
            }
        }

        [Category("Conditions")]
        [Description("The condition an incapacitation spell leaves for 1 round on a creature whose level is too high for it and that resisted it, such as Stupefied. Empty for none.")]
        [DefaultValue("")]
        public string ResistedIncapacitationCondition
        {
            get
            {
                return _ResistedIncapacitationCondition;
            }

            set
            {
                _ResistedIncapacitationCondition = value;
            }
        }

        [Category("Conditions")]
        [Description("The value of the condition a resisted incapacitation spell leaves.")]
        [DefaultValue(1)]
        public int ResistedIncapacitationValue
        {
            get
            {
                return _ResistedIncapacitationValue;
            }

            set
            {
                _ResistedIncapacitationValue = value;
            }
        }

        [Category("Names")]
        [Description("What the rank of a spell is called, such as level.")]
        [DefaultValue("rank")]
        public string SpellRankName
        {
            get
            {
                return _SpellRankName;
            }

            set
            {
                _SpellRankName = value;
            }
        }

        [Category("Names")]
        [Description("What a cantrip is called, such as Level 0.")]
        [DefaultValue("Cantrip")]
        public string CantripName
        {
            get
            {
                return _CantripName;
            }

            set
            {
                _CantripName = value;
            }
        }

        [Category("Names")]
        [Description("What the attributes are called, such as Agility for Dexterity.")]
        public AttributeNames AttributeNames
        {
            get
            {
                return _AttributeNames;
            }
        }

        #endregion
    }
}
