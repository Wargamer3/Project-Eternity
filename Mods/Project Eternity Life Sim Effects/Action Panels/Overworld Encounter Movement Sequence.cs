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
    /// An activity such as Winding Flow: two different movements among Stand, Step and Stride for the cost of the activity.
    /// Stand and Step are basic actions activated through their own capability, which opens its own panels. The Stride is taken here.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterMovementSequence : OverworldEncounterPanel
    {
        private enum Movements { Stand, Step, Stride }

        private const int MovementCount = 2;

        private readonly CharacterCapability Capability;
        private readonly CharacterCapability StandCapability;
        private readonly CharacterCapability StepCapability;
        private readonly bool OncePerRound;
        private readonly List<Movements> ListUsedMovement;
        private List<Movements> ListAvailableMovement;
        private EncounterActivity Activity;
        private Movements ActivatedMovement;
        private bool HasActivatedMovement;
        private int UsedActionCountBeforeActivation;
        private bool ChoosingStrideDestination;
        private bool HasDestination;
        private bool HasSpentRoundUse;

        public ActionPanelOverworldEncounterMovementSequence(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, CharacterCapability Capability, CharacterCapability StandCapability, CharacterCapability StepCapability, bool OncePerRound)
            : base("OverworldEncounterMovementSequence", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.StandCapability = StandCapability;
            this.StepCapability = StepCapability;
            this.OncePerRound = OncePerRound;
            ListUsedMovement = new List<Movements>();
            ListAvailableMovement = new List<Movements>();
        }

        /// <summary>
        /// The panels of a movement select this panel again when they close: the activity only starts the first time.
        /// </summary>
        public override void OnSelect()
        {
            if (Activity == null)
            {
                Activity = Encounter.StartActivity(Character, Capability, false);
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

            if (Encounter.IsMoving(Character))
            {
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            RecordActivatedMovement();
            SpendRoundUse();
            if (Activity.UsedActionCount >= MovementCount)
            {
                CloseSequence();
                Owner.EndKeys();
                return;
            }

            ListAvailableMovement = GetAvailableMovements();
            if (ListAvailableMovement.Count == 0)
            {
                if (Activity.UsedActionCount > 0)
                {
                    Encounter.Fight.ReportOutcome(new CombatLogLine().AddText("No other movement is available."));
                }

                CloseSequence();
            }
            else if (ChoosingStrideDestination)
            {
                UpdateStrideDestination();
            }
            else
            {
                UpdateMovementChoice();
            }

            Owner.EndKeys();
        }

        /// <summary>
        /// The activated movement was used when the activity counted one more basic action. The player may also have left its panels without using it.
        /// </summary>
        private void RecordActivatedMovement()
        {
            if (HasActivatedMovement && Activity.UsedActionCount > UsedActionCountBeforeActivation)
            {
                ListUsedMovement.Add(ActivatedMovement);
            }

            HasActivatedMovement = false;
        }

        /// <summary>
        /// An activity limited to once per round is spent for the round with its first movement.
        /// </summary>
        private void SpendRoundUse()
        {
            if (HasSpentRoundUse || Activity.UsedActionCount == 0)
            {
                return;
            }

            HasSpentRoundUse = true;
            if (OncePerRound)
            {
                Character.Combat.SpendOncePerRound(Capability.RelativePath, Encounter.Fight.Round);
            }
        }

        private List<Movements> GetAvailableMovements()
        {
            List<Movements> ListMovement = new List<Movements>();
            if (!Character.Movement.IsGroundedForCombat())
            {
                return ListMovement;
            }

            if (!ListUsedMovement.Contains(Movements.Stand) && GetMenuEffect(StandCapability) != null)
            {
                ListMovement.Add(Movements.Stand);
            }
            if (!ListUsedMovement.Contains(Movements.Step) && GetMenuEffect(StepCapability) != null)
            {
                ListMovement.Add(Movements.Step);
            }
            if (!ListUsedMovement.Contains(Movements.Stride) && Encounter.CanUseActivityStride(Character, Activity))
            {
                ListMovement.Add(Movements.Stride);
            }

            return ListMovement;
        }

        /// <summary>
        /// The effect of a basic action that the encounter menu would offer now, or null when it offers none.
        /// </summary>
        private ActionEffect GetMenuEffect(CharacterCapability MovementCapability)
        {
            MovementCapability.Init(Character.SharedMapContex);
            foreach (ActionEffect MovementEffect in MovementCapability.ListActionEffect)
            {
                if (MovementEffect.CanActivate(MovementCapability))
                {
                    return MovementEffect;
                }
            }

            return null;
        }

        private void UpdateMovementChoice()
        {
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListAvailableMovement.Count - 1));
            if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                CloseSequence();
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListAvailableMovement.Count)
            {
                ActionMenuCursor++;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                ConfirmMovementChoice(ListAvailableMovement[ActionMenuCursor]);
            }
        }

        private void ConfirmMovementChoice(Movements SelectedMovement)
        {
            switch (SelectedMovement)
            {
                case Movements.Stand:
                    ActivateMovement(SelectedMovement, StandCapability);
                    break;

                case Movements.Step:
                    ActivateMovement(SelectedMovement, StepCapability);
                    break;

                default:
                    ChoosingStrideDestination = true;
                    HasDestination = false;
                    Encounter.Fight.LastResult = "Choose a destination for Stride.";
                    break;
            }
        }

        private void ActivateMovement(Movements SelectedMovement, CharacterCapability MovementCapability)
        {
            ActivatedMovement = SelectedMovement;
            HasActivatedMovement = true;
            UsedActionCountBeforeActivation = Activity.UsedActionCount;
            GetMenuEffect(MovementCapability).ActivateFromMenu(MovementCapability);
        }

        private void UpdateStrideDestination()
        {
            if (!ListAvailableMovement.Contains(Movements.Stride) || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                ChoosingStrideDestination = false;
                return;
            }

            if (PointCursor())
            {
                HasDestination = true;
            }

            if (HasDestination && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (Encounter.UseActivityStride(Character, Activity, GetCursorGroundForCharacter()))
                {
                    ListUsedMovement.Add(Movements.Stride);
                    ChoosingStrideDestination = false;
                    ActionMenuCursor = 0;
                }
            }
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            if (ChoosingStrideDestination && Character.Combat.TemporaryStrideSupport)
            {
                return TraversalSurfaces.Pick(MapManager.UpdatedMaps, Ray, Distance, false, out Hit);
            }

            return base.PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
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
            return new ActionPanelOverworldEncounterMovementSequence(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, StandCapability, StepCapability, OncePerRound);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Encounter.IsMoving(Character) || Activity.UsedActionCount >= MovementCount || ChoosingStrideDestination)
            {
                TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
                return;
            }

            TextHelper.DrawText(g, Capability.Name + "    Choose movement " + (Activity.UsedActionCount + 1) + " of " + MovementCount, new Vector2(40, 48), Color.LightGray);
            for (int M = 0; M < ListAvailableMovement.Count; M++)
            {
                Color ChoiceColor = Color.LightGray;
                if (M == ActionMenuCursor)
                {
                    ChoiceColor = Color.Yellow;
                }

                TextHelper.DrawText(g, ListAvailableMovement[M].ToString(), new Vector2(40, 72 + M * 24), ChoiceColor);
            }
        }
    }
}
