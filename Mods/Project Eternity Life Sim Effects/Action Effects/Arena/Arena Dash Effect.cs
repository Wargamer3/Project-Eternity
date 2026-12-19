using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Dashes straight ahead, on the ground or in the air, as a Magical Girl does.
    public sealed class ArenaDashEffect : ActionEffect
    {
        private float _MetersPerSecond;
        private float _Seconds;

        public ArenaDashEffect()
            : this(18f, 0.25f)
        {
        }

        private ArenaDashEffect(float MetersPerSecond, float Seconds)
            : base("Arena Dash")
        {
            _MetersPerSecond = MetersPerSecond;
            _Seconds = Seconds;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Dasher = Params.Owner;
            return !Dasher.Combat.Incapacitated && !Dasher.Movement.Dash.Active;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Dasher = Params.Owner;
            float Yaw = ThirdPersonRig.YawOf(Dasher.RotationMatrix);
            Vector2 Forward = new Vector2(MathF.Sin(Yaw), MathF.Cos(Yaw));
            Dasher.Movement.Dash.Begin(Forward, _MetersPerSecond * PracticeMath.UnitsPerMeter, _Seconds);
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_MetersPerSecond);
            BW.Write(_Seconds);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ArenaDashEffect(BR.ReadSingle(), BR.ReadSingle());
        }

        #region Properties

        [Category("Dash")]
        [Description("Speed of the dash, in meters per second.")]
        [DefaultValue(18f)]
        public float MetersPerSecond
        {
            get
            {
                return _MetersPerSecond;
            }

            set
            {
                _MetersPerSecond = value;
            }
        }

        [Category("Dash")]
        [Description("How long the dash lasts, in seconds.")]
        [DefaultValue(0.25f)]
        public float Seconds
        {
            get
            {
                return _Seconds;
            }

            set
            {
                _Seconds = value;
            }
        }

        #endregion
    }
}
