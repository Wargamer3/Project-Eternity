using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike ignores a part of the resistance of the target to some types of damage. Runs at the Before Strike Damage moment.
    public sealed class StrikeLowersResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Lowers Resistance";

        private string _DamageTypes = "Bludgeoning|Piercing|Slashing";
        private int _Amount = 10;

        public StrikeLowersResistanceEffect()
            : base(Name, false)
        {
        }

        public StrikeLowersResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (string DamageType in _DamageTypes.Split('|'))
            {
                Params.BattleContext.Roll.LowerResistance(DamageType, _Amount);
            }

            return "Ignores " + _Amount + " resistance";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeLowersResistanceEffect NewEffect = new StrikeLowersResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeLowersResistanceEffect CopyEffect = (StrikeLowersResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Damage")]
        [Description("Types of the damage whose resistance is lowered, separated by |.")]
        [DefaultValue("Bludgeoning|Piercing|Slashing")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Damage")]
        [Description("How much of the resistance is ignored.")]
        [DefaultValue(10)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
