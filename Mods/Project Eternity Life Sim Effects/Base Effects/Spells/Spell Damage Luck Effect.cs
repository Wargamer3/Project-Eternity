using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, the damage dice it rolls are rolled twice, and the better roll kept, or the worse. Added at the Spell Cast moment.
    public sealed class SpellDamageLuckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Luck";

        private bool _KeepsWorse = false;

        public SpellDamageLuckEffect()
            : base(Name, false)
        {
        }

        public SpellDamageLuckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _KeepsWorse = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_KeepsWorse);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            SpellDamageLuck Luck = SpellDamageLuck.Better;
            if (_KeepsWorse)
            {
                Luck = SpellDamageLuck.Worse;
            }

            Params.SpellCastContext.LastingSpell.DamageLuck = Luck;
            return "Damage rolled twice";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageLuckEffect NewEffect = new SpellDamageLuckEffect(Params);
            NewEffect._KeepsWorse = _KeepsWorse;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageLuckEffect CopyEffect = (SpellDamageLuckEffect)Copy;
            _KeepsWorse = CopyEffect._KeepsWorse;
        }

        #region Properties

        [Category("Damage")]
        [Description("True for a misfortune: the lower roll is kept.")]
        [DefaultValue(false)]
        public bool KeepsWorse
        {
            get
            {
                return _KeepsWorse;
            }

            set
            {
                _KeepsWorse = value;
            }
        }

        #endregion
    }
}
