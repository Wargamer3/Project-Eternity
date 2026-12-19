using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's damage counts as made of the material against weaknesses, resistances and immunities, as moonlight that counts as silver.
    public sealed class SpellDamageMaterialEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Material";

        private string _Material = "";

        public SpellDamageMaterialEffect()
            : base(Name, false)
        {
        }

        public SpellDamageMaterialEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.ListDamageMaterial.Add(_Material);
            return "Damage counts as " + _Material;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageMaterialEffect NewEffect = new SpellDamageMaterialEffect(Params);
            NewEffect._Material = _Material;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageMaterialEffect CopyEffect = (SpellDamageMaterialEffect)Copy;
            _Material = CopyEffect._Material;
        }

        #region Properties

        [Category("Damage")]
        [Description("The material the damage counts as, as weaknesses and resistances name it, such as Silver or Cold Iron.")]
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
