using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The damage of the hit changes. Goes with the Hit requirement.
    /// </summary>
    public sealed class ChangeDamageEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Change Damage";
        private const float DefaultPercent = 100f;

        private float _Percent;

        public ChangeDamageEffect()
            : this(null)
        {
        }

        public ChangeDamageEffect(DarkCloud2EffectParams Params)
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
            Params.GlobalContext.Damage *= _Percent / 100f;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeDamageEffect NewEffect = new ChangeDamageEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeDamageEffect CopiedEffect = (ChangeDamageEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Damage"),
        Description("What the damage becomes, in percent: 150 for half as much again."),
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
