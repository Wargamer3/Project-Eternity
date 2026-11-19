using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SkillActivationContext
    {
        public Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation;
        public Card SkillSourceItem { get; }
        public CreatureCard SkillSourceCreature { get; }
        public bool ActivatedByItem => SkillSourceItem != null;

        public Enchant CreatureEnchant { get; }
        public Enchant PlayerEnchant { get; }
        public string RequirementName { get; }

        public SkillActivationContext(Card SkillSourceItem, Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation, CreatureCard SkillSourceCreature = null,
            Enchant CreatureEnchant = null, Enchant PlayerEnchant = null, string RequirementName = null)
        {
            this.SkillSourceItem = SkillSourceItem;
            this.SkillSourceCreature = SkillSourceCreature;
            this.DicSkillActivation = DicSkillActivation;
            this.CreatureEnchant = CreatureEnchant;
            this.PlayerEnchant = PlayerEnchant;
            this.RequirementName = RequirementName;
        }
    }
}
