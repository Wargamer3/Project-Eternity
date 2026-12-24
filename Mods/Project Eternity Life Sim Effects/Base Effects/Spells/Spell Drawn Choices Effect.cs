using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the options is drawn at random as the cast takes effect, as the fish a spell catches or the number of a lucky number. The activations that ask for the drawn
    // option then act as if the spell user had chosen it. Runs at the Spell Cast moment.
    public sealed class SpellDrawnChoicesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Drawn Choices";

        private string _Choices = "";

        public SpellDrawnChoicesEffect()
            : base(Name, false)
        {
        }

        public SpellDrawnChoicesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListDrawnChoice.AddRange(_Choices.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            return "Drawn option";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDrawnChoicesEffect NewEffect = new SpellDrawnChoicesEffect(Params);
            NewEffect._Choices = _Choices;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDrawnChoicesEffect CopyEffect = (SpellDrawnChoicesEffect)Copy;
            _Choices = CopyEffect._Choices;
        }

        #region Properties

        [Category("Spell")]
        [Description("Options one of which is drawn, separated by commas.")]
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
