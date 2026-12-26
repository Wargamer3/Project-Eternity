using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Crawl: a prone creature moves a few feet and stays prone (OverworldEncounter.UseCrawl).
    public sealed class EncounterCrawlEffect : ActionEffect
    {
        public const string Name = "Encounter Crawl";

        public EncounterCrawlEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            return Encounter != null && Mover.Combat.ActionsLeft >= Encounter.GetActionCost(Mover, Capability) && Encounter.CanCrawl(Mover);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterCrawl(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Mover, Capability, Encounter.GetActionCost(Mover, Capability)));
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
            return new EncounterCrawlEffect();
        }
    }
}
