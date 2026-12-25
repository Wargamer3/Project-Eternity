using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The user gets some life back.
    /// </summary>
    public sealed class RecoverLifeEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Recover Life";
        private const float DefaultPoints = 1f;

        private float _Points;

        public RecoverLifeEffect()
            : this(null)
        {
        }

        public RecoverLifeEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _Points = DefaultPoints;
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.User.AddHP(_Points);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            RecoverLifeEffect NewEffect = new RecoverLifeEffect(Params);
            NewEffect._Points = _Points;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RecoverLifeEffect CopiedEffect = (RecoverLifeEffect)Copy;
            _Points = CopiedEffect._Points;
        }

        #region Properties

        [Category("Life"),
        Description("The points of life."),
        DefaultValue(DefaultPoints)]
        public float Points
        {
            get
            {
                return _Points;
            }
            set
            {
                _Points = value;
            }
        }

        #endregion
    }
}
