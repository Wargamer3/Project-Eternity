using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell only counts while this is the option its user last cast or Sustained the spell with, as ground that impedes only when asked to.
    // Added after the Spell Zone effect.
    public sealed class SpellZoneWhileChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone While Choice";

        private string _Choice = "";

        public SpellZoneWhileChoiceEffect()
            : base(Name, false)
        {
        }

        public SpellZoneWhileChoiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Choice = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Choice);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].WhileChoice = _Choice;
            }

            return "Zone while an option";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneWhileChoiceEffect NewEffect = new SpellZoneWhileChoiceEffect(Params);

            NewEffect._Choice = _Choice;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneWhileChoiceEffect CopyEffect = (SpellZoneWhileChoiceEffect)Copy;

            _Choice = CopyEffect._Choice;
        }

        #region Properties

        [Category("Zone")]
        [Description("The option of the spell.")]
        [DefaultValue("")]
        public string Choice
        {
            get
            {
                return _Choice;
            }
            set
            {
                _Choice = value;
            }
        }

        #endregion
    }
}
