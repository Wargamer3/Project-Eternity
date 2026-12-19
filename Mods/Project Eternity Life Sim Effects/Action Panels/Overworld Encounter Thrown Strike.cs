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
    /// Chooses the target of a weapon thrown through a throw stance, then throws it.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterThrownStrike : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly ReturningThrowStance ThrowStance;
        private readonly Weapon ThrownWeapon;
        private List<PlayerCharacter> ListTarget;
        private bool CanChooseLethal;
        private bool UseLethalDamage;

        public ActionPanelOverworldEncounterThrownStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, ReturningThrowStance ThrowStance, Weapon ThrownWeapon)
            : base("OverworldEncounterThrownStrike", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ThrowStance = ThrowStance;
            this.ThrownWeapon = ThrownWeapon;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListTarget = Encounter.GetThrownStrikeTargets(Character, Capability, ThrowStance, ThrownWeapon);
            CanChooseLethal = OverworldEncounter.IsNonlethalAttack(Character, ThrownWeapon);
            UseLethalDamage = false;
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
            if (CanChooseLethal && (ActiveInputManager.InputLeftPressed() || ActiveInputManager.InputRightPressed()))
            {
                UseLethalDamage = !UseLethalDamage;
                MapManager.sndSelection.Play();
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
            else if (ListTarget.Count > 0 && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Encounter.UseThrownStrike(Character, Capability, ThrowStance, ThrownWeapon, ListTarget[ActionMenuCursor], UseLethalDamage);
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasMainPanel)
                {
                    ListActionMenuChoice.Last().OnSelect();
                }
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterThrownStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ThrowStance, ThrownWeapon);
        }

        public override string ToString()
        {
            return "Throw " + ThrownWeapon.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose a target";
            if (ListTarget.Count == 0)
            {
                Prompt = "No available targets for this action";
            }

            if (CanChooseLethal && ListTarget.Count > 0)
            {
                string DamageMode = "Nonlethal";
                if (UseLethalDamage)
                {
                    DamageMode = "Lethal";
                }

                TextHelper.DrawText(g, DamageMode + "   Left/Right to change", new Vector2(40, 78 + ListTarget.Count * 24), Color.LightGray);
            }

            TextHelper.DrawText(g, ToString() + "    " + Prompt, new Vector2(40, 48), Color.LightGray);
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
    }
}
