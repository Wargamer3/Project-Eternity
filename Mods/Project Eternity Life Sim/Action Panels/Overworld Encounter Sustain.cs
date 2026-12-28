using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the encounter menu that spends an action to Sustain one of the spells the character cast, with one of its options when it has some. It first asks for
    /// the creature the spell acts on, where the barrier it raises stands, or which of its blocks move.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSustain : OverworldEncounterPanel
    {
        private readonly ActiveSpell SustainedSpell;
        // The option of the spell (SpellSustainRules.ListChoice). Empty for a spell without options.
        private readonly string SustainChoice;

        public ActionPanelOverworldEncounterSustain(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell SustainedSpell, string SustainChoice)
            : base("OverworldEncounterSustain", Owner, MapManager, Panels, Encounter, Character)
        {
            this.SustainedSpell = SustainedSpell;
            this.SustainChoice = SustainChoice;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            SustainOrder Order = new SustainOrder();
            Order.Choice = SustainChoice;
            if (SustainOrderRules.NeedsTarget(SustainedSpell, SustainChoice))
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSustainTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order));
                return;
            }

            if (SustainedSpell.SustainRules.ListPlacedChoice.Contains(SustainChoice))
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSustainBarrier(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order));
                return;
            }

            if (SustainedSpell.SustainRules.MovedBlockCount > 0 && SustainedSpell.ListBarrier.Count > 0)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSustainBlocks(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order));
                return;
            }

            Encounter.SustainSpell(Character, SustainedSpell, Order);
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
            return new ActionPanelOverworldEncounterSustain(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, SustainChoice);
        }

        public EncounterChoiceCard CreateCard()
        {
            CreatureAction CardAction = CreatureAction.CreateConcentration(Character, "Sustain");
            string Warning = ConditionRules.GetFlatCheckWarning(CardAction) + KnownSpellTriggers.GetWarning(Encounter.Fight, CardAction);
            if (SustainedSpell.SustainRules.ChangesOption)
            {
                return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, Warning + "Change " + SustainedSpell.CastSpell.Name + " to " + SustainChoice + ".");
            }

            string Text = "Keep " + SustainedSpell.CastSpell.Name + " until the end of your next turn.";
            if (!SustainedSpell.CastSpell.IsSustained)
            {
                Text = "Sustain " + SustainedSpell.CastSpell.Name + ".";
            }

            if (SustainChoice.Length > 0)
            {
                Text += GetChoiceText();
            }
            else if (SustainedSpell.SustainChoosesTarget)
            {
                Text = "Use " + SustainedSpell.CastSpell.Name + " again on a creature you choose.";
                if (SustainedSpell.MaxSustains > 0)
                {
                    Text += " " + (SustainedSpell.MaxSustains - SustainedSpell.SustainCount) + " left.";
                }
            }
            else if (SustainedSpell.RepeatsOnSustain)
            {
                Text += " Its effect happens again on the creatures it affects.";
            }

            if (SustainedSpell.SustainRules.MovesZone(SustainChoice))
            {
                Text += " Its area moves up to " + SustainedSpell.SustainRules.ZoneMoveFeet + " feet.";
            }

            if (SustainedSpell.SustainRules.MovedBlockCount > 0)
            {
                Text += " Move up to " + SustainedSpell.SustainRules.MovedBlockCount + " blocks " + SustainedSpell.SustainRules.BlockMoveFeet + " feet.";
            }

            return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, Warning + Text);
        }

        // What the option asks for, and whether the spell goes on with it or ends.
        private string GetChoiceText()
        {
            string ChoiceText = " " + SustainChoice;
            if (SustainOrderRules.NeedsTarget(SustainedSpell, SustainChoice))
            {
                ChoiceText += ", on a creature you choose";
            }
            else if (SustainedSpell.SustainRules.ListPlacedChoice.Contains(SustainChoice))
            {
                ChoiceText += ", where you place it";
            }

            ChoiceText += ".";
            if (SustainedSpell.SustainRules.ListKeptChoice.Contains(SustainChoice))
            {
                ChoiceText += " The spell goes on with it.";
            }

            if (SustainedSpell.SustainRules.ListEndingChoice.Contains(SustainChoice))
            {
                ChoiceText += " The spell ends.";
            }

            return ChoiceText;
        }

        public override string ToString()
        {
            if (SustainChoice.Length > 0)
            {
                return "Sustain " + SustainedSpell.CastSpell.Name + ": " + SustainChoice;
            }

            if (SustainedSpell.SustainChoosesTarget)
            {
                return "Use " + SustainedSpell.CastSpell.Name + " again";
            }

            return "Sustain " + SustainedSpell.CastSpell.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
