using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the creature a spell whose Sustain chooses its target acts on, such as the next target of an attack made again each turn, then Sustains it.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSustainTarget : OverworldEncounterPanel
    {
        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;
        private List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterSustainTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell SustainedSpell, SustainOrder Order)
            : base("OverworldEncounterSustainTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListTarget = SustainOrderRules.GetTargets(Encounter.Fight, SustainedSpell);
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListTarget.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                SustainOnTarget(ListTarget[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        private void SustainOnTarget(PlayerCharacter SustainTarget)
        {
            Order.Target = SustainTarget;
            Encounter.SustainSpell(Character, SustainedSpell, Order);
            MapManager.sndConfirm.Play();
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose a target";
            if (ListTarget.Count == 0)
            {
                Prompt = "No available targets";
            }

            TextHelper.DrawText(g, SustainedSpell.CastSpell.Name + "    " + Prompt, new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color TextColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListTarget[T].Name, new Vector2(40, 78 + T * 24), TextColor);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSustainTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order);
        }
    }
}
