using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Teleports a few meters ahead or up, through walls and ceilings no thicker than PassableMeters, as a Jester does.
    public sealed class ArenaTeleportEffect : ActionEffect
    {
        public enum Directions { Forward, Up }

        private Directions _Direction;
        private float _DistanceMeters;
        private float _PassableMeters;

        public ArenaTeleportEffect()
            : this(Directions.Forward, 6f, 1.5f)
        {
        }

        private ArenaTeleportEffect(Directions Direction, float DistanceMeters, float PassableMeters)
            : base("Arena Teleport")
        {
            _Direction = Direction;
            _DistanceMeters = DistanceMeters;
            _PassableMeters = PassableMeters;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return !Params.Owner.Combat.Incapacitated;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Jester = Params.Owner;
            float Distance = _DistanceMeters * PracticeMath.UnitsPerMeter;
            Vector3 Destination = Jester.Position + new Vector3(0f, 0f, Distance);
            if (_Direction == Directions.Forward)
            {
                float Yaw = ThirdPersonRig.YawOf(Jester.RotationMatrix);
                Destination = Jester.Position + new Vector3(MathF.Sin(Yaw) * Distance, MathF.Cos(Yaw) * Distance, 0f);
            }

            Jester.Movement.TeleportThroughSolids(Destination, _PassableMeters / PracticeMath.FeetToMeters);
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Direction);
            BW.Write(_DistanceMeters);
            BW.Write(_PassableMeters);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ArenaTeleportEffect((Directions)BR.ReadByte(), BR.ReadSingle(), BR.ReadSingle());
        }

        #region Properties

        [Category("Teleport")]
        [Description("Where the character teleports: ahead of where it faces, or straight up through a ceiling.")]
        [DefaultValue(Directions.Forward)]
        public Directions Direction
        {
            get
            {
                return _Direction;
            }

            set
            {
                _Direction = value;
            }
        }

        [Category("Teleport")]
        [Description("How far the character teleports, in meters.")]
        [DefaultValue(6f)]
        public float DistanceMeters
        {
            get
            {
                return _DistanceMeters;
            }

            set
            {
                _DistanceMeters = value;
            }
        }

        [Category("Teleport")]
        [Description("The thickest wall or ceiling the character can pass, in meters.")]
        [DefaultValue(1.5f)]
        public float PassableMeters
        {
            get
            {
                return _PassableMeters;
            }

            set
            {
                _PassableMeters = value;
            }
        }

        #endregion
    }
}
