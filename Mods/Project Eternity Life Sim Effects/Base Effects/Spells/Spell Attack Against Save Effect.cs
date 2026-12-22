using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attack rolls against the DC of a save of its target instead of its AC, as a vine that crushes a creature against its Fortitude DC: 10 + the
    // modifier of that save, with nothing added for cover or a raised shield. Added at the Spell Cast moment of a spell attack.
    public sealed class SpellAttackAgainstSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Against Save DC";

        private string _AgainstSave = "Fortitude";

        public SpellAttackAgainstSaveEffect()
            : base(Name, false)
        {
        }

        public SpellAttackAgainstSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AgainstSave = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AgainstSave);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.AttackAgainstSave = _AgainstSave;

            return "Attack against a save DC";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackAgainstSaveEffect NewEffect = new SpellAttackAgainstSaveEffect(Params);

            NewEffect._AgainstSave = _AgainstSave;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackAgainstSaveEffect CopyEffect = (SpellAttackAgainstSaveEffect)Copy;

            _AgainstSave = CopyEffect._AgainstSave;
        }

        #region Properties

        [Category("Attack")]
        [Description("The save whose DC the attack rolls against: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string AgainstSave
        {
            get
            {
                return _AgainstSave;
            }
            set
            {
                _AgainstSave = value;
            }
        }

        #endregion
    }
}
