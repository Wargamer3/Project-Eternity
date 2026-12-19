using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's controls, from the inputs the player has. R pushes the nose down and F pulls it up, swapped when the player's options reverse the pitch control.
    /// The player's game pad drives the ship too, by the control set of the options, as the original's PlayerInput bindings: the set's buttons thrust,
    /// brake, strafe, fire and reset the ship, and the left stick turns and pitches past its dead zone of 0.3, up pushing the nose down unless the
    /// pitch control is reversed.
    /// </summary>
    public class ActionPanelPlayerAction : ActionPanelRacing
    {
        private const float StickDeadZone = 0.3f;

        private readonly RaceResets Resets;
        private readonly RacingOptions Options;
        private readonly RacingPlayerInput Input;
        private readonly RacingControlSet ControlSet;

        public ActionPanelPlayerAction(Vehicule ActiveVehicule, RaceResets Resets, RacingOptions Options, RacingPlayerInput Input)
            : base("Player Action", ActiveVehicule, false)
        {
            this.Resets = Resets;
            this.Options = Options;
            this.Input = Input;
            ControlSet = new RacingControlSet(Options.ControlSetIndex);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Input.HasKeyboard)
            {
                UpdateKeyboard(gameTime);
            }

            if (Input.IsPadConnected())
            {
                UpdatePad(gameTime);
            }
        }

        private void UpdateKeyboard(GameTime gameTime)
        {
            if (KeyboardHelper.KeyHold(Keys.Down) && KeyboardHelper.KeyHold(Keys.Right))
            {
                ActiveVehicule.PrepareBoost(gameTime);
            }
            else if (KeyboardHelper.KeyHold(Keys.Down))
            {
                ActiveVehicule.Accelerate(gameTime);
            }
            else if (KeyboardHelper.KeyHold(Keys.Right))
            {
                ActiveVehicule.Decelerate(gameTime);
            }
            if (KeyboardHelper.KeyHold(Keys.A))
            {
                ActiveVehicule.Turn(gameTime, - 1);
            }
            if (KeyboardHelper.KeyHold(Keys.D))
            {
                ActiveVehicule.Turn(gameTime, 1);
            }
            if (KeyboardHelper.KeyHold(Keys.Q))
            {
                ActiveVehicule.Roll(gameTime, -1);
            }
            if (KeyboardHelper.KeyHold(Keys.E))
            {
                ActiveVehicule.Roll(gameTime, 1);
            }
            if (KeyboardHelper.KeyHold(Keys.R))
            {
                ActiveVehicule.Pitch(gameTime, GetNoseDownDirection());
            }
            if (KeyboardHelper.KeyHold(Keys.F))
            {
                ActiveVehicule.Pitch(gameTime, -GetNoseDownDirection());
            }
            if (KeyboardHelper.KeyPressed(Keys.W))
            {
                ActiveVehicule.StartFire(false);
            }
            else if (KeyboardHelper.KeyPressed(Keys.S))
            {
                ActiveVehicule.StartFire(true);
            }
            if (KeyboardHelper.KeyReleased(Keys.W) || KeyboardHelper.KeyReleased(Keys.S))
            {
                ActiveVehicule.StopFire();
            }
            if (KeyboardHelper.KeyPressed(Keys.Y))
            {
                Resets.ResetShip(ActiveVehicule);
            }
        }

        private void UpdatePad(GameTime gameTime)
        {
            bool IsThrustHeld = Input.Pad.IsButtonDown(ControlSet.GetButton("Thrust"));
            bool IsBrakeHeld = Input.Pad.IsButtonDown(ControlSet.GetButton("Brake"));
            if (IsThrustHeld && IsBrakeHeld)
            {
                ActiveVehicule.PrepareBoost(gameTime);
            }
            else if (IsThrustHeld)
            {
                ActiveVehicule.Accelerate(gameTime);
            }
            else if (IsBrakeHeld)
            {
                ActiveVehicule.Decelerate(gameTime);
            }

            if (Input.Pad.IsButtonDown(ControlSet.GetButton("StrafeLeft")))
            {
                ActiveVehicule.Roll(gameTime, -1);
            }
            if (Input.Pad.IsButtonDown(ControlSet.GetButton("StrafeRight")))
            {
                ActiveVehicule.Roll(gameTime, 1);
            }

            Vector2 LeftStick = Input.Pad.LeftStickPosition();
            if (Math.Abs(LeftStick.X) >= StickDeadZone)
            {
                ActiveVehicule.Turn(gameTime, LeftStick.X);
            }
            if (Math.Abs(LeftStick.Y) >= StickDeadZone)
            {
                ActiveVehicule.Pitch(gameTime, LeftStick.Y * GetNoseDownDirection());
            }

            Buttons FireButton = ControlSet.GetButton("Fire");
            Buttons AltFireButton = ControlSet.GetButton("AltFire");
            if (Input.Pad.IsButtonPressed(FireButton))
            {
                ActiveVehicule.StartFire(false);
            }
            else if (Input.Pad.IsButtonPressed(AltFireButton))
            {
                ActiveVehicule.StartFire(true);
            }
            if (Input.Pad.IsButtonReleased(FireButton) || Input.Pad.IsButtonReleased(AltFireButton))
            {
                ActiveVehicule.StopFire();
            }
            if (Input.Pad.IsButtonPressed(ControlSet.GetButton("ResetShip")))
            {
                Resets.ResetShip(ActiveVehicule);
            }
        }

        private int GetNoseDownDirection()
        {
            if (Options.IsPitchReversed)
            {
                return -1;
            }

            return 1;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            throw new NotImplementedException();
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
