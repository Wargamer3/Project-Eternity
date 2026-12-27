using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature that saves uses the modifier of the ally near it whose save is the best, when it is better than its own. Runs at the Before Save moment.
    public sealed class SaveReactionBorrowsModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Borrows Modifier";

        private int _DistanceFeet = 5;

        public SaveReactionBorrowsModifierEffect()
            : base(Name, false)
        {
        }

        public SaveReactionBorrowsModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DefensiveSave PreparedSave = Params.SaveContext.Save;
            Params.SaveContext.UsedReaction.Lender = SaveLender.GetBestAlly(Params.BattleContext.Fight, PreparedSave.Defender, PreparedSave.Save, _DistanceFeet);
            return "Borrows a save modifier";
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionBorrowsModifierEffect NewEffect = new SaveReactionBorrowsModifierEffect(Params);
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionBorrowsModifierEffect CopyEffect = (SaveReactionBorrowsModifierEffect)Copy;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How near the ally must be, in feet.")]
        [DefaultValue(5)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
