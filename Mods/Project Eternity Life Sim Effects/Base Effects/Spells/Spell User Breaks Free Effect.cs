using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures whose result fits no longer hold the user of the spell, as one that turns the grip of its foe against it. Runs at the Spell Cast moment.
    public sealed class SpellUserBreaksFreeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Breaks Free";

        private string _When = "Hit";

        public SpellUserBreaksFreeEffect()
            : base(Name, false)
        {
        }

        public SpellUserBreaksFreeEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellBreakFreeFollowUp(_When));
            return "Breaks free";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserBreaksFreeEffect NewEffect = new SpellUserBreaksFreeEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserBreaksFreeEffect CopyEffect = (SpellUserBreaksFreeEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Escape")]
        [Description("The degree of the check of the user, of its attack or of the save: Success, Critical, Hit for both, Failure, or several separated by |.")]
        [DefaultValue("Hit")]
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
