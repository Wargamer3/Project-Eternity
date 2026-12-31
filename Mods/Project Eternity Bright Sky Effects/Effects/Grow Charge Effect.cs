using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The magic charge held grows stronger, and says how strong. Goes with the Charge Held requirement.
    /// </summary>
    public sealed class GrowChargeEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Grow Charge";
        private const float MaximumRate = 10000f;
        private const int ShownMaximum = 9000;
        private const float DefaultPercent = 150f;

        private float _Percent;

        public GrowChargeEffect()
            : this(null)
        {
        }

        public GrowChargeEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _Percent = DefaultPercent;
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        protected override string DoExecuteEffect()
        {
            DungeonPlayer User = Params.GlobalContext.User;
            User.ChargeDamageRate = Math.Min(MaximumRate, User.ChargeDamageRate * _Percent / 100f);
            int Damage = (int)(Params.GlobalContext.Damage * User.ChargeDamageRate);
            User.FlashCharge();
            if (Damage > ShownMaximum)
            {
                Params.GlobalContext.Message = "Total damage is over " + ShownMaximum + "!";
            }
            else
            {
                Params.GlobalContext.Message = "Total damage " + Damage + ".";
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            GrowChargeEffect NewEffect = new GrowChargeEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrowChargeEffect CopiedEffect = (GrowChargeEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Charge"),
        Description("What the damage of the charge becomes each time, in percent: 150 for half as much again."),
        DefaultValue(DefaultPercent)]
        public float Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
