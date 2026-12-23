using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    public abstract class Vehicule : Object3D
    {
        public Vector3 Speed;
        public ShipSimulation Simulation;
        /// <summary>
        /// Where the ship goes if it holds its controls, made by the ship world each tick.
        /// </summary>
        public ShipBasePrediction BasePrediction;
        /// <summary>
        /// The weapon in the ship's only weapon slot, none until a depot gives one.
        /// </summary>
        public RacingWeapon Weapon;
        /// <summary>
        /// A vampire hunts the other ships with its vampire cable; a ship its spear holds long enough becomes one.
        /// </summary>
        public bool IsVampire;
        /// <summary>
        /// Set for the race's vampire from the start, as opposed to a ship converted during the race.
        /// </summary>
        public bool IsVampireBot;
        /// <summary>
        /// Inside a smoke screen, set each update by the race's smoke screens. A bot in the smoke takes no combat actions.
        /// </summary>
        public bool IsInSmoke;
        /// <summary>
        /// A hidden ship is not drawn, the ghost that fades away near the player's ship.
        /// </summary>
        public bool IsHidden;
        public readonly VampireDrain Drain;
        /// <summary>
        /// How built the ship looks, from 0 to 1: a reset takes it apart, then builds it again.
        /// </summary>
        public float BuildProgress = 1f;
        /// <summary>
        /// The particle systems the ship plays, as its vehicle names them.
        /// </summary>
        public ShipEffectSettings EffectSettings;
        /// <summary>
        /// The sounds the ship plays, from its vehicle.
        /// </summary>
        public ShipSoundSettings SoundSettings;
        public ShipImpactSettings ImpactSettings;
        /// <summary>
        /// Set as a blast or an EMP hits the ship, until its effects update plays the hit.
        /// </summary>
        protected bool HasNewWeaponHit;
        protected bool HasNewEMPHit;
        /// <summary>
        /// The splashes and ripples the water volumes started for the ship, until its effects update plays them.
        /// </summary>
        protected readonly List<ShipWaterSplash> ListNewWaterSplash;

        public ActionPanelHolder ListActionMenuChoice;

        public Vehicule()
            : base()
        {
            ListActionMenuChoice = new ActionPanelHolder();
            Drain = new VampireDrain();
            ListNewWaterSplash = new List<ShipWaterSplash>();
        }

        public Vehicule(GraphicsDevice g, Matrix Projection)
            : base(g, Projection)
        {
            ListActionMenuChoice = new ActionPanelHolder();
            Drain = new VampireDrain();
            ListNewWaterSplash = new List<ShipWaterSplash>();
        }

        public abstract void Load(ContentManager Content, GraphicsDevice g);

        /// <summary>
        /// Draws the ship seen through a view's camera, whose projection follows the view's shape.
        /// </summary>
        public abstract void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection);

        /// <summary>
        /// Draws the ship's opaque hull into the scene depth the drawer has bound.
        /// </summary>
        public abstract void DrawSceneDepth(ShipSceneDepthDrawer DepthDrawer);

        /// <summary>
        /// Lights the ship by the level's lights where it is, in linear colours.
        /// </summary>
        public abstract void SetLight(ModelLight ShipLight);

        /// <summary>
        /// The ship's paint reflects the cube of the map it races on; null keeps the paint's own.
        /// </summary>
        public abstract void SetLevelEnvironment(TextureCube MapEnvironment);

        /// <summary>
        /// Frees what the ship loaded itself and the content manager does not own, as the race unloads.
        /// </summary>
        public abstract void Unload();

        /// <summary>
        /// Plays and moves the ship's particle effects at its pose after the world's step.
        /// </summary>
        public abstract void UpdateEffects(RaceEffects Effects, float DeltaTime);

        /// <summary>
        /// Where the socket of the ship's parts is, in simulation units, or the ship's origin when its parts have no such socket.
        /// </summary>
        public abstract Vector3 GetSocketSimulationLocation(string SocketName);

        /// <summary>
        /// A cannon ball, air blast or mine blast first pushes the ship: its next effects update plays the weapon hit.
        /// </summary>
        public void ShowWeaponHit()
        {
            HasNewWeaponHit = true;
        }

        /// <summary>
        /// An EMP hits the ship: its next effects update plays the EMP hit.
        /// </summary>
        public void ShowEMPHit()
        {
            HasNewEMPHit = true;
        }

        /// <summary>
        /// A water volume splashes as the ship drops into it or leaves it, or ripples as its center enters it: its next effects update plays it.
        /// </summary>
        public void ShowWaterSplash(ShipWaterSplash NewSplash)
        {
            ListNewWaterSplash.Add(NewSplash);
        }

        public void Update(GameTime gameTime)
        {
            Simulation.Input.Clear();
            ListActionMenuChoice.Last().Update(gameTime);

            DoUpdate(gameTime);
        }

        protected abstract void DoUpdate(GameTime gameTime);

        /// <summary>
        /// Thrust. Released after PrepareBoost, it spends the charged brake boost.
        /// </summary>
        public void Accelerate(GameTime gameTime)
        {
            Simulation.Input.ThrustAmount = 1f;
        }

        /// <summary>
        /// Brake, then reverse once slow.
        /// </summary>
        public void Decelerate(GameTime gameTime)
        {
            Simulation.Input.BrakeAmount = 1f;
        }

        /// <summary>
        /// Thrust and brake together: brakes while charging the brake boost. Charging too long stalls the engine.
        /// </summary>
        public void PrepareBoost(GameTime gameTime)
        {
            Simulation.Input.ThrustAmount = 1f;
            Simulation.Input.BrakeAmount = 1f;
        }

        /// <summary>
        /// -1 for left, 1 for right on screen. The chase camera shows the simulation's right on the left, so the sign flips.
        /// </summary>
        public void Turn(GameTime gameTime, float RotationSpeed)
        {
            Simulation.Input.TurnAmount = Math.Clamp(Simulation.Input.TurnAmount - RotationSpeed, -1f, 1f);
        }

        /// <summary>
        /// -1 for left, 1 for right on screen, flipped like the turn. Rolling also slides the ship sideways.
        /// </summary>
        public void Roll(GameTime gameTime, float RollSpeed)
        {
            Simulation.Input.RollAmount = Math.Clamp(Simulation.Input.RollAmount - RollSpeed, -1f, 1f);
        }

        /// <summary>
        /// 1 pushes the nose down, -1 pulls it up.
        /// </summary>
        public void Pitch(GameTime gameTime, float PitchSpeed)
        {
            Simulation.Input.PitchAmount = Math.Clamp(Simulation.Input.PitchAmount + PitchSpeed, -1f, 1f);
        }

        /// <summary>
        /// Fires the weapon from the front, or from the back for the alternate fire.
        /// </summary>
        /// <summary>
        /// A tumbling, EMPed or stalled ship cannot fire.
        /// </summary>
        public void StartFire(bool IsAltFire)
        {
            if (Weapon != null && !Simulation.IsTumbling() && !Simulation.IsBeingReset)
            {
                Weapon.StartFire(IsAltFire);
            }
        }

        public void StopFire()
        {
            if (Weapon != null)
            {
                Weapon.StopFire();
            }
        }

        /// <summary>
        /// A vampire takes no projectile and magnets do not pull it, nor does a ship whose simulation refuses projectiles.
        /// </summary>
        public bool CanAttachProjectile()
        {
            return !IsVampire && Simulation.CanAttachProjectile();
        }

        /// <summary>
        /// A weapon does its share of the ship's damage capacity and its owner becomes the ship's killer.
        /// A vampire and a ship behind its barrier take no weapon damage.
        /// </summary>
        public void TakeWeaponDamage(float DamageShare, Vehicule AttackerShip)
        {
            if (IsVampire || Simulation.HasActiveBarrier)
            {
                return;
            }

            Simulation.Damage.AddWeaponDamage(DamageShare, AttackerShip);
        }

        /// <summary>
        /// Get an Angle between self and an object. The method assume the target is in front.
        /// </summary>
        /// <param name="Target">Target Vehicule</param>
        /// <returns>Returns value between -1 and 1</returns>
        public float GetAngleBetweenTarget(Vehicule Target)
        {
            Vector3 PositionAngle = Vector3.Normalize(Target.Position - Position);
            if (Vector3.Dot(Right, PositionAngle) > 0)
            {
                return -(float)Math.Acos(Vector3.Dot(Target.Forward, PositionAngle));
            }

            return (float)Math.Acos(Vector3.Dot(Target.Forward, PositionAngle));
        }

        protected void TeleportRelative(Vector3 Movement)
        {
            Position += Movement;
        }
    }
}
