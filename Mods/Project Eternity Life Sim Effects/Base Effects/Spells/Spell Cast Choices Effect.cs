using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Offers options for the cast, such as damage types. The spell user chooses one when it casts the spell, and effects without their own damage type use it.
    public sealed class SpellCastChoicesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Cast Choices";

        private string _Choices = "";

        public SpellCastChoicesEffect()
            : base(Name, false)
        {
        }

        public SpellCastChoicesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Choices = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Choices);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            foreach (string CastChoice in _Choices.Split(','))
            {
                string OfferedChoice = CastChoice.Trim();
                if (OfferedChoice.Length > 0 && !SpellCastContext.ListCastChoice.Contains(OfferedChoice))
                {
                    SpellCastContext.ListCastChoice.Add(OfferedChoice);
                }
            }

            return "Choices " + _Choices;
        }

        protected override BaseEffect DoCopy()
        {
            SpellCastChoicesEffect NewEffect = new SpellCastChoicesEffect(Params);
            NewEffect._Choices = _Choices;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCastChoicesEffect CopyEffect = (SpellCastChoicesEffect)Copy;
            _Choices = CopyEffect._Choices;
        }

        #region Properties

        [Category("Choices")]
        [Description("Options offered for the cast, separated by commas.")]
        [DefaultValue("")]
        public string Choices
        {
            get
            {
                return _Choices;
            }
            set
            {
                _Choices = value;
            }
        }

        #endregion
    }
}
