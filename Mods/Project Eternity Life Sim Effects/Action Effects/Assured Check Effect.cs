using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user doesn't roll its next check with one of the skills it is sure of (AssuredChecks), chosen when it has several. The AI decides it at each check instead.
    /// </summary>
    public sealed class AssuredCheckEffect : ActionEffect
    {
        public const string Name = "Assured Check";

        public AssuredCheckEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            return GetSkillChoices(User).Count > 0 && (Encounter == null || Encounter.CanAct(User));
        }

        // The skills it is sure of, but for the one it already chose.
        private static List<string> GetSkillChoices(PlayerCharacter User)
        {
            List<string> ListSkillPath = new List<string>();
            foreach (string SkillPath in User.Combat.AssuredChecks.GetSkillPaths())
            {
                if (!User.Combat.AssuredChecks.IsChosen(SkillPath))
                {
                    ListSkillPath.Add(SkillPath);
                }
            }

            return ListSkillPath;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            foreach (string SkillPath in GetSkillChoices(User))
            {
                ListChoice.Add(new ActionPanelAssuredCheck(Params.User, Params.RootMapContainer, Params.User.ActionHolder, User, SkillPath));
            }

            string Prompt = Capability.Name + "    Choose the skill of your next check";
            if (Encounter == null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Prompt, ListChoice));
            }
            else
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, User,
                    Prompt, ListChoice));
            }
        }

        public static void ChooseSkill(PlayerCharacter User, string SkillPath)
        {
            User.Combat.AssuredChecks.Choose(SkillPath);
            CombatLogLine ChoiceLine = new CombatLogLine().AddCombatant(User).AddText(" won't roll the next ").AddAction(SkillPath).AddText(" check.");
            if (User.Combat.CombatEncounter != null)
            {
                User.Combat.CombatEncounter.Fight.ReportOutcome(ChoiceLine);
            }
            else
            {
                User.Logs.AddLog(ChoiceLine.GetPlainText());
            }
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new AssuredCheckEffect();
        }
    }
}
