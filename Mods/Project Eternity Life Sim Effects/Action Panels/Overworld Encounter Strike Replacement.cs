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
    /// An activity such as Flurry of Maneuvers: the two Strikes of a Strike pair, where one or both are replaced by a maneuver of a list.
    /// Each maneuver is a basic action activated through its own capability, which opens its own panels. The Strike that is kept is made here.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterStrikeReplacement : OverworldEncounterPanel
    {
        private const int AttackCount = 2;

        private readonly CharacterCapability Capability;
        private readonly List<CharacterCapability> ListManeuverCapability;
        private readonly bool DefersAttackPenalty;
        private readonly string StrikeName;
        private readonly UnarmedStrikePair BasePair;
        private readonly bool UseBasePair;
        private List<CharacterCapability> ListAvailableManeuver;
        private List<PlayerCharacter> ListStrikeTarget;
        private EncounterActivity Activity;
        private bool OffersStrike;
        private bool ChoosingStrikeTarget;
        private bool HasUsedStrike;
        private bool HasSpentFlourish;
        private bool UseLethalDamage;

        public ActionPanelOverworldEncounterStrikeReplacement(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, List<CharacterCapability> ListManeuverCapability, bool DefersAttackPenalty,
            string StrikeName, UnarmedStrikePair BasePair, bool UseBasePair)
            : base("OverworldEncounterStrikeReplacement", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ListManeuverCapability = ListManeuverCapability;
            this.DefersAttackPenalty = DefersAttackPenalty;
            this.StrikeName = StrikeName;
            this.BasePair = BasePair;
            this.UseBasePair = UseBasePair;
            ListAvailableManeuver = new List<CharacterCapability>();
            ListStrikeTarget = new List<PlayerCharacter>();
        }

        /// <summary>
        /// The panels of a maneuver select this panel again when they close: the activity only starts the first time.
        /// </summary>
        public override void OnSelect()
        {
            if (Activity == null)
            {
                Activity = Encounter.StartActivity(Character, Capability, DefersAttackPenalty);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                CloseSequence();
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (Encounter.IsMoving(Character))
            {
                Owner.EndKeys();
                return;
            }

            SpendFlourish();
            if (Activity.UsedActionCount >= AttackCount)
            {
                CloseSequence();
                Owner.EndKeys();
                return;
            }

            ListAvailableManeuver = GetAvailableManeuvers();
            ListStrikeTarget = GetStrikeTargets();
            OffersStrike = !HasUsedStrike && ListStrikeTarget.Count > 0 && (Activity.UsedActionCount > 0 || ListAvailableManeuver.Count > 0);
            if (ChoosingStrikeTarget)
            {
                UpdateStrikeTargetChoice();
            }
            else
            {
                UpdateAttackChoice();
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The activity is a flourish when the Strike pair it replaces is one. The flourish is spent with the first attack.
        /// </summary>
        private void SpendFlourish()
        {
            if (HasSpentFlourish || Activity.UsedActionCount == 0)
            {
                return;
            }

            HasSpentFlourish = true;
            if (OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair).Flourish)
            {
                Character.Combat.FlourishUsed = true;
            }
        }

        private List<CharacterCapability> GetAvailableManeuvers()
        {
            List<CharacterCapability> ListManeuver = new List<CharacterCapability>();
            foreach (CharacterCapability ManeuverCapability in ListManeuverCapability)
            {
                if (GetMenuEffect(ManeuverCapability) != null)
                {
                    ListManeuver.Add(ManeuverCapability);
                }
            }

            return ListManeuver;
        }

        /// <summary>
        /// The effect of a basic action that the encounter menu would offer now, or null when it offers none.
        /// </summary>
        private ActionEffect GetMenuEffect(CharacterCapability ManeuverCapability)
        {
            ManeuverCapability.Init(Character.SharedMapContex);
            foreach (ActionEffect ManeuverEffect in ManeuverCapability.ListActionEffect)
            {
                if (ManeuverEffect.CanActivate(ManeuverCapability))
                {
                    return ManeuverEffect;
                }
            }

            return null;
        }

        private List<PlayerCharacter> GetStrikeTargets()
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            UnarmedStrikePair StrikePair = OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair);
            if (StrikePair == null || Character.Combat.IsRestrained())
            {
                return ListTarget;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Encounter.IsStrikeTarget(Character, Combatant, StrikePair.Attack))
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        private void UpdateAttackChoice()
        {
            int ChoiceCount = ListAvailableManeuver.Count;
            if (OffersStrike)
            {
                ChoiceCount++;
            }

            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ChoiceCount - 1));
            if (ChoiceCount == 0)
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddText("No other attack is available."));
                CloseSequence();
            }
            else if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                CloseSequence();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ChoiceCount)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                ConfirmAttackChoice();
            }
        }

        /// <summary>
        /// The Strike is the first line when it is offered, followed by the maneuvers.
        /// </summary>
        private void ConfirmAttackChoice()
        {
            int ManeuverIndex = ActionMenuCursor;
            if (OffersStrike)
            {
                if (ActionMenuCursor == 0)
                {
                    ChoosingStrikeTarget = true;
                    UseLethalDamage = false;
                    return;
                }

                ManeuverIndex--;
            }

            CharacterCapability ManeuverCapability = ListAvailableManeuver[ManeuverIndex];
            GetMenuEffect(ManeuverCapability).ActivateFromMenu(ManeuverCapability);
        }

        private void UpdateStrikeTargetChoice()
        {
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListStrikeTarget.Count - 1));
            if (!OffersStrike || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                ChoosingStrikeTarget = false;
                ActionMenuCursor = 0;
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (CanChooseLethalDamage() && (ActiveInputManager.InputLeftPressed() || ActiveInputManager.InputRightPressed()))
            {
                UseLethalDamage = !UseLethalDamage;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListStrikeTarget.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                Weapon StrikeAttack = OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair).Attack;
                if (Encounter.UseActivityStrike(Character, Activity, StrikeName, StrikeAttack, ListStrikeTarget[ActionMenuCursor], UseLethalDamage))
                {
                    HasUsedStrike = true;
                }

                ChoosingStrikeTarget = false;
                ActionMenuCursor = 0;
            }
        }

        private bool CanChooseLethalDamage()
        {
            UnarmedStrikePair StrikePair = OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair);

            return StrikePair != null && OverworldEncounter.IsNonlethalAttack(Character, StrikePair.Attack);
        }

        private void CloseSequence()
        {
            Encounter.EndActivity(Activity);
            RemoveFromPanelList(this);
            if (IsCurrent() && ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
        }

        protected override void OnCancelPanel()
        {
            Encounter.EndActivity(Activity);
            base.OnCancelPanel();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterStrikeReplacement(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ListManeuverCapability, DefersAttackPenalty,
                StrikeName, BasePair, UseBasePair);
        }

        /// <summary>
        /// The line of this panel in the choice between the equipped weapon and the unarmed Strikes names the attack it strikes with.
        /// </summary>
        public override string ToString()
        {
            if (OverworldEncounter.GetEquippedMeleeStrikePairWeapon(Character, BasePair) != null)
            {
                UnarmedStrikePair StrikePair = OverworldEncounter.GetStrikePair(Character, BasePair, UseBasePair);
                if (StrikePair != null)
                {
                    return Capability.Name + " (" + StrikePair.Attack.Name + ")";
                }
            }

            return Capability.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Encounter.IsMoving(Character) || Activity.UsedActionCount >= AttackCount)
            {
                TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
                return;
            }

            if (ChoosingStrikeTarget)
            {
                string TargetPrompt = "Choose a target for Strike";
                if (CanChooseLethalDamage())
                {
                    if (UseLethalDamage)
                    {
                        TargetPrompt += " (Lethal)";
                    }
                    else
                    {
                        TargetPrompt += " (Nonlethal)";
                    }
                }

                TextHelper.DrawText(g, TargetPrompt, new Vector2(40, 48), Color.LightGray);
                for (int T = 0; T < ListStrikeTarget.Count; T++)
                {
                    DrawChoice(g, ListStrikeTarget[T].Name, T);
                }

                return;
            }

            TextHelper.DrawText(g, Capability.Name + "    Choose attack " + (Activity.UsedActionCount + 1) + " of " + AttackCount, new Vector2(40, 48), Color.LightGray);
            int LineIndex = 0;
            if (OffersStrike)
            {
                DrawChoice(g, "Strike", LineIndex);
                LineIndex++;
            }

            foreach (CharacterCapability AvailableManeuver in ListAvailableManeuver)
            {
                DrawChoice(g, AvailableManeuver.Name, LineIndex);
                LineIndex++;
            }
        }

        private void DrawChoice(CustomSpriteBatch g, string Label, int LineIndex)
        {
            Color ChoiceColor = Color.LightGray;
            if (LineIndex == ActionMenuCursor)
            {
                ChoiceColor = Color.Yellow;
            }

            TextHelper.DrawText(g, Label, new Vector2(40, 72 + LineIndex * 24), ChoiceColor);
        }
    }
}
