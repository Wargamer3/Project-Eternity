using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The fight of a player that drives its character itself in real time (ActionCombat): it runs, strikes, dodges and guards, seen from behind. The pause key stops the fight to give orders.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterAction : OverworldEncounterPanel
    {
        // A player whose character fell sees it for a moment before it goes on with another one.
        private const double FallenSeconds = 1.6d;
        // One that sprints away from the foe it keeps its eyes on flees after this long, and looks where it goes.
        private const double FleeingSeconds = .35d;
        // A shortcut used at once with its button doesn't show the wheel.
        private const double WheelHiddenSeconds = .2d;
        // The wheel stays out of the middle of the pane, where the fight is.
        private const float WheelMargin = 24f;

        private readonly ActionTargetLock TargetLock;
        private readonly ActionCamera View;
        private readonly ActionShortcutBar Shortcuts;
        private readonly ChoiceWheel Wheel;
        private double SecondsSinceFall;
        private double SecondsAway;

        public ActionPanelOverworldEncounterAction(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterAction", Owner, MapManager, Panels, Encounter, Character)
        {
            TargetLock = new ActionTargetLock(Encounter, Character);
            View = Owner.StartActionView(Character);
            Shortcuts = new ActionShortcutBar(Encounter, Character);
            Wheel = new ChoiceWheel(ActionShortcuts.SlotCount, WheelHiddenSeconds);
        }

        public override void OnSelect()
        {
            View.Update(null, 0d);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.PausePressed() && Encounter.HasHostilePair())
            {
                View.ReleaseMouse();
                Wheel.GiveUp();
                Encounter.PauseForOrders();
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterOrders(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                Owner.EndKeys();
                return;
            }

            KeyboardState Held = Keyboard.GetState();
            ActionInput Input = Owner.ReadActionInput(Held);
            PlayerCharacter NextCharacter = GetNextCharacter(Input, gameTime.ElapsedGameTime.TotalSeconds);
            if (NextCharacter != null)
            {
                HandOver(NextCharacter);
                Owner.EndKeys(Held);
                return;
            }

            if (Input.TakesStairs && Encounter.HasHostilePair() && Character.CurrentHP > 0 && ActionStairs.IsAtStairs(Character))
            {
                Owner.EndKeys(Held);
                FleeByStairs();
                return;
            }

            if (Input.OpensShortcuts && Encounter.HasHostilePair())
            {
                View.ReleaseMouse();
                Wheel.GiveUp();
                Encounter.PauseForOrders();
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterShortcuts(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Shortcuts));
            }
            else
            {
                Shortcuts.Update();
                AimWheel(Input, gameTime.ElapsedGameTime.TotalSeconds);
                Drive(Input, gameTime.ElapsedGameTime.TotalSeconds);
            }

            Owner.EndKeys(Held);
        }

        // The slice the wheel is let go over is used as the button of the same shortcut would. The cancel button is one of them until the stick aims at a slice.
        private void AimWheel(ActionInput Input, double Seconds)
        {
            if (Input.Wheel.Cancels && Wheel.IsAiming())
            {
                Input.ForgetShortcut();
                Wheel.GiveUp();
            }
            else if (Input.UsesShortcut())
            {
                Wheel.GiveUp();
            }

            Wheel.Update(Input.Wheel, Seconds);
            if (Wheel.HasChosenSlice())
            {
                Input.Shortcut = Wheel.GetChosenSlice();
            }
        }

        private void FleeByStairs()
        {
            if (ActionStairs.IsHeldByFoe(Encounter, Character))
            {
                Encounter.Action.GetFighter(Character).Notify("A foe is too close to turn your back to it.");
                return;
            }

            View.ReleaseMouse();
            ActionStairs.Take(MapManager, Character);
        }

        // The character the player goes on with: the one it asks for, or the next one a moment after its own fell. Null to keep its own.
        private PlayerCharacter GetNextCharacter(ActionInput Input, double Seconds)
        {
            if (Character.CurrentHP > 0)
            {
                SecondsSinceFall = 0d;
            }
            else
            {
                SecondsSinceFall += Seconds;
            }

            int CharacterStep = Input.CharacterStep;
            if (CharacterStep == 0 && SecondsSinceFall >= FallenSeconds)
            {
                CharacterStep = 1;
            }

            if (CharacterStep == 0 || !Encounter.HasHostilePair())
            {
                return null;
            }

            return ActionParty.GetNextFighter(Owner, Encounter, Character, CharacterStep);
        }

        // The AI goes on with the character, and the player with another one, against the same foe.
        private void HandOver(PlayerCharacter NextCharacter)
        {
            Encounter.ForgetAIPlan(Character);
            Encounter.ForgetAIPlan(NextCharacter);
            RemoveFromPanelList(this);
            Owner.DriveInFight(NextCharacter);
            ActionOrders.PassOn(Owner, Encounter, Character, NextCharacter);
            ActionPanelOverworldEncounterAction NextPanel = new ActionPanelOverworldEncounterAction(Owner, MapManager, ListActionMenuChoice, Encounter, NextCharacter);
            NextPanel.TargetLock.Keep(TargetLock.GetTarget());
            AddToPanelListAndSelect(NextPanel);
        }

        private void Drive(ActionInput Input, double Seconds)
        {
            View.Turn(Input.Look, Seconds);
            TargetLock.Update(View.GetYaw());
            if (Input.SwitchesTarget)
            {
                TargetLock.SwitchTarget(View.GetYaw());
            }

            LookAheadInFlight(Input, Seconds);
            if (Input.PartyOrder != ActionOrders.Orders.None && Encounter.HasHostilePair())
            {
                ActionOrders.Give(Owner, Encounter, Character, TargetLock.GetFacedFoe(View.GetYaw()), Input.PartyOrder);
            }

            // A condition that takes the character from its player also takes its commands.
            if (ActionCombat.IsPlayed(Character))
            {
                DriveBody(Input, Seconds);
            }

            View.Update(TargetLock.GetTarget(), Seconds);
            View.Shake(Encounter.Action.GetFighter(Character).GetShock(), Seconds);
        }

        // With a foe locked, backward is away from it.
        private void LookAheadInFlight(ActionInput Input, double Seconds)
        {
            if (!TargetLock.HasTarget() || !Input.Sprints || Input.Move.Y > -.5f)
            {
                SecondsAway = 0d;
                return;
            }

            SecondsAway += Seconds;
            if (SecondsAway >= FleeingSeconds)
            {
                TargetLock.Release();
            }
        }

        private void DriveBody(ActionInput Input, double Seconds)
        {
            ActionFighter Fighter = Encounter.Action.GetFighter(Character);
            Vector3 Direction = GetDirection(Input.Move);
            if (Encounter.HasHostilePair())
            {
                Fight(Input, Fighter, Direction);
            }

            if (Fighter.GetMoveShare() > 0f)
            {
                Walk(Input, Fighter, Direction, Seconds);
            }
        }

        private void Fight(ActionInput Input, ActionFighter Fighter, Vector3 Direction)
        {
            Fighter.HoldGuard(Input.Guards);
            if (Input.Dodges && !Character.Combat.Prone && !Encounter.CanStride(Character))
            {
                ActionEscape.Struggle(Encounter, Character);
            }
            else if (Input.Dodges)
            {
                Dodge(Fighter, Direction);
            }
            else if (Input.UsesShortcut())
            {
                Shortcuts.Use(Input.Shortcut, TargetLock.GetFacedFoe(View.GetYaw()), GetPointedYaw(Direction));
            }
            else if (Input.Attacks)
            {
                Attack(Fighter, Direction);
            }
        }

        // One that holds a bow or another weapon that shoots uses it, and the others strike.
        private void Attack(ActionFighter Fighter, Vector3 Direction)
        {
            Weapon UsualWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Character);
            if (UsualWeapon != null && UsualWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                if (Fighter.CanPerform() && !ActionShot.Shoot(Encounter, Character, UsualWeapon, TargetLock.GetFacedFoe(View.GetYaw())))
                {
                    Fighter.Notify(Encounter.Fight.LastResult);
                }

                return;
            }

            Weapon AttackWeapon = ActionMoveset.GetWeapon(Character);
            if (AttackWeapon == null)
            {
                Fighter.Notify(Character.Name + " has nothing to strike with.");
                return;
            }

            Fighter.Attack(AttackWeapon, TargetLock.GetAimYaw(AttackWeapon, GetWantedYaw(Direction)));
        }

        // The way the player moves, or else the way it looks.
        private float GetPointedYaw(Vector3 Direction)
        {
            if (Direction != Vector3.Zero)
            {
                return MathF.Atan2(Direction.X, Direction.Y);
            }

            return View.GetYaw();
        }

        // Where the player points on the ground: from the view, or from the line to the locked foe, so that going forward closes in on it. Zero when it points nowhere.
        private Vector3 GetDirection(Vector2 Move)
        {
            if (Move == Vector2.Zero)
            {
                return Vector3.Zero;
            }

            float ForwardYaw = View.GetYaw();
            if (TargetLock.HasTarget())
            {
                ForwardYaw = ActionArc.GetYawTo(Character, TargetLock.GetTarget());
            }

            float Yaw = ForwardYaw - MathF.Atan2(Move.X, Move.Y);
            return new Vector3(MathF.Sin(Yaw), MathF.Cos(Yaw), 0f);
        }

        private void Walk(ActionInput Input, ActionFighter Fighter, Vector3 Direction, double Seconds)
        {
            // A fighter runs without being asked to.
            float Strength = 0f;
            bool IsSprinting = Input.Sprints && !Fighter.IsGuarding;
            if (Direction != Vector3.Zero && Encounter.CanStride(Character))
            {
                Strength = GroundLocomotion.RunStrength;
                if (IsSprinting)
                {
                    Strength = GroundLocomotion.SprintStrength;
                }

                Strength *= Fighter.GetMoveShare() * Math.Min(1f, Input.Move.Length());
                Fighter.MoveOn();
            }

            // The body faces its foe, or where it goes when it sprints or has none.
            if (Fighter.Stage != ActionFighter.Stages.Recover && TargetLock.HasTarget() && !IsSprinting)
            {
                Character.Movement.Move(Direction, Strength, Seconds, ActionArc.GetYawTo(Character, TargetLock.GetTarget()));
            }
            else if (Fighter.Stage != ActionFighter.Stages.Recover && Fighter.IsGuarding)
            {
                Character.Movement.Move(Direction, Strength, Seconds, View.GetYaw());
            }
            else
            {
                Character.Movement.Move(Direction, Strength, Seconds);
            }

            ActionStep.HastenLegs(Character, Seconds);
        }

        // Without a direction, the body jumps back from its foe.
        private void Dodge(ActionFighter Fighter, Vector3 Direction)
        {
            float FacingYaw = GetWantedYaw(Direction);
            if (TargetLock.HasTarget())
            {
                FacingYaw = ActionArc.GetYawTo(Character, TargetLock.GetTarget());
            }

            if (Direction == Vector3.Zero)
            {
                Direction = new Vector3(-MathF.Sin(FacingYaw), -MathF.Cos(FacingYaw), 0f);
            }

            Fighter.Dodge(Direction, FacingYaw);
        }

        // The way the player points, or else the way its character faces.
        private float GetWantedYaw(Vector3 Direction)
        {
            if (Direction != Vector3.Zero)
            {
                return MathF.Atan2(Direction.X, Direction.Y);
            }

            return ThirdPersonRig.YawOf(Character.RotationMatrix);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionHud.Draw(g, Encounter, View.Camera, Character, TargetLock.GetTarget());
            if (ActionParty.GetNextFighter(Owner, Encounter, Character, 1) != null)
            {
                TextHelper.DrawText(g, "Q, E / D-pad left, right change character", new Vector2(40, 72), Color.LightGray);
            }

            if (ActionOrders.HasCompanion(Owner, Encounter, Character))
            {
                TextHelper.DrawText(g, "Group: F / Y attack my target | R / X stay close | C / D-pad down fall back | V / D-pad up fight as you like", new Vector2(40, 96), Color.LightGray);
            }

            if (ActionStairs.IsAtStairs(Character))
            {
                TextHelper.DrawTextMiddleAligned(g, ActionStairs.GetPrompt(Character), new Vector2(g.GraphicsDevice.Viewport.Width / 2, 130), Color.LightGreen);
            }

            ActionShortcutHud.Draw(g, Encounter, Character, Shortcuts);
            if (Wheel.IsShown())
            {
                Viewport Pane = g.GraphicsDevice.Viewport;
                float Radius = ChoiceWheelDrawing.GetRadius(Pane.Width, Pane.Height);
                ChoiceWheelDrawing.Draw(g, Wheel, ActionShortcutHud.CreateSlices(Encounter, Character, Shortcuts), new Vector2(Pane.Width - WheelMargin - Radius, Pane.Height / 2f), Radius);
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
            return new ActionPanelOverworldEncounterAction(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
