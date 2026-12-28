using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Something that a player builds into a raised creature. Its card holds all it adds: strength, cost, element, summoning conditions, skills and territory ability.
    /// </summary>
    public class RaisingPart
    {
        public enum PartTypes { Growth, Element, Condition, Ability, Eraser }

        private const string NeedsElementOption = "Needs Element";

        public readonly string Name;
        public readonly string Path;//The name of the part in an inventory, which holds the parts of every species.
        public readonly PartTypes PartType;
        public readonly string Category;//A creature has a single ability of each category.
        public readonly int SkillPoints;
        public readonly bool NeedsElement;//Works with the element of the creature, which cannot be neutral.

        private readonly string CardPath;
        private readonly string CardAssetPath;

        public CreatureCard Card;//null until it is loaded.

        /// <summary>
        /// PartLine is the line of the part in Species.ini: type, category, skill points and option.
        /// </summary>
        public RaisingPart(string Name, string PartLine, string SpeciesPath, string SpeciesAssetPath)
        {
            this.Name = Name;
            Path = SpeciesPath + "/" + Name;
            CardPath = SpeciesPath + "/Parts/" + Name;
            CardAssetPath = SpeciesAssetPath + "/Parts/" + Name;

            string[] ArrayPartValue = PartLine.Split(',');
            PartType = Enum.Parse<PartTypes>(ArrayPartValue[0]);
            Category = ArrayPartValue[1];
            SkillPoints = int.Parse(ArrayPartValue[2]);
            NeedsElement = ArrayPartValue[3] == NeedsElementOption;
        }

        public void LoadCard(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            if (Card == null)
            {
                Card = new CreatureCard(CardPath, CardAssetPath, null, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            }
        }
    }
}
