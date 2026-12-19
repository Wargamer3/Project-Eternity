using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A mine placed on the track. Its box, the unit cube scaled, rotated and moved like a collision box, is what ships touch, and its position is the blast's center.
    /// A proxy mine explodes when a ship, a projectile or, unless it ignores them, another mine comes within its proxy radius.
    /// Either type explodes once the ships touching it have done more damage than its limit, each touch adding the ship's speed times its mass.
    /// Distances and forces are in simulation units. The defaults are the original game's.
    /// </summary>
    public class TrackMine : Object3D
    {
        public enum MineTypes { Proxy, Impact }

        private const MineTypes DefaultMineType = MineTypes.Impact;
        private const float DefaultDamageLimit = 200f;
        private const float DefaultProxyRadius = 1000f;
        private const float DefaultMaxDamageToVehicles = 0.1f;
        private const bool DefaultIgnoreOtherMines = false;
        private const float DefaultMaxBlastForce = 500000f;
        private const float DefaultBlastTime = 0.35f;
        private const float DefaultFinalBlastRadius = 6000f;
        private const float DefaultBlastCurvePower = 2f;
        private const float DefaultOpacityCurvePower = 2f;

        private VertexPositionNormalTexture[] ArrayVertexBound;
        private MineTypes _MineType;
        private float _DamageLimit;
        private float _ProxyRadius;
        private float _MaxDamageToVehicles;
        private bool _IgnoreOtherMines;
        private float _MaxBlastForce;
        private float _BlastTime;
        private float _FinalBlastRadius;
        private float _BlastCurvePower;
        private float _OpacityCurvePower;

        public TrackMine(GraphicsDevice g, Matrix Projection)
            : base(g, Projection)
        {
            _MineType = DefaultMineType;
            _DamageLimit = DefaultDamageLimit;
            _ProxyRadius = DefaultProxyRadius;
            _MaxDamageToVehicles = DefaultMaxDamageToVehicles;
            _IgnoreOtherMines = DefaultIgnoreOtherMines;
            _MaxBlastForce = DefaultMaxBlastForce;
            _BlastTime = DefaultBlastTime;
            _FinalBlastRadius = DefaultFinalBlastRadius;
            _BlastCurvePower = DefaultBlastCurvePower;
            _OpacityCurvePower = DefaultOpacityCurvePower;

            InitDrawing();
        }

        public TrackMine(BinaryReader BR, GraphicsDevice g, Matrix Projection)
            : base(BR, g, Projection)
        {
            _MineType = (MineTypes)BR.ReadByte();
            _DamageLimit = BR.ReadSingle();
            _ProxyRadius = BR.ReadSingle();
            _MaxDamageToVehicles = BR.ReadSingle();
            _IgnoreOtherMines = BR.ReadBoolean();
            _MaxBlastForce = BR.ReadSingle();
            _BlastTime = BR.ReadSingle();
            _FinalBlastRadius = BR.ReadSingle();
            _BlastCurvePower = BR.ReadSingle();
            _OpacityCurvePower = BR.ReadSingle();

            InitDrawing();
        }

        private void InitDrawing()
        {
            ObjectEffect.AmbientLightColor = LinearColor.FromDisplay(new Vector3(0.7f, 0.1f, 0.1f));
            ObjectEffect.DirectionalLight0.Enabled = true;
            ObjectEffect.DirectionalLight0.DiffuseColor = Vector3.One;
            ObjectEffect.DirectionalLight0.Direction = Vector3.Normalize(Vector3.One);
            ObjectEffect.LightingEnabled = true;

            ArrayVertexBound = RacingMap.CreateCube();
        }

        public void SaveMine(BinaryWriter BW)
        {
            Save(BW);
            BW.Write((byte)_MineType);
            BW.Write(_DamageLimit);
            BW.Write(_ProxyRadius);
            BW.Write(_MaxDamageToVehicles);
            BW.Write(_IgnoreOtherMines);
            BW.Write(_MaxBlastForce);
            BW.Write(_BlastTime);
            BW.Write(_FinalBlastRadius);
            BW.Write(_BlastCurvePower);
            BW.Write(_OpacityCurvePower);
        }

        public override void Draw(CustomSpriteBatch g, Matrix View)
        {
            ObjectEffect.View = View;

            ObjectEffect.CurrentTechnique.Passes[0].Apply();
            g.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertexBound, 0, 12);
        }

        #region Properties

        [Category("Mine"),
        Description("Proxy: explodes when a ship, a projectile or another mine comes within the proxy radius, or when touched hard enough."
            + " Impact: explodes only when touched hard enough."),
        DefaultValue(DefaultMineType)]
        public MineTypes MineType
        {
            get
            {
                return _MineType;
            }
            set
            {
                _MineType = value;
            }
        }

        [Category("Mine"),
        Description("Damage the ships touching the mine must add up past for it to explode. Each touch adds the ship's speed, in world units per second, times its mass."),
        DefaultValue(DefaultDamageLimit)]
        public float DamageLimit
        {
            get
            {
                return _DamageLimit;
            }
            set
            {
                _DamageLimit = value;
            }
        }

        [Category("Mine"),
        Description("Distance, in simulation units, from the mine's center at which a ship's hull or a projectile sets off a proxy mine."),
        DefaultValue(DefaultProxyRadius)]
        public float ProxyRadius
        {
            get
            {
                return _ProxyRadius;
            }
            set
            {
                _ProxyRadius = value;
            }
        }

        [Category("Mine"),
        Description("Share of a ship's damage capacity the blast does to a ship at its center. It drops to none as the blast reaches its final radius."),
        DefaultValue(DefaultMaxDamageToVehicles)]
        public float MaxDamageToVehicles
        {
            get
            {
                return _MaxDamageToVehicles;
            }
            set
            {
                _MaxDamageToVehicles = value;
            }
        }

        [Category("Mine"),
        Description("Whether other mines within the proxy radius leave a proxy mine alone. Without it, two proxy mines closer than that set each other off when the race starts."),
        DefaultValue(DefaultIgnoreOtherMines)]
        public bool IgnoreOtherMines
        {
            get
            {
                return _IgnoreOtherMines;
            }
            set
            {
                _IgnoreOtherMines = value;
            }
        }

        [Category("Mine Blast"),
        Description("Force, in physics units, the blast pushes ships with when it starts. It fades with the blast's opacity."),
        DefaultValue(DefaultMaxBlastForce)]
        public float MaxBlastForce
        {
            get
            {
                return _MaxBlastForce;
            }
            set
            {
                _MaxBlastForce = value;
            }
        }

        [Category("Mine Blast"),
        Description("Seconds the blast lasts."),
        DefaultValue(DefaultBlastTime)]
        public float BlastTime
        {
            get
            {
                return _BlastTime;
            }
            set
            {
                _BlastTime = value;
            }
        }

        [Category("Mine Blast"),
        Description("Radius, in simulation units, the blast grows toward over the blast time."),
        DefaultValue(DefaultFinalBlastRadius)]
        public float FinalBlastRadius
        {
            get
            {
                return _FinalBlastRadius;
            }
            set
            {
                _FinalBlastRadius = value;
            }
        }

        [Category("Mine Blast"),
        Description("Power of the curve the blast radius grows along. Higher powers grow slowly at first and fast at the end."),
        DefaultValue(DefaultBlastCurvePower)]
        public float BlastCurvePower
        {
            get
            {
                return _BlastCurvePower;
            }
            set
            {
                _BlastCurvePower = value;
            }
        }

        [Category("Mine Blast"),
        Description("Power of the curve the blast's opacity, which also scales its force, fades along. It is applied once per whole power."),
        DefaultValue(DefaultOpacityCurvePower)]
        public float OpacityCurvePower
        {
            get
            {
                return _OpacityCurvePower;
            }
            set
            {
                _OpacityCurvePower = value;
            }
        }

        #endregion
    }
}
