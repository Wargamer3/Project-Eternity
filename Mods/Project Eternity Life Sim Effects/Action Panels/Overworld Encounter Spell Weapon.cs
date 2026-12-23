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
    /// Chooses the weapon, or the unarmed attacks, a spell is cast on, one line each with the creature that holds it. The spell is then cast at that creature, or goes on to its
    /// own target for a spell cast at someone else.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellWeapon : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private List<EnchantedWeapon> ListWeapon;

        public ActionPanelOverworldEncounterSpellWeapon(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellWeapon", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
            ListWeapon = new List<EnchantedWeapon>();
        }

        // The only weapon the spell can be cast on isn't asked about, unless choosing it also chooses the creature the spell is cast at.
        public override void OnSelect()
        {
            ListWeapon = SpellToCast.GetWeaponChoices(Encounter.Fight, ActionsSpent);
            ActionMenuCursor = 0;
            if (ListWeapon.Count == 1 && !SpellToCast.TargetsWeaponHolder(ActionsSpent))
            {
                ChooseWeapon(ListWeapon[0]);
            }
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
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor < ListWeapon.Count - 1)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (ListWeapon.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                MapManager.sndConfirm.Play();
                ChooseWeapon(ListWeapon[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        private void ChooseWeapon(EnchantedWeapon ChosenWeapon)
        {
            CastableSpell WeaponSpell = SpellToCast.CreateOnWeapon(ChosenWeapon);
            RemoveFromPanelList(this);
            if (!SpellToCast.TargetsWeaponHolder(ActionsSpent))
            {
                AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, WeaponSpell,
                    ActionsSpent, ActionCost));
                return;
            }

            Encounter.UseManeuver(Character, Capability, new CastSpellManeuver(WeaponSpell, ActionsSpent), ChosenWeapon.Holder, ActionCost);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Capability.Name + " (" + ActionCost + ")    Choose a weapon", new Vector2(40, 48), Color.LightGray);
            for (int W = 0; W < ListWeapon.Count; W++)
            {
                Color TextColor = Color.LightGray;
                if (W == ActionMenuCursor)
                {
                    TextColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListWeapon[W].GetName(), new Vector2(40, 78 + W * 24), TextColor);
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
            return new ActionPanelOverworldEncounterSpellWeapon(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
