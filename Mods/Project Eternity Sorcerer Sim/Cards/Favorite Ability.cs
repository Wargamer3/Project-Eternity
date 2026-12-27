using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// An ability that a favorite creature can learn. Cards of the boards already have it: it is the skill chain of one of them.
    /// </summary>
    public sealed class FavoriteAbility
    {
        private const string SkillChainsPath = "Content/Sorcerer Street/Skill Chains/";
        private const string SkillChainExtension = ".pesc";

        // As the card writes it, and what the saves know it by.
        public readonly string Name;
        // Relative to the folder of the skill chains, without its extension.
        public readonly string SkillChainPath;
        public readonly string Help;
        public readonly int PointCost;
        // Added to the price of the card.
        public readonly int GoldCost;

        public FavoriteAbility(string Name, Dictionary<string, string> DicSetting)
        {
            this.Name = Name;
            SkillChainPath = DicSetting["Skill Chain"];
            Help = DicSetting["Help"];
            PointCost = int.Parse(DicSetting["Points"]);
            GoldCost = int.Parse(DicSetting["Gold"]);
        }

        public List<BaseAutomaticSkill> LoadSkills(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            using BinaryReader BR = new BinaryReader(File.OpenRead(ContentPaths.GetReadPath(SkillChainsPath + SkillChainPath + SkillChainExtension)), Encoding.UTF8);
            int SkillCount = BR.ReadInt32();
            List<BaseAutomaticSkill> ListSkill = new List<BaseAutomaticSkill>(SkillCount);
            for (int S = 0; S < SkillCount; S++)
            {
                ListSkill.Add(new BaseAutomaticSkill(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget));
            }

            return ListSkill;
        }
    }
}
