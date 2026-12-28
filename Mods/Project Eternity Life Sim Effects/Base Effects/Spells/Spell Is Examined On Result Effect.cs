using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature whose save against the spell gave one of the results examines the illusion at once, as if it had looked closely at it (Spell Can Be Disbelieved). Added at
    // a moment of the spell with a save.
    public sealed class SpellIsExaminedOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Is Examined On Result";

        private string _When = "Critical";

        public SpellIsExaminedOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellIsExaminedOnResultEffect(LifeSimCharacterParams Params)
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
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellExaminationFollowUp(_When));
            return "Examined on " + _When;
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellIsExaminedOnResultEffect NewEffect = new SpellIsExaminedOnResultEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellIsExaminedOnResultEffect CopyEffect = (SpellIsExaminedOnResultEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The results of the save, separated by |, as Critical.")]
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

        #endregion
    }
}
