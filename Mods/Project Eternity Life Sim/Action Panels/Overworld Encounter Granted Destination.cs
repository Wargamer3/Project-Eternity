using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the character goes with the kind of move it chose among those granted to it. Escape goes back to the list, or keeps the character where it stands when it was
    // the only one.
    public sealed class ActionPanelOverworldEncounterGrantedDestination : OverworldEncounterPanel
    {
        private const int HeightStepFeet = 5;
        private const float PickedRingFeet = 2.5f;

        private readonly GrantedMove Move;
        private readonly GrantedMoveRules.Moves Kind;
        private readonly bool HasOtherMoves;
        private readonly StridePathPreview PathPreview;
        private bool HasDestination;
        // The ground pointed for a move that can end in the air, and how far above it the move ends.
        private Vector3 TargetSurface;
        private int HeightFeet;
        private string MoveError;

        public ActionPanelOverworldEncounterGrantedDestination(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, GrantedMove Move,
            GrantedMoveRules.Moves Kind, bool HasOtherMoves)
            : base("OverworldEncounterGrantedDestination", Owner, MapManager, Panels, Encounter, Move.Mover)
        {
            this.Move = Move;
            this.Kind = Kind;
            this.HasOtherMoves = HasOtherMoves;
            PathPreview = new StridePathPreview(MapManager, Encounter, Character, false);
            MoveError = string.Empty;
        }

        public override void OnSelect()
        {
            HasDestination = false;
            TargetSurface = Character.Position;
            HeightFeet = GetTargetHeightFeet();
            MoveError = string.Empty;
        }

        // A creature that flies can also teleport into the air.
        private bool CanEndInAir()
        {
            return Kind == GrantedMoveRules.Moves.Fly || (Kind == GrantedMoveRules.Moves.Teleport && Character.Combat.Flight != null);
        }

        // How far above the ground a move that must end next to a creature that flies ends.
        private int GetTargetHeightFeet()
        {
            if (!CanEndInAir() || Move.Rules.Ending != GrantedMoveRules.Endings.NextToTarget || Move.Target == null || !OverworldEncounter.IsHoldingFlight(Move.Target))
            {
                return 0;
            }

            float HeightUnits = Move.Target.Position.Z - CombatFrame.GetStandingHeight(CombatFrame.FrameOf(Move.Target), Move.Target.Position);
            return Convert.ToInt32(HeightUnits / PracticeMath.ToUnits(HeightStepFeet)) * HeightStepFeet;
        }

        public override void DoUpdate(GameTime Time)
        {
            if (Encounter.GrantedMoves.GetCurrent() != Move)
            {
                RemoveFromPanelList(this);
            }
            else if (!Move.HasStarted())
            {
                if (Owner.CancelPressed())
                {
                    if (!HasOtherMoves)
                    {
                        Encounter.GrantedMoves.Decline(Character);
                    }

                    RemoveFromPanelList(this);
                }
                else
                {
                    ChooseDestination();
                }
            }

            Owner.EndKeys();
        }

        private void ChooseDestination()
        {
            Owner.Session.WatchFight(Character);
            MapManager.AddGroundRing(ActionPanelOverworldEncounter.GetRingCenter(Character), PracticeMath.ToUnits(Move.GetDistanceFeet(Kind)), 2f, new Color(120, 190, 255, 150));
            // The spaces already picked, for a move that goes to one of several.
            foreach (Vector3 PickedDestination in Move.ListPickedDestination)
            {
                Vector3 PickedCenter = ChunkOrigin.ModelWorld(PickedDestination, ChunkOrigin.Shift(Character.SharedMapContex.CurrentMapInfo));
                MapManager.AddGroundRing(PickedCenter, PracticeMath.ToUnits(PickedRingFeet), 2f, new Color(255, 210, 90, 200));
            }

            Vector3 Destination;
            if (CanEndInAir())
            {
                Destination = GetFlightDestination();
            }
            else
            {
                Destination = GetGroundDestination();
            }

            bool IsConfirmed = Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed() || Owner.IsPaneClicked();
            if (HasDestination && !PointerMiss && IsConfirmed && !Encounter.GrantedMoves.Choose(Character, Kind, Destination))
            {
                MoveError = Encounter.Fight.LastResult;
            }
        }

        private Vector3 GetGroundDestination()
        {
            if (PointCursor())
            {
                HasDestination = true;
                MoveError = string.Empty;
            }

            Vector3 Destination = GetCursorGroundForCharacter();
            if (HasDestination && (Kind == GrantedMoveRules.Moves.Stride || Kind == GrantedMoveRules.Moves.Travel))
            {
                PathPreview.Show(Destination);
            }

            return Destination;
        }

        private Vector3 GetFlightDestination()
        {
            ChunkSurfaceHit Hit;
            if (ReadPointerTarget(null, true, out Hit))
            {
                TargetSurface = GetHitPointForCharacter(Hit);
                HasDestination = true;
                MoveError = string.Empty;
            }

            if (Owner.KeyPressed(Keys.PageUp) || ActiveInputManager.InputRButtonPressed())
            {
                HeightFeet += HeightStepFeet;
            }
            else if (Owner.KeyPressed(Keys.PageDown) || ActiveInputManager.InputLButtonPressed())
            {
                HeightFeet -= HeightStepFeet;
            }

            Vector3 Destination = TargetSurface + Vector3.UnitZ * PracticeMath.ToUnits(HeightFeet);
            PlaceCursorForCharacter(Destination);
            return Destination;
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            if (CanEndInAir())
            {
                return TraversalSurfaces.Pick(MapManager.UpdatedMaps, Ray, Distance, false, out Hit);
            }

            return base.PickPointerTarget(Ray, Distance, ConstructionFloor, Solids, out Hit);
        }

        private string GetPrompt()
        {
            string Prompt = "Choose where to " + GrantedMoveStart.GetName(Kind) + ", up to " + Move.GetDistanceFeet(Kind) + " feet.";
            if (Move.Rules.PickedDestinations > 0)
            {
                Prompt = "Choose space " + (Move.ListPickedDestination.Count + 1) + " of " + Move.Rules.PickedDestinations + ", up to " + Move.GetDistanceFeet(Kind) + " feet away.";
            }

            if (Move.Rules.DestinationSpacingFeet > 0)
            {
                Prompt += " They must be at least " + Move.Rules.DestinationSpacingFeet + " feet from each other.";
            }

            if (Move.Rules.Destination == GrantedMoveRules.Destinations.Drawn)
            {
                Prompt += " One of them is drawn at random.";
            }

            if (Move.Rules.Ending != GrantedMoveRules.Endings.Anywhere)
            {
                Prompt += " It must be " + GrantedMoveEnding.GetPlaceName(Move) + ".";
            }

            if (CanEndInAir())
            {
                Prompt += " Height offset " + HeightFeet + " ft (Page Up / Page Down).";
            }

            if (HasOtherMoves)
            {
                return Prompt + " Enter confirms. Escape returns to the list.";
            }

            if (!Move.CanBeLeftOut(Encounter))
            {
                return Prompt + " Enter confirms. Escape gives up the spell.";
            }

            return Prompt + " Enter confirms. Escape stays.";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Move.SourceName, new Vector2(40, 48), Color.LightGray);
            if (Move.HasStarted())
            {
                return;
            }

            TextHelper.DrawText(g, GetPrompt(), new Vector2(40, 76), Color.LightGray);
            if (MoveError.Length > 0)
            {
                TextHelper.DrawText(g, MoveError, new Vector2(40, 104), Color.LightGray);
            }

            if (HasDestination && Owner.Camera != null)
            {
                MapManager.DrawCursorColumn(g, Owner.Camera, Owner.Cursor.WorldPosition);
                if (PathPreview.HasPlannedPath)
                {
                    PathPreview.DrawDistance(g, GrantedMoveStart.GetName(Kind));
                }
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
            return new ActionPanelOverworldEncounterGrantedDestination(Owner, MapManager, ListActionMenuChoice, Encounter, Move, Kind, HasOtherMoves);
        }

        public override string ToString()
        {
            return GrantedMoveStart.GetName(Kind) + " " + Move.GetDistanceFeet(Kind) + " ft";
        }
    }
}
