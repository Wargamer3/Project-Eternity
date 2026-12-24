using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The unarmed attacks another spell or action gives the creature get a trait for as long as they last, as the jaws of a rage that learn to sweep. Added at the Spell Cast
    // moment.
    public sealed class SpellGivenAttackTraitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Given Attack Trait";

        private string _SpellPath = "";
        private string _TraitPath = "";

        public SpellGivenAttackTraitEffect()
            : base(Name, false)
        {
        }

        public SpellGivenAttackTraitEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _TraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_TraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.AttackTraitSpellPath = _SpellPath;
            LastingSpell.AttackTraitPath = _TraitPath;
            return "Gives a trait to an attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivenAttackTraitEffect NewEffect = new SpellGivenAttackTraitEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._TraitPath = _TraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivenAttackTraitEffect CopyEffect = (SpellGivenAttackTraitEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _TraitPath = CopyEffect._TraitPath;
        }

        #region Properties

        [Category("Attack")]
        [Description("Path of the spell or action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string SpellPath
        {
            get
            {
                return _SpellPath;
            }
            set
            {
                _SpellPath = value;
            }
        }

        [Category("Attack")]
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

        #endregion
    }
}
