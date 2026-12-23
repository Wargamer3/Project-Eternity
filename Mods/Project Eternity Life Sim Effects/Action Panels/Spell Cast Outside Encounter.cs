using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One way to cast a spell outside an encounter, such as an option it offers or the gemstone it lights: selecting the line goes on to the targets of the spell, or
    /// casts it when it needs none.
    /// </summary>
    public sealed class ActionPanelSpellCastOutsideEncounter : ActionPanelLifeSimPlayer
    {
        private readonly OutsideSpellCast CastWay;

        public ActionPanelSpellCastOutsideEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OutsideSpellCast CastWay)
            : base("SpellCastOutsideEncounter", Owner, MapManager, Panels, true)
        {
            this.CastWay = CastWay;
        }

        // Opens the list of the ways to cast the spell. A single way goes on to its targets at once, unless the prompt has something to warn about.
        public static void OpenCastWays(PlayerOverseer Owner, NavMapGameManager MapManager, string Prompt, bool HasWarning, List<OutsideSpellCast> ListCastWay)
        {
            List<ActionPanel> ListWayPanel = new List<ActionPanel>();
            foreach (OutsideSpellCast CastWay in ListCastWay)
            {
                ListWayPanel.Add(new ActionPanelSpellCastOutsideEncounter(Owner, MapManager, Owner.ActionHolder, CastWay));
            }

            if (ListWayPanel.Count == 1 && !HasWarning)
            {
                Owner.ActionHolder.AddToPanelListAndSelect(ListWayPanel[0]);
            }
            else
            {
                Owner.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Owner, MapManager, Owner.ActionHolder, Prompt, ListWayPanel));
            }
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (CastWay.NeedsTarget())
            {
                AddToPanelListAndSelect(ActionPanelSpellTargetOutsideEncounter.CreateTargetMenu(Owner, MapManager, ListActionMenuChoice, CastWay, new List<PlayerCharacter>()));
                return;
            }

            CastWay.Begin(new List<PlayerCharacter>());
            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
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
            return new ActionPanelSpellCastOutsideEncounter(Owner, MapManager, ListActionMenuChoice, CastWay);
        }

        public override string ToString()
        {
            CastableSpell SpellToCast = CastWay.SpellToCast;
            string Line = SpellToCast.CastSpell.Name;
            // A choice that is a path, such as an item, shows its name.
            if (SpellToCast.Choice.Length > 0)
            {
                Line = System.IO.Path.GetFileName(SpellToCast.Choice);
            }

            if (SpellToCast.Amped)
            {
                Line += " (amped, 1 Focus Point)";
            }

            if (SpellToCast.SpendsSpellSlotWithItem)
            {
                Line += " (1 charge and a spell slot)";
            }

            return Line;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
