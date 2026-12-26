using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character regains more Hit Points from sleep.
    public sealed class PassiveRestHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Rest Hit Points";

        private int _Multiplier = 2;

        public PassiveRestHitPointsEffect()
            : base(Name, false)
        {
        }

        public PassiveRestHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Multiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Multiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterHealthRecovery HealthRecovery = Params.BattleContext.Self.HealthRecovery;
            HealthRecovery.SleepMultiplier = Math.Max(HealthRecovery.SleepMultiplier, _Multiplier);
            return "Rest gives " + _Multiplier + " times the Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRestHitPointsEffect NewEffect = new PassiveRestHitPointsEffect(Params);
            NewEffect._Multiplier = _Multiplier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRestHitPointsEffect CopyEffect = (PassiveRestHitPointsEffect)Copy;
            _Multiplier = CopyEffect._Multiplier;
        }

        #region Properties

        [Category("Rest")]
        [Description("How many times the usual Hit Points the character regains while it sleeps.")]
        [DefaultValue(2)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }

            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
