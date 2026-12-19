using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the encounter menu that spends an action to Sustain one of the spells the character cast.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSustain : OverworldEncounterPanel
    {
        private readonly ActiveSpell SustainedSpell;

        public ActionPanelOverworldEncounterSustain(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell SustainedSpell)
            : base("OverworldEncounterSustain", Owner, MapManager, Panels, Encounter, Character)
        {
            this.SustainedSpell = SustainedSpell;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            if (SustainedSpell.SustainChoosesTarget)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSustainTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell));
                return;
            }

            Encounter.SustainSpell(Character, SustainedSpell);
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
            return new ActionPanelOverworldEncounterSustain(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell);
        }

        public EncounterChoiceCard CreateCard()
        {
            string Text = "Keep " + SustainedSpell.CastSpell.Name + " until the end of your next turn.";
            if (!SustainedSpell.CastSpell.IsSustained)
            {
                Text = "Sustain " + SustainedSpell.CastSpell.Name + ".";
            }

            if (SustainedSpell.SustainChoosesTarget)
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

            return EncounterChoiceCard.CreatePlain(EncounterChoiceCard.Costs.Actions, 1, Text);
        }

        public override string ToString()
        {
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
