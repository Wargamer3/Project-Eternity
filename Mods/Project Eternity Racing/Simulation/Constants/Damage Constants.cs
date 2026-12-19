using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The damage a ship takes before it explodes, from hard impacts and weapons.
    /// The ship's damage scale is 0.2 x Strength x Mass / 52.3. It multiplies the allowable damage into the ship's capacity
    /// and the remaining damage thresholds of the medium and high damage states.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class DamageConstants
    {
        private float _AllowableDamage = 4f;
        private float _Strength = 7.5f;
        private float _CollisionForceMin = 250000f;
        private float _CollisionForceMax = 1500000f;
        private float _RemainingDamageMedium = 2.5f;
        private float _RemainingDamageHigh = 0.8f;
        private float _RemainingDamageSplode = 0f;
        private float _ForceScaling = 1f;

        public DamageConstants()
        {
        }

        public DamageConstants(BinaryReader BR)
        {
            _AllowableDamage = BR.ReadSingle();
            _Strength = BR.ReadSingle();
            _CollisionForceMin = BR.ReadSingle();
            _CollisionForceMax = BR.ReadSingle();
            _RemainingDamageMedium = BR.ReadSingle();
            _RemainingDamageHigh = BR.ReadSingle();
            _RemainingDamageSplode = BR.ReadSingle();
            _ForceScaling = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_AllowableDamage);
            BW.Write(_Strength);
            BW.Write(_CollisionForceMin);
            BW.Write(_CollisionForceMax);
            BW.Write(_RemainingDamageMedium);
            BW.Write(_RemainingDamageHigh);
            BW.Write(_RemainingDamageSplode);
            BW.Write(_ForceScaling);
        }

        #region Properties

        [Category("Damage"),
        Description("Damage the ship's parts allow together, before the damage scale."),
        DefaultValue(4f)]
        public float AllowableDamage
        {
            get
            {
                return _AllowableDamage;
            }
            set
            {
                _AllowableDamage = value;
            }
        }

        [Category("Damage"),
        Description("Sturdiness of the hull. The damage scale grows with it."),
        DefaultValue(7.5f)]
        public float Strength
        {
            get
            {
                return _Strength;
            }
            set
            {
                _Strength = value;
            }
        }

        [Category("Damage"),
        Description("Impact impulse at or below which an impact does no damage."),
        DefaultValue(250000f)]
        public float CollisionForceMin
        {
            get
            {
                return _CollisionForceMin;
            }
            set
            {
                _CollisionForceMin = value;
            }
        }

        [Category("Damage"),
        Description("Impact impulse that does 1 damage, the most a single impact does."),
        DefaultValue(1500000f)]
        public float CollisionForceMax
        {
            get
            {
                return _CollisionForceMax;
            }
            set
            {
                _CollisionForceMax = value;
            }
        }

        [Category("Damage"),
        Description("Remaining damage, before the damage scale, below which the ship is medium damaged."),
        DefaultValue(2.5f)]
        public float RemainingDamageMedium
        {
            get
            {
                return _RemainingDamageMedium;
            }
            set
            {
                _RemainingDamageMedium = value;
            }
        }

        [Category("Damage"),
        Description("Remaining damage, before the damage scale, below which the ship is high damaged."),
        DefaultValue(0.8f)]
        public float RemainingDamageHigh
        {
            get
            {
                return _RemainingDamageHigh;
            }
            set
            {
                _RemainingDamageHigh = value;
            }
        }

        [Category("Damage"),
        Description("Remaining damage below which the ship explodes. The damage scale does not apply to it."),
        DefaultValue(0f)]
        public float RemainingDamageSplode
        {
            get
            {
                return _RemainingDamageSplode;
            }
            set
            {
                _RemainingDamageSplode = value;
            }
        }

        [Category("Damage"),
        Description("Multiplies the damage of every impact and weapon hit."),
        DefaultValue(1f)]
        public float ForceScaling
        {
            get
            {
                return _ForceScaling;
            }
            set
            {
                _ForceScaling = value;
            }
        }

        #endregion
    }
}
