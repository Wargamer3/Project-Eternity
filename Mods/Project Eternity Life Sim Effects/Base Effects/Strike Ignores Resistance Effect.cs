using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The resistance of the target to a type of damage does not count against this Strike, the persistent damage it leaves included. Runs at the Before Strike Damage
    // moment.
    public sealed class StrikeIgnoresResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Resistance";

        private string _DamageType = "Fire";

        public StrikeIgnoresResistanceEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            if (_DamageType == "All")
            {
                Params.BattleContext.Roll.IgnoresResistance = true;
            }
            else
            {
                Params.BattleContext.Roll.ListIgnoredResistanceType.Add(_DamageType);
            }

            return "Ignores " + _DamageType + " resistance";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresResistanceEffect NewEffect = new StrikeIgnoresResistanceEffect(Params);
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoresResistanceEffect CopyEffect = (StrikeIgnoresResistanceEffect)Copy;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage whose resistance is ignored.")]
        [DefaultValue("Fire")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
