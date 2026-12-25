using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell a character can know: how it is cast, what it reaches and what defends against it.
    // Its outcomes are the skill chain, and its unlockables are what knowing it gives, such as the stance a stance spell enters.
    public class Spell
    {
        // A spell is cast from a slot, a cantrip costs nothing, and a focus spell costs a Focus Point and adds one to the pool.
        // An action isn't a spell, as a rage: it is used instead of cast, whoever its user is, costs nothing but its actions, and nothing that acts on spells acts on it.
        public enum SpellTypes : byte { Spell, Cantrip, Focus, Action }

        public enum CastingTimes : byte { Actions, Reaction, FreeAction, Minutes }

        public enum Ranges : byte { None, Touch, Feet, Planetary, Varies }

        // Who the spell can target. A creature is a hostile one, a willing creature is the spell user or a creature that is not hostile, and an ally is a creature that is not hostile other than the spell user.
        public enum TargetTypes : byte { None, Creature, Willing, Ally }

        public enum Areas : byte { None, Burst, Emanation, Cone, Line, Cylinder, Cube, Square, Varies }

        public enum Defenses : byte { None, AC, Fortitude, Reflex, Will }

        public enum Durations : byte
        {
            Instant,
            Rounds,
            Minutes,
            Hours,
            Days,
            UntilEndOfNextTurn,
            UntilStartOfNextTurn,
            UntilDailyPreparations,
            Unlimited,
            Varies,
        }

        public readonly string RelativePath;
        // Null until the skills are read.
        private List<BaseAutomaticSkill> ListReadSkill;
        public string Name;
        public string Description;
        public byte Rank = 1;
        public SpellTypes SpellType;
        public List<string> ListTraitsRelativePath;
        public List<string> ListTradition;
        public CastingTimes CastingTime;
        // The actions a cast can spend, such as 1 to 3 for heal.
        public byte MinActions = 2;
        public byte MaxActions = 2;
        public ushort CastingMinutes;
        public Ranges Range;
        public int RangeFeet;
        // The most targets the spell can have, 0 for a spell without targets such as one with an area.
        public byte MaxTargetCount;
        // The targets as the spell names them, such as 1 willing living creature.
        public string TargetDescription;
        public TargetTypes TargetType;
        public Areas Area;
        public int AreaFeet;
        // The height of a cylinder.
        public int AreaHeightFeet;
        // True when an emanation affects its user, such as a spell that helps "you and your allies", or when a line starts beneath its user, as a path of ice.
        // An emanation or a line leaves out its user otherwise.
        public bool AreaIncludesSpellUser;
        public Defenses Defense;
        public bool IsBasicSave;
        public Durations Duration;
        public int DurationValue;
        // A sustained spell lasts while its caster sustains it, up to its duration.
        public bool IsSustained;
        // The spell is heightened every this many ranks above its rank, 0 when it is not.
        public byte HeightenInterval;
        // The ranks with their own heightened entry, such as 4th and 7th.
        public List<byte> ListHeightenedRank;
        public string SkillChainName;
        public List<Unlockable> ListUnlockable;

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

        public Spell()
        {
            RelativePath = string.Empty;
            Name = string.Empty;
            Description = string.Empty;
            ListTraitsRelativePath = new List<string>();
            ListTradition = new List<string>();
            TargetDescription = string.Empty;
            ListHeightenedRank = new List<byte>();
            SkillChainName = string.Empty;
            ListReadSkill = new List<BaseAutomaticSkill>();
            ListUnlockable = new List<Unlockable>();
        }

        // A spell that is about to be used, read with its skills.
        public Spell(string FilePath)
            : this(FilePath, true)
        {
        }

        // The catalog leaves the skills of its thousands of spells for when they are asked for: most are only offered.
        public Spell(string FilePath, bool ReadsSkills)
        {
            RelativePath = FilePath.Replace('\\', '/');
            FileStream FS = new FileStream(WorldRules.ContentFolderPath + LifeSimCharacterParams.Rules.GetReadPath("Spells/" + FilePath) + ".pesp", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();
            Rank = BR.ReadByte();
            SpellType = (SpellTypes)BR.ReadByte();

            byte ListTraitsCount = BR.ReadByte();
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                ListTraitsRelativePath.Add(BR.ReadString());
            }

            byte ListTraditionCount = BR.ReadByte();
            ListTradition = new List<string>(ListTraditionCount);
            for (int T = 0; T < ListTraditionCount; ++T)
            {
                ListTradition.Add(BR.ReadString());
            }

            CastingTime = (CastingTimes)BR.ReadByte();
            MinActions = BR.ReadByte();
            MaxActions = BR.ReadByte();
            CastingMinutes = BR.ReadUInt16();

            Range = (Ranges)BR.ReadByte();
            RangeFeet = BR.ReadInt32();
            MaxTargetCount = BR.ReadByte();
            TargetDescription = BR.ReadString();
            TargetType = (TargetTypes)BR.ReadByte();
            Area = (Areas)BR.ReadByte();
            AreaFeet = BR.ReadInt32();
            AreaHeightFeet = BR.ReadInt32();
            AreaIncludesSpellUser = BR.ReadBoolean();
            Defense = (Defenses)BR.ReadByte();
            IsBasicSave = BR.ReadBoolean();
            Duration = (Durations)BR.ReadByte();
            DurationValue = BR.ReadInt32();
            IsSustained = BR.ReadBoolean();

            HeightenInterval = BR.ReadByte();
            byte ListHeightenedRankCount = BR.ReadByte();
            ListHeightenedRank = new List<byte>(ListHeightenedRankCount);
            for (int H = 0; H < ListHeightenedRankCount; ++H)
            {
                ListHeightenedRank.Add(BR.ReadByte());
            }

            SkillChainName = BR.ReadString();

            byte ListUnlockableCount = BR.ReadByte();
            ListUnlockable = new List<Unlockable>(ListUnlockableCount);
            for (int U = 0; U < ListUnlockableCount; ++U)
            {
                ListUnlockable.Add(new Unlockable(BR));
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

        // TraitPath is the trait's path under Life Sim/Traits, without the extension.
        public bool HasTrait(string TraitPath)
        {
            foreach (string ActiveTraitPath in ListTraitsRelativePath)
            {
                if (string.Equals(ActiveTraitPath, TraitPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsInTradition(string Tradition)
        {
            foreach (string ActiveTradition in ListTradition)
            {
                if (string.Equals(ActiveTradition, Tradition, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The heightened entries a cast at this rank reaches: one for each heighten interval above the rank of the spell.
        public int GetHeightenSteps(int CastRank)
        {
            if (HeightenInterval == 0 || CastRank <= Rank)
            {
                return 0;
            }

            return (CastRank - Rank) / HeightenInterval;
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

        public bool IsAction()
        {
            return SpellType == SpellTypes.Action;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Name);
            BW.Write(Description);
            BW.Write(Rank);
            BW.Write((byte)SpellType);

            BW.Write(Convert.ToByte(ListTraitsRelativePath.Count));
            foreach (string ActiveTraitPath in ListTraitsRelativePath)
            {
                BW.Write(ActiveTraitPath);
            }

            BW.Write(Convert.ToByte(ListTradition.Count));
            foreach (string ActiveTradition in ListTradition)
            {
                BW.Write(ActiveTradition);
            }

            BW.Write((byte)CastingTime);
            BW.Write(MinActions);
            BW.Write(MaxActions);
            BW.Write(CastingMinutes);

            BW.Write((byte)Range);
            BW.Write(RangeFeet);
            BW.Write(MaxTargetCount);
            BW.Write(TargetDescription);
            BW.Write((byte)TargetType);
            BW.Write((byte)Area);
            BW.Write(AreaFeet);
            BW.Write(AreaHeightFeet);
            BW.Write(AreaIncludesSpellUser);
            BW.Write((byte)Defense);
            BW.Write(IsBasicSave);
            BW.Write((byte)Duration);
            BW.Write(DurationValue);
            BW.Write(IsSustained);

            BW.Write(HeightenInterval);
            BW.Write(Convert.ToByte(ListHeightenedRank.Count));
            foreach (byte HeightenedRank in ListHeightenedRank)
            {
                BW.Write(HeightenedRank);
            }

            BW.Write(SkillChainName);

            BW.Write(Convert.ToByte(ListUnlockable.Count));
            foreach (Unlockable ActiveUnlockable in ListUnlockable)
            {
                ActiveUnlockable.Write(BW);
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
