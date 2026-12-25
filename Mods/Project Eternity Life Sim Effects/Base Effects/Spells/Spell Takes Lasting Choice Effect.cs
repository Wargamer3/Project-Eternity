using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell takes the option a lasting spell of its user holds, as the type of damage of a stance, for its effects without a type of their own. Runs first at the Spell
    // Cast moment.
    public sealed class SpellTakesLastingChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Takes Lasting Choice";

        private string _SpellPath = "";
        private string _DefaultChoice = "Force";

        public SpellTakesLastingChoiceEffect()
            : base(Name, false)
        {
        }

        public SpellTakesLastingChoiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpellPath = BR.ReadString();
            _DefaultChoice = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpellPath);
            BW.Write(_DefaultChoice);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Choice = SpellCastContext.LastingSpell.SpellUser.ActiveSpells.GetHeldChoice(_SpellPath, _DefaultChoice);
            return "Takes the option of a lasting spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTakesLastingChoiceEffect NewEffect = new SpellTakesLastingChoiceEffect(Params);
            NewEffect._SpellPath = _SpellPath;
            NewEffect._DefaultChoice = _DefaultChoice;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTakesLastingChoiceEffect CopyEffect = (SpellTakesLastingChoiceEffect)Copy;
            _SpellPath = CopyEffect._SpellPath;
            _DefaultChoice = CopyEffect._DefaultChoice;
        }

        #region Properties

        [Category("Spell")]
        [Description("Path of the action or the spell that lasts on its user, under Life Sim/Spells, without the extension.")]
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

        [Category("Spell")]
        [Description("The option when that spell doesn't last or has none.")]
        [DefaultValue("Force")]
        public string DefaultChoice
        {
            get
            {
                return _DefaultChoice;
            }

            set
            {
                _DefaultChoice = value;
            }
        }

        #endregion
    }
}
