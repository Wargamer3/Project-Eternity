using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the encounter menu that spends an action to Dismiss one of the spells the character cast, such as a battle form.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterDismiss : OverworldEncounterPanel
    {
        private readonly ActiveSpell DismissedSpell;

        public ActionPanelOverworldEncounterDismiss(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell DismissedSpell)
            : base("OverworldEncounterDismiss", Owner, MapManager, Panels, Encounter, Character)
        {
            this.DismissedSpell = DismissedSpell;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            Encounter.DismissSpell(Character, DismissedSpell);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterDismiss(Owner, MapManager, ListActionMenuChoice, Encounter, Character, DismissedSpell);
        }

        public EncounterChoiceCard CreateCard()
        {
            CreatureAction CardAction = CreatureAction.CreateConcentration(Character, "Dismiss");
            string Warning = ConditionRules.GetFlatCheckWarning(CardAction) + KnownSpellTriggers.GetWarning(Encounter.Fight, CardAction);
            return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, Warning + "End " + DismissedSpell.CastSpell.Name + ".");
        }

        public override string ToString()
        {
            return "Dismiss " + DismissedSpell.CastSpell.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
