using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The power goes away with another one when a weapon would have both. Goes with the Description requirement.
    /// </summary>
    public sealed class CancelOutEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Cancel Out";

        private string _OppositeName;

        public CancelOutEffect()
            : this(null)
        {
        }

        public CancelOutEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _OppositeName = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _OppositeName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_OppositeName);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.DescribedEffect.OppositeName = _OppositeName;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            CancelOutEffect NewEffect = new CancelOutEffect(Params);
            NewEffect._OppositeName = _OppositeName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            CancelOutEffect CopiedEffect = (CancelOutEffect)Copy;
            _OppositeName = CopiedEffect._OppositeName;
        }

        #region Properties

        [Category("Opposite"),
        Description("Name of the other power's file in Content/Bright Sky 2/Weapon Effects, without the extension."),
        DefaultValue("")]
        public string OppositeName
        {
            get
            {
                return _OppositeName;
            }
            set
            {
                _OppositeName = value;
            }
        }

        #endregion
    }
}
