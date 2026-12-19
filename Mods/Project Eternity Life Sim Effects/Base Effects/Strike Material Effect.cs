using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike counts as made of the material against the defenses of its target.
    public sealed class StrikeMaterialEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Material";

        private string _Material = "";

        public StrikeMaterialEffect()
            : base(Name, false)
        {
        }

        public StrikeMaterialEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Material = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Material);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.AddStrikeMaterial(_Material);

            return "Material " + _Material;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeMaterialEffect NewEffect = new StrikeMaterialEffect(Params);

            NewEffect._Material = _Material;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeMaterialEffect CopyEffect = (StrikeMaterialEffect)Copy;

            _Material = CopyEffect._Material;
        }

        #region Properties

        [Category("Damage")]
        [Description("Material the Strike counts as when applying the defenses of its target.")]
        [DefaultValue("")]
        public string Material
        {
            get
            {
                return _Material;
            }
            set
            {
                _Material = value;
            }
        }

        #endregion
    }
}
