using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Lights the item the capability belongs to, or puts it out, such as a torch or a lantern. Lighting one copy of a stack takes it into its own stack.
    /// A light that burnt out burns again for its full time, using up a fuel item it needs, such as oil. In an encounter it spends the capability's actions.
    /// </summary>
    public sealed class ToggleItemLightEffect : ActionEffect
    {
        public ToggleItemLightEffect()
            : base("Toggle Item Light")
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ToggleItemLightEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter LightCarrier = Params.Owner;
            if (Capability.SourceItem == null || !LightCarrier.Inventory.CarriesItem(Capability.SourceItem) || !LightCarrier.Inventory.CanToggleLight(Capability.SourceItem))
            {
                return false;
            }

            OverworldEncounter Encounter = LightCarrier.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return true;
            }

            return LightCarrier.Combat.ActionsLeft >= LightCarrier.Combat.GetDiscountedActionCost(Capability) && Encounter.Fight.AllowsOtherAction(LightCarrier);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            ToggleLight(Capability);
        }

        public override void ActivateAutomatedAction()
        {
            ToggleLight(Params.ActivationContext.ActivatedAction);
        }

        private void ToggleLight(CharacterCapability Capability)
        {
            PlayerCharacter LightCarrier = Params.Owner;
            OverworldEncounter Encounter = LightCarrier.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Item ToggledCopy = LightCarrier.Inventory.ToggleLight(Capability.SourceItem);
                LightCarrier.Logs.AddLog(LightCarrier.Name + GetResultText(ToggledCopy) + ToggledCopy.Name + ".");
                return;
            }

            LightCarrier.Combat.SpendEncounterActions(LightCarrier.Combat.GetDiscountedActionCost(Capability));
            CreatureAction ToggleAction = new CreatureAction(Encounter.Fight, LightCarrier, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Encounter.Fight.StartAction(ToggleAction, new ToggleItemLightAction(Encounter, LightCarrier, Capability));
        }

        // What happened to the item, between the name of its carrier and its own in a log line.
        public static string GetResultText(Item ToggledCopy)
        {
            if (ToggledCopy.IsLit)
            {
                return " lights ";
            }

            return " puts out ";
        }
    }
}
