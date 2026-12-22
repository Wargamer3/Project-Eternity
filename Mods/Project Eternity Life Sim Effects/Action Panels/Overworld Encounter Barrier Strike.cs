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
    /// Chooses the section of a spell's barrier the character Strikes, among those its weapon reaches: up and down go through them, the chosen one is outlined
    /// on the ground, and confirming Strikes it. Escape declines.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterBarrierStrike : OverworldEncounterPanel
    {
        private static readonly Color ChosenColor = new Color(255, 220, 80, 220);

        private readonly CharacterCapability Capability;
        private readonly Weapon StrikeWeapon;
        private readonly int ActionCost;
        private List<BarrierSectionTarget> ListTarget;

        public ActionPanelOverworldEncounterBarrierStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, Weapon StrikeWeapon, int ActionCost)
            : base("OverworldEncounterBarrierStrike", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.StrikeWeapon = StrikeWeapon;
            this.ActionCost = ActionCost;
            ListTarget = new List<BarrierSectionTarget>();
        }

        public override void OnSelect()
        {
            ListTarget = BarrierStrike.GetTargets(Encounter.Fight, Character, StrikeWeapon);
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListTarget.Count - 1));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || ListTarget.Count == 0 || Owner.CancelPressed())
            {
                CloseChoice();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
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
                StrikeChosenSection();
            }

            if (ListTarget.Count > 0)
            {
                AddChosenOutline();
            }

            Owner.EndKeys();
        }

        private void StrikeChosenSection()
        {
            BarrierSectionTarget ChosenTarget = ListTarget[ActionMenuCursor];
            string StrikeError = BarrierStrike.GetStrikeError(Encounter.Fight, Character, ChosenTarget, StrikeWeapon, ActionCost);
            if (StrikeError.Length > 0)
            {
                Encounter.Fight.LastResult = StrikeError;
                OnSelect();
                return;
            }

            BarrierStrike.Strike(Encounter.Fight, Character, ChosenTarget, StrikeWeapon, RandomHelper.Next(20) + 1, ActionCost);
            CloseChoice();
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

        private void CloseChoice()
        {
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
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
            return new ActionPanelOverworldEncounterBarrierStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, StrikeWeapon, ActionCost);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")   Choose a section to Strike with " + StrikeWeapon.Name, new Vector2(40, 48), Color.LightGray);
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
    }
}
