using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fewer HP and the less water the one who holds the weapon has, the harder it strikes. Goes with the Attack requirement.
    /// </summary>
    public sealed class StrengthInNeedEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Strength In Need";
        private const float DefaultLifePercent = 100f;
        private const float DefaultWaterPercent = 50f;

        private float _LifePercent;
        private float _WaterPercent;

        public StrengthInNeedEffect()
            : this(null)
        {
        }

        public StrengthInNeedEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _LifePercent = DefaultLifePercent;
            _WaterPercent = DefaultWaterPercent;
        }

        protected override void Load(BinaryReader BR)
        {
            _LifePercent = BR.ReadSingle();
            _WaterPercent = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LifePercent);
            BW.Write(_WaterPercent);
        }

        protected override string DoExecuteEffect()
        {
            DungeonPlayer User = Params.GlobalContext.User;
            float LostLife = 1f - User.HP / (float)Math.Max(1, User.MaximumHP);
            float LostWater = 0f;
            if (User.MaximumWater > 0f)
            {
                LostWater = 1f - User.Water / User.MaximumWater;
            }

            Params.GlobalContext.Damage *= 1f + (LostLife * _LifePercent + LostWater * _WaterPercent) / 100f;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            StrengthInNeedEffect NewEffect = new StrengthInNeedEffect(Params);
            NewEffect._LifePercent = _LifePercent;
            NewEffect._WaterPercent = _WaterPercent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrengthInNeedEffect CopiedEffect = (StrengthInNeedEffect)Copy;
            _LifePercent = CopiedEffect._LifePercent;
            _WaterPercent = CopiedEffect._WaterPercent;
        }

        #region Properties

        [Category("Strength"),
        Description("How much more damage with no HP left, in percent."),
        DefaultValue(DefaultLifePercent)]
        public float LifePercent
        {
            get
            {
                return _LifePercent;
            }
            set
            {
                _LifePercent = value;
            }
        }

        [Category("Strength"),
        Description("How much more damage with no water left, in percent."),
        DefaultValue(DefaultWaterPercent)]
        public float WaterPercent
        {
            get
            {
                return _WaterPercent;
            }
            set
            {
                _WaterPercent = value;
            }
        }

        #endregion
    }
}
