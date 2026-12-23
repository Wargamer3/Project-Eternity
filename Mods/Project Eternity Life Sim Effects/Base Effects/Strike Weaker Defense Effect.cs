using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon damage meets the weakest of the target's immunities and resistances to the types listed, as a bullet that both crushes and pierces. The damage keeps its
    // own type. Runs at the Before Strike Damage moment.
    public sealed class StrikeWeakerDefenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Weaker Defense";

        private string _DamageTypes = "";

        public StrikeWeakerDefenseEffect()
            : base(Name, false)
        {
        }

        public StrikeWeakerDefenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            foreach (string DefenseType in _DamageTypes.Split('|'))
            {
                if (DefenseType.Length > 0 && !Roll.ListDefenseType.Contains(DefenseType))
                {
                    Roll.ListDefenseType.Add(DefenseType);
                }
            }

            return "Weakest defense against " + _DamageTypes.Replace("|", ", ");
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWeakerDefenseEffect NewEffect = new StrikeWeakerDefenseEffect(Params);

            NewEffect._DamageTypes = _DamageTypes;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeWeakerDefenseEffect CopyEffect = (StrikeWeakerDefenseEffect)Copy;

            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage types, separated by |, whose immunity and resistance of the target can count instead of those of the weapon's type.")]
        [DefaultValue("")]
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

        #endregion
    }
}
