using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One way to cast a spell that can target an object: at a section of a spell's barrier within its reach, as a wall of force to disintegrate. Selecting the line
    /// lists the sections; up and down go through them, the chosen one is outlined on the ground, and Enter casts the spell at it (BarrierSpellCast).
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellSection : OverworldEncounterPanel
    {
        private static readonly Color ChosenColor = new Color(255, 220, 80, 220);

        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        // The actions the spell is cast with, and the actions its user pays, fewer for a cast made quicker.
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private List<BarrierSectionTarget> ListTarget;

        public ActionPanelOverworldEncounterSpellSection(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellSection", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            ListTarget = new List<BarrierSectionTarget>();
        }

        public override void OnSelect()
        {
            ListTarget = BarrierSpellCast.GetTargets(Encounter.Fight, SpellToCast, ActionsSpent);
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListTarget.Count - 1));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || ListTarget.Count == 0 || Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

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
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                RemoveFromPanelList(this);
                Encounter.UseManeuver(Character, Capability, new CastSpellManeuver(SpellToCast.CreateAtSection(ListTarget[ActionMenuCursor]), ActionsSpent), null, ActionCost);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }

                Owner.EndKeys();
                return;
            }

            AddChosenOutline();
            Owner.EndKeys();
        }

        // The foot of the chosen section, outlined on the ground.
        private void AddChosenOutline()
        {
            BarrierSectionTarget ChosenTarget = ListTarget[ActionMenuCursor];
            Vector3 Shift = ChunkOrigin.Shift(ChosenTarget.Barrier.Frame);
            List<Vector3> ListOutline = new List<Vector3>();
            ListOutline.Add(ChunkOrigin.ModelWorld(ChosenTarget.Section.Start, Shift));
            ListOutline.Add(ChunkOrigin.ModelWorld(ChosenTarget.Section.End, Shift));
            MapManager.AddGroundPath(ListOutline, 4f, ChosenColor);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")   Choose a section to cast it at", new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                Color ChoiceColor = Color.LightGray;
                if (T == ActionMenuCursor)
                {
                    ChoiceColor = Color.Yellow;
                }

                BarrierSection Section = ListTarget[T].Section;
                TextHelper.DrawText(g, ListTarget[T].Barrier.SourceSpell.CastSpell.Name + ": section " + (ListTarget[T].Barrier.ListSection.IndexOf(Section) + 1) + ", "
                    + Section.HitPoints + "/" + Section.MaxHitPoints + " HP", new Vector2(40, 72 + T * 24), ChoiceColor);
            }
        }

        // As the line of the same cast at a creature (ActionPanelOverworldEncounterSpellCastChoice), at a section.
        public override string ToString()
        {
            string Way = "at a barrier section, ";
            if (SpellToCast.SpendsSpellSlotWithItem)
            {
                Way += "1 charge and a spell slot, ";
            }

            if (SpellToCast.Amped)
            {
                Way = "amped, 1 Focus Point, " + Way;
            }

            if (SpellToCast.Choice.Length == 0)
            {
                return Capability.Name + " (" + Way + ActionCost + ")";
            }

            return Capability.Name + " (" + System.IO.Path.GetFileName(SpellToCast.Choice) + ", " + Way + ActionCost + ")";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellSection(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
