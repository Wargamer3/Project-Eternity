using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SkillActivationContext
    {
        public readonly Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation;
        public readonly Card SkillSourceItem;
        public readonly bool IsSkillUserAbility;
        public readonly string RequirementName;

        public bool ActivatedByItem
        {
            get
            {
                return SkillSourceItem != null;
            }
        }

        public SkillActivationContext(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation, Card SkillSourceItem, bool IsSkillUserAbility, string RequirementName)
        {
            this.DicSkillActivation = DicSkillActivation;
            this.SkillSourceItem = SkillSourceItem;
            this.IsSkillUserAbility = IsSkillUserAbility;
            this.RequirementName = RequirementName;
        }
    }
}
