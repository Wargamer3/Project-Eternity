using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature has a weaker grip on its weapon on the degree of its result, as after a Disarm that succeeds: a -2 circumstance penalty to attack with it, and to defend
    // it against a Disarm.
    public sealed class SpellLoosensGripEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Loosens Grip";

        private string _When = "Success";

        public SpellLoosensGripEffect()
            : base(Name, false)
        {
        }

        public SpellLoosensGripEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.LoosensGripWhen = _When;
            return "Loosens its grip";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLoosensGripEffect NewEffect = new SpellLoosensGripEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLoosensGripEffect CopyEffect = (SpellLoosensGripEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Spell")]
        [Description("The result it takes, as that of a condition.")]
        [DefaultValue("Success")]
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

        #endregion
    }
}
