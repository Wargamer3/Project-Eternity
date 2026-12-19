using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Trait
    {
        public readonly string AssetPath = string.Empty;
        public string Name;
        public string Description;
        public string SkillChainName;
        public List<BaseAutomaticSkill> ListActiveSkill;
        public List<Unlockable> ListUnlockable;
        // The PF2e trait groups the trait belongs to, such as Ancestry for Elf or Class for Monk.
        public List<string> ListGroup;

        public Trait()
        {
            Name = string.Empty;
            Description = string.Empty;
            SkillChainName = string.Empty;
            ListActiveSkill = new List<BaseAutomaticSkill>();
            ListUnlockable = new List<Unlockable>();
            ListGroup = new List<string>();
        }

        public Trait(string FilePath)
        {
            AssetPath = FilePath.Replace('\\', '/');
            FileStream FS = new FileStream("Content/Life Sim/Traits/" + FilePath + ".pet", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Read(BR);
            BR.Close();
            FS.Close();
        }

        public void Read(BinaryReader BR)
        {
            Name = BR.ReadString();
            Description = BR.ReadString();
            SkillChainName = BR.ReadString();
            ListActiveSkill = new List<BaseAutomaticSkill>();
            if (!string.IsNullOrEmpty(SkillChainName))
            {
                LoadSkillChain();
            }

            byte ListUnlockableCount = BR.ReadByte();
            ListUnlockable = new List<Unlockable>(ListUnlockableCount);
            for (int U = 0; U < ListUnlockableCount; ++U)
            {
                ListUnlockable.Add(new Unlockable(BR));
            }

            byte ListGroupCount = BR.ReadByte();
            ListGroup = new List<string>(ListGroupCount);
            for (int G = 0; G < ListGroupCount; ++G)
            {
                ListGroup.Add(BR.ReadString());
            }
        }

        public bool IsInGroup(string Group)
        {
            foreach (string ActiveGroup in ListGroup)
            {
                if (string.Equals(ActiveGroup, Group, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void LoadSkillChain()
        {
            FileStream FS = new FileStream("Content/Life Sim/Effect Chains/" + SkillChainName + ".pesc", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            int SkillCount = BR.ReadInt32();
            for (int S = 0; S < SkillCount; ++S)
            {
                BaseAutomaticSkill LoadedSkill = new BaseAutomaticSkill(BR, LifeSimCharacterParams.DicRequirement, LifeSimCharacterParams.DicEffect, LifeSimCharacterParams.DicAutomaticSkillTarget);
                InitSkillChainTarget(LoadedSkill);
                ListActiveSkill.Add(LoadedSkill);
            }

            BR.Close();
            FS.Close();
        }

        // The chain editor leaves the targets empty: every effect of a trait applies to its owner.
        private void InitSkillChainTarget(BaseAutomaticSkill ActiveSkill)
        {
            foreach (BaseSkillLevel ActiveSkillLevel in ActiveSkill.ListSkillLevel)
            {
                foreach (BaseSkillActivation ActiveSkillActivation in ActiveSkillLevel.ListActivation)
                {
                    for (int E = 0; E < ActiveSkillActivation.ListEffect.Count; ++E)
                    {
                        ActiveSkillActivation.ListEffectTarget[E].Add(LifeSimAutomaticTargetType.SelfTargetName);
                        ActiveSkillActivation.ListEffectTargetReal[E].Add(LifeSimCharacterParams.DicAutomaticSkillTarget[LifeSimAutomaticTargetType.SelfTargetName]);

                        foreach (BaseAutomaticSkill ActiveFollowingSkill in ActiveSkillActivation.ListEffect[E].ListFollowingSkill)
                        {
                            InitSkillChainTarget(ActiveFollowingSkill);
                        }
                    }
                }
            }
        }

        public void Write(BinaryWriter BW)
        {
            string Name2 = Name;

            string NameOrDefault;

            if (Name2 != null)
            {
                NameOrDefault = Name2;
            }
            else
            {
                NameOrDefault = string.Empty;
            }

            BW.Write(NameOrDefault);
            string Description2 = Description;

            string DescriptionOrDefault;

            if (Description2 != null)
            {
                DescriptionOrDefault = Description2;
            }
            else
            {
                DescriptionOrDefault = string.Empty;
            }

            BW.Write(DescriptionOrDefault);
            BW.Write(SkillChainName);
            BW.Write((byte)ListUnlockable.Count);
            foreach (Unlockable ActiveUnlockable in ListUnlockable)
            {
                ActiveUnlockable.Write(BW);
            }

            BW.Write((byte)ListGroup.Count);
            foreach (string ActiveGroup in ListGroup)
            {
                BW.Write(ActiveGroup);
            }
        }
    }
}
