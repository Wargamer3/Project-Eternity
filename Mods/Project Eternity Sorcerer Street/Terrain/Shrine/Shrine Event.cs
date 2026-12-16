using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A result a shrine can draw: the name and oracle it shows, and the skill chain it activates.</summary>
    public class ShrineEvent
    {
        public const string FolderPath = "Content/Sorcerer Street/Shrine Events/";
        public const string FileExtension = ".pese";
        public const string OnShrineRequirementName = "Sorcerer Street On Shrine";

        public readonly string Path;
        public readonly string Name;
        public readonly string OracleAnimationPath;
        public readonly bool HasOminousOpening;
        public readonly string SkillChainName;
        public readonly List<BaseAutomaticSkill> ListActiveSkill;

        /// <summary>Loads the event. The skill chain is only loaded when the skill dictionaries are given.</summary>
        public ShrineEvent(string Path, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            this.Path = Path;
            ListActiveSkill = new List<BaseAutomaticSkill>();

            using FileStream FS = File.OpenRead(ContentPaths.GetReadPath(FolderPath + Path + FileExtension));
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Name = BR.ReadString();
            OracleAnimationPath = BR.ReadString();
            HasOminousOpening = BR.ReadBoolean();
            SkillChainName = BR.ReadString();

            if (!string.IsNullOrWhiteSpace(SkillChainName) && DicRequirement != null)
            {
                LoadSkillChain(DicRequirement, DicEffect, DicAutomaticSkillTarget);
            }
        }

        private void LoadSkillChain(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            using FileStream FS = File.OpenRead(ContentPaths.GetReadPath("Content/Sorcerer Street/Skill Chains/" + SkillChainName + ".pesc"));
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            int SkillCount = BR.ReadInt32();
            for (int S = 0; S < SkillCount; ++S)
            {
                BaseAutomaticSkill LoadedSkill = new BaseAutomaticSkill(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget);
                InitSkillChainTarget(LoadedSkill, DicAutomaticSkillTarget);
                ListActiveSkill.Add(LoadedSkill);
            }
        }

        // The chain editor leaves the targets empty: every effect starts from the player who visits the shrine.
        private void InitSkillChainTarget(BaseAutomaticSkill ActiveSkill, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            foreach (BaseSkillLevel ActiveSkillLevel in ActiveSkill.ListSkillLevel)
            {
                foreach (BaseSkillActivation ActiveSkillActivation in ActiveSkillLevel.ListActivation)
                {
                    for (int E = 0; E < ActiveSkillActivation.ListEffect.Count; ++E)
                    {
                        if (ActiveSkillActivation.ListEffect[E] is SorcererStreetEffect)
                        {
                            ActiveSkillActivation.ListEffectTarget[E].Add(SorcererStreetAutomaticTargetType.SelfTargetType);
                            ActiveSkillActivation.ListEffectTargetReal[E].Add(DicAutomaticSkillTarget[SorcererStreetAutomaticTargetType.SelfTargetType]);
                        }

                        foreach (BaseAutomaticSkill ActiveFollowingSkill in ActiveSkillActivation.ListEffect[E].ListFollowingSkill)
                        {
                            InitSkillChainTarget(ActiveFollowingSkill, DicAutomaticSkillTarget);
                        }
                    }
                }
            }
        }

        /// <summary>The visitor is already set in the map context: whether an ability of the chain can play at this shrine. The draw skips events that cannot.</summary>
        public bool CanActivateOnShrine()
        {
            foreach (BaseAutomaticSkill ActiveSkill in ListActiveSkill)
            {
                List<BaseSkillActivation> ListActivation = ActiveSkill.GetAvailableActivation(OnShrineRequirementName);
                if (ListActivation != null && ListActivation.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The visitor is already set in the map context: plays every ability of the chain waiting for a shrine.</summary>
        public void ActivateOnShrine()
        {
            foreach (BaseAutomaticSkill ActiveSkill in ListActiveSkill)
            {
                List<BaseSkillActivation> ListActivation = ActiveSkill.GetAvailableActivation(OnShrineRequirementName);
                if (ListActivation == null)
                {
                    continue;
                }

                foreach (BaseSkillActivation ActiveActivation in ListActivation)
                {
                    ActiveActivation.Activate(ActiveSkill.Name);
                }
            }
        }
    }
}
