using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user goes on with another action, without spending anything, against each creature whose result matches, as a fright so deep the creature must save or die.
    // Added at the Spell Cast moment.
    public sealed class SpellActionOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Result";

        private string _When = "Critical";
        private string _ActionPath = "";

        public SpellActionOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnResultEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellResultActionFollowUp(_When, _ActionPath));
            Params.SpellCastContext.Outcome.GoesOnWithResult = true;
            return "Goes on with another action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnResultEffect NewEffect = new SpellActionOnResultEffect(Params);
            NewEffect._When = _When;
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnResultEffect CopyEffect = (SpellActionOnResultEffect)Copy;
            _When = CopyEffect._When;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree that calls for the action: Success, Critical, Hit for both, or several separated by |.")]
        [DefaultValue("Critical")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Action")]
        [Description("The path of the action under Life Sim/Spells.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }
            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
