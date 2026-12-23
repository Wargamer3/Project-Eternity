using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects have a feat while it lasts, as the Reactive Strike of a warrior. Added at the Spell Cast moment.
    public sealed class SpellGrantsFeatEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Grants Feat";

        private string _FeatPath = "";

        public SpellGrantsFeatEffect()
            : base(Name, false)
        {
        }

        public SpellGrantsFeatEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListGrantedFeat.Add(new Feat(_FeatPath));
            return "Feat granted";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGrantsFeatEffect NewEffect = new SpellGrantsFeatEffect(Params);
            NewEffect._FeatPath = _FeatPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGrantsFeatEffect CopyEffect = (SpellGrantsFeatEffect)Copy;
            _FeatPath = CopyEffect._FeatPath;
        }

        #region Properties

        [Category("Feat")]
        [Description("The path of the feat asset.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }
            set
            {
                _FeatPath = value;
            }
        }

        #endregion
    }
}
