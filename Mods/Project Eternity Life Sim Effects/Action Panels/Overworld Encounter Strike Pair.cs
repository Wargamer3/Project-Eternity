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
    /// Chooses the target of each of the two Strikes of a Strike pair, then makes both. The same target can be chosen twice.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterStrikePair : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly UnarmedStrikePair BasePair;
        private readonly bool UseBasePair;
        private UnarmedStrikePair StrikePair;
        private List<PlayerCharacter> ListTarget;
        private PlayerCharacter FirstTarget;
        private bool CanChooseLethal;
        private bool FirstLethal;
        private bool UseLethalDamage;

        public ActionPanelOverworldEncounterStrikePair(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, UnarmedStrikePair BasePair, bool UseBasePair)
            : base("OverworldEncounterStrikePair", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.BasePair = BasePair;
            this.UseBasePair = UseBasePair;
            ListTarget = new List<PlayerCharacter>();
        }

        /// <summary>
        /// The pair the character strikes with is read when the panel opens: the stance and the weapon in hand cannot change while it is open.
        /// </summary>
        public override void OnSelect()
        {
            FirstTarget = null;
            FirstLethal = false;
            UseLethalDamage = false;
            CanChooseLethal = false;
            ActionMenuCursor = 0;
            ListTarget = new List<PlayerCharacter>();
            StrikePair = OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair);
            if (!OverworldEncounter.CanUseStrikePair(Character, Capability.ActionCost, StrikePair))
            {
                return;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Encounter.IsStrikeTarget(Character, Combatant, StrikePair.Attack))
                {
                    ListTarget.Add(Combatant);
                }
            }

            CanChooseLethal = OverworldEncounter.IsNonlethalAttack(Character, StrikePair.Attack);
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
                ConfirmTarget(ListTarget[ActionMenuCursor]);
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The first confirmation keeps the target and the damage choice of the first Strike. The second one makes both Strikes.
        /// </summary>
        private void ConfirmTarget(PlayerCharacter SelectedTarget)
        {
            if (FirstTarget == null)
            {
                FirstTarget = SelectedTarget;
                FirstLethal = UseLethalDamage;
                UseLethalDamage = false;
                MapManager.sndConfirm.Play();
                return;
            }

            Encounter.UseStrikePair(Character, Capability, StrikePair, FirstTarget, SelectedTarget, FirstLethal, UseLethalDamage);
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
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
            return new ActionPanelOverworldEncounterStrikePair(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, BasePair, UseBasePair);
        }

        /// <summary>
        /// The line of this panel in the choice between the equipped weapon and the unarmed Strikes names what it strikes with.
        /// </summary>
        public override string ToString()
        {
            Weapon Equipped = OverworldEncounter.GetEquippedMeleeStrikePairWeapon(Character, BasePair);
            if (Equipped == null)
            {
                return Capability.Name;
            }

            if (UseBasePair)
            {
                return Capability.Name + " (Unarmed)";
            }

            return Capability.Name + " (" + Equipped.Name + ")";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Prompt = "Choose the first target";
            if (ListTarget.Count == 0)
            {
                Prompt = "No available targets for this action";
            }
            else if (FirstTarget != null)
            {
                Prompt = "First target: " + FirstTarget.Name + ". Choose the second target";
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
