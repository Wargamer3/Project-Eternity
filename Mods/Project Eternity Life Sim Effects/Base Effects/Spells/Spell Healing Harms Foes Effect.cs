using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The healing of the spell also harms the foes of its user that have one of the traits, whatever it does to other creatures, as the castigation of the enemies of a faith.
    public sealed class SpellHealingHarmsFoesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Harms Foes";

        private string _TraitPaths = "";
        private string _DamageType = "Spirit";

        public SpellHealingHarmsFoesEffect()
            : base(Name, false)
        {
        }

        public SpellHealingHarmsFoesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.HealingHarm.HarmFoes(SpellCastContext.LastingSpell.SpellUser, _TraitPaths, _DamageType);
            return "Harms foes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingHarmsFoesEffect NewEffect = new SpellHealingHarmsFoesEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingHarmsFoesEffect CopyEffect = (SpellHealingHarmsFoesEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Healing")]
        [Description("Paths of the traits of the creatures it harms, relative to Life Sim/Traits, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Healing")]
        [Description("Type of the damage they take instead of the healing.")]
        [DefaultValue("Spirit")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }

            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
