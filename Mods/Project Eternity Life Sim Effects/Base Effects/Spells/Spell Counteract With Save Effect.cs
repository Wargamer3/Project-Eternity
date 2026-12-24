using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attempts to counteract with the modifier of one of its user's saves instead of its spell attack modifier, as one that shrugs off a spell. Added at the Spell
    // Cast moment.
    public sealed class SpellCounteractWithSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract With Save";

        private string _SaveName = "Will";

        public SpellCounteractWithSaveEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractWithSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SaveName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SaveName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.AttackBonus = Params.BattleContext.Self.Combat.GetSaveModifier(_SaveName, 0);
            return _SaveName + " counteract check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractWithSaveEffect NewEffect = new SpellCounteractWithSaveEffect(Params);
            NewEffect._SaveName = _SaveName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCounteractWithSaveEffect CopyEffect = (SpellCounteractWithSaveEffect)Copy;
            _SaveName = CopyEffect._SaveName;
        }

        #region Properties

        [Category("Counteract")]
        [Description("The save whose modifier the check has: Fortitude, Reflex or Will.")]
        [DefaultValue("Will")]
        public string SaveName
        {
            get
            {
                return _SaveName;
            }
            set
            {
                _SaveName = value;
            }
        }

        #endregion
    }
}
