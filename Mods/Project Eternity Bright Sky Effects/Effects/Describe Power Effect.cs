using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the menus say of the weapon, in place of its own description. Goes with the Description requirement.
    /// </summary>
    public sealed class DescribePowerEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Describe Power";
        private const string DefaultText = "";

        private string _Text;

        public DescribePowerEffect()
            : this(null)
        {
        }

        public DescribePowerEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _Text = DefaultText;
        }

        protected override void Load(BinaryReader BR)
        {
            _Text = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Text);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.Message = _Text;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            DescribePowerEffect NewEffect = new DescribePowerEffect(Params);
            NewEffect._Text = _Text;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DescribePowerEffect CopiedEffect = (DescribePowerEffect)Copy;
            _Text = CopiedEffect._Text;
        }

        #region Properties

        [Category("Text"),
        Description("Three short lines at most."),
        DefaultValue(DefaultText)]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = value;
            }
        }

        #endregion
    }
}
