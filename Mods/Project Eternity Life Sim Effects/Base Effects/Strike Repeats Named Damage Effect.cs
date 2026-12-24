using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals once more the damage other effects add under a name, as that of a rage. Runs at the Before Strike Damage moment.
    public sealed class StrikeRepeatsNamedDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Repeats Named Damage";

        private string _DamageName = "Rage";

        public StrikeRepeatsNamedDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeRepeatsNamedDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.RepeatNamedDamage(_DamageName);
            return "Deals " + _DamageName + " damage again";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeRepeatsNamedDamageEffect NewEffect = new StrikeRepeatsNamedDamageEffect(Params);
            NewEffect._DamageName = _DamageName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeRepeatsNamedDamageEffect CopyEffect = (StrikeRepeatsNamedDamageEffect)Copy;
            _DamageName = CopyEffect._DamageName;
        }

        #region Properties

        [Category("Damage")]
        [Description("Name of the repeated damage, as the Strike Named Damage effects give it.")]
        [DefaultValue("Rage")]
        public string DamageName
        {
            get
            {
                return _DamageName;
            }
            set
            {
                _DamageName = value;
            }
        }

        #endregion
    }
}
