using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Tricks a scroll or a wand its user can't cast from into working for it until the end of its turn (ItemTrick). The user chooses the item when it carries several.
    /// </summary>
    public sealed class TrickItemEffect : ActionEffect
    {
        public const string Name = "Trick Item";

        public TrickItemEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            if (Encounter != null && User.Combat.ActionsLeft < Encounter.GetActionCost(User, Capability))
            {
                return false;
            }

            return ItemTrick.GetTricks(User).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            foreach (ItemTrick OfferedTrick in ItemTrick.GetTricks(User))
            {
                ListChoice.Add(new ActionPanelItemTrick(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Capability, OfferedTrick));
            }

            string Prompt = Capability.Name + "    Choose an item";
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

        // The computer never spends the scrolls and the wands it carries, so it has no use for this.
        public override void ActivateAutomatedAction()
        {
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new TrickItemEffect();
        }
    }
}
