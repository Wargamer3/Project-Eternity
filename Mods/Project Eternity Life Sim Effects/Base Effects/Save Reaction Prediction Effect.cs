using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction spell predicts the result of the save of the creatures it reaches (SaveReaction): the save gains the amount as a status bonus when success is
    // predicted, or takes it as a status penalty otherwise. Once the result is known, a right prediction gives the spell user that bonus to its saves for as long
    // as the spell lasts, and a wrong one gives the creature that penalty. Added at the Before Save moment.
    public sealed class SaveReactionPredictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Prediction";

        private bool _PredictsSuccess = true;
        private int _Amount = 1;

        public SaveReactionPredictionEffect()
            : base(Name, false)
        {
        }

        public SaveReactionPredictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PredictsSuccess = BR.ReadBoolean();
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_PredictsSuccess);
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            UsedReaction.PredictsSuccess = _PredictsSuccess;
            UsedReaction.PredictionAmount = Math.Max(UsedReaction.PredictionAmount, _Amount);
            UsedReaction.PredictionSpell = Params.SpellCastContext.LastingSpell;

            return "Save prediction";
        }

        // The AI predicts the success of a creature that isn't its foe, and the failure of a foe.
        public override bool PreviewForAI()
        {
            DefensiveSave Save = Params.SaveContext.Save;
            return _PredictsSuccess != Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Save.Defender);
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionPredictionEffect NewEffect = new SaveReactionPredictionEffect(Params);

            NewEffect._PredictsSuccess = _PredictsSuccess;
            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionPredictionEffect CopyEffect = (SaveReactionPredictionEffect)Copy;

            _PredictsSuccess = CopyEffect._PredictsSuccess;
            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Save")]
        [Description("True for a predicted success, critical success included; false for a predicted failure, critical failure included.")]
        [DefaultValue(true)]
        public bool PredictsSuccess
        {
            get
            {
                return _PredictsSuccess;
            }
            set
            {
                _PredictsSuccess = value;
            }
        }

        [Category("Save")]
        [Description("The status bonus or penalty to the save, then to the saves of the spell user or of the creature.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
