using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the user of the spell a status bonus, or a status penalty when negative, to saves against effects with a trait, for its duration.
    public sealed class SpellSaveModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Save Modifier";

        private string _TraitPath = "";
        private int _Modifier = 0;

        public SpellSaveModifierEffect()
            : base(Name, false)
        {
        }

        public SpellSaveModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _Modifier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_Modifier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.ListSaveModifier.Add(new ActiveSpellSaveModifier(_TraitPath, _Modifier));
            return "Save modifier " + _Modifier + " against " + _TraitPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSaveModifierEffect NewEffect = new SpellSaveModifierEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            NewEffect._Modifier = _Modifier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSaveModifierEffect CopyEffect = (SpellSaveModifierEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
            _Modifier = CopyEffect._Modifier;
        }

        #region Properties

        [Category("Save")]
        [Description("Path of the trait under Life Sim/Traits, without the extension.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }
            set
            {
                _TraitPath = value;
            }
        }

        [Category("Save")]
        [Description("Status bonus to the saves, or status penalty when negative. A penalty wins over the bonuses of the other traits of the effect.")]
        [DefaultValue(0)]
        public int Modifier
        {
            get
            {
                return _Modifier;
            }
            set
            {
                _Modifier = value;
            }
        }

        #endregion
    }
}
