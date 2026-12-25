using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell no longer holds a creature whose result matches, as one it slams down. Runs at the Spell Cast moment.
    public sealed class SpellLetsGoEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lets Go";

        private string _When = "Always";

        public SpellLetsGoEffect()
            : base(Name, false)
        {
        }

        public SpellLetsGoEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellReleaseFollowUp(_When));
            return "Lets go";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLetsGoEffect NewEffect = new SpellLetsGoEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLetsGoEffect CopyEffect = (SpellLetsGoEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Spell")]
        [Description("The results that let the creature go, separated by |, as Always, Hit or Failure.")]
        [DefaultValue("Always")]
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
