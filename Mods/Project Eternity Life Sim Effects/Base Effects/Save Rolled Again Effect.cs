using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature whose save triggered the reaction rolls it again, whoever reacts, as cursed luck that has it keep the worse roll. Runs at the Save Result moment.
    public sealed class SaveRolledAgainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Rolled Again";

        private DefensiveSave.KeptRolls _KeptRoll = DefensiveSave.KeptRolls.New;

        public SaveRolledAgainEffect()
            : base(Name, false)
        {
        }

        public SaveRolledAgainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _KeptRoll = (DefensiveSave.KeptRolls)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_KeptRoll);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SaveContext.Save.RollAgain(_KeptRoll);
            return "Save rolled again";
        }

        protected override BaseEffect DoCopy()
        {
            SaveRolledAgainEffect NewEffect = new SaveRolledAgainEffect(Params);
            NewEffect._KeptRoll = _KeptRoll;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveRolledAgainEffect CopyEffect = (SaveRolledAgainEffect)Copy;
            _KeptRoll = CopyEffect._KeptRoll;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The roll the save keeps: the new one whatever it is, or the better or the worse of the two.")]
        [DefaultValue(DefensiveSave.KeptRolls.New)]
        public DefensiveSave.KeptRolls KeptRoll
        {
            get
            {
                return _KeptRoll;
            }

            set
            {
                _KeptRoll = value;
            }
        }

        #endregion
    }
}
