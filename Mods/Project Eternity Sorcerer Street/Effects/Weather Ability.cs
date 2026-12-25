using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The effect of a time period on the whole board. Its global abilities work like those of a creature in play, and both creatures of every battle use its other abilities.
    /// </summary>
    public sealed class WeatherAbility
    {
        public readonly string Name;
        public readonly string Description;
        public readonly GlobalCreatureAbilities GlobalAbilities;
        public readonly List<BaseAutomaticSkill> ListActiveSkill;

        public WeatherAbility(TimePeriod SourceTimePeriod, string SkillChainPath, SorcererStreetBattleParams Params)
        {
            Name = SourceTimePeriod.Name;
            ListActiveSkill = new List<BaseAutomaticSkill>();

            using (BinaryReader BR = new BinaryReader(File.OpenRead(ContentPaths.GetReadPath(SkillChainPath)), Encoding.UTF8))
            {
                int SkillCount = BR.ReadInt32();
                for (int S = 0; S < SkillCount; ++S)
                {
                    ListActiveSkill.Add(new BaseAutomaticSkill(BR, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget));
                }
            }

            Description = GetSkillDescriptions();
            GlobalAbilities = CreatureCard.GetGlobalAbilities(ListActiveSkill);
        }

        public WeatherAbility(WeatherAbility Source, List<BaseAutomaticSkill> ListActiveSkillCopy)
        {
            Name = Source.Name;
            Description = Source.Description;
            GlobalAbilities = Source.GlobalAbilities;
            ListActiveSkill = ListActiveSkillCopy;
        }

        private string GetSkillDescriptions()
        {
            List<string> ListDescription = new List<string>();
            foreach (BaseAutomaticSkill ActiveSkill in ListActiveSkill)
            {
                if (!string.IsNullOrEmpty(ActiveSkill.Description))
                {
                    ListDescription.Add(ActiveSkill.Description);
                }
            }

            return string.Join("\n", ListDescription);
        }
    }
}
