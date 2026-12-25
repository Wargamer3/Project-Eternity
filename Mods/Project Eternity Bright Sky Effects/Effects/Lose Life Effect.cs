using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The user pays some life, while more than one point is left.
    /// </summary>
    public sealed class LoseLifeEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Lose Life";
        private const float DefaultPercent = 1f;

        private float _Percent;

        public LoseLifeEffect()
            : this(null)
        {
        }

        public LoseLifeEffect(DarkCloud2EffectParams Params)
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
            ActionCharacter User = Params.GlobalContext.User;
            if (User.HP > 1)
            {
                User.AddHP(-_Percent / 100f * User.MaximumHP);
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            LoseLifeEffect NewEffect = new LoseLifeEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            LoseLifeEffect CopiedEffect = (LoseLifeEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Life"),
        Description("The life lost, in percent of the highest life."),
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
