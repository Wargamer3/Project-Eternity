using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // As the spell starts, it ends some of those its user cast that still last, as a shape that follows another. Added at the Spell Cast moment.
    public sealed class SpellTakesPlaceOfEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Takes Place Of";

        private string _SpellPaths = "";

        public SpellTakesPlaceOfEffect()
            : base(Name, false)
        {
        }

        public SpellTakesPlaceOfEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListReplacedSpellPath.AddRange(_SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Takes the place of other spells";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTakesPlaceOfEffect NewEffect = new SpellTakesPlaceOfEffect(Params);
            NewEffect._SpellPaths = _SpellPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTakesPlaceOfEffect CopyEffect = (SpellTakesPlaceOfEffect)Copy;
            _SpellPaths = CopyEffect._SpellPaths;
        }

        #region Properties

        [Category("Duration")]
        [Description("The paths of the spells and the actions it takes the place of under Life Sim/Spells, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
            }
        }

        #endregion
    }
}
