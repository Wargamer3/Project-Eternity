using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a reaction changes the degree of the save for the creatures it reaches (SaveReaction): one degree better, a success that becomes a critical success, or an
    // extreme outcome where a success becomes a critical success and a failure a critical failure nothing improves. The reactor can take the same outcome as the creature, as one that shoulders
    // an ally's burden, for an effect that can be applied to it. Added at the Before Save or the Save Result moment.
    public sealed class SaveReactionDegreeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Degree";

        private SaveReaction.DegreeChanges _Change = SaveReaction.DegreeChanges.OneDegreeBetter;
        private bool _SharesWithReactor = false;

        public SaveReactionDegreeEffect()
            : base(Name, false)
        {
        }

        public SaveReactionDegreeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Change = (SaveReaction.DegreeChanges)BR.ReadByte();
            _SharesWithReactor = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Change);
            BW.Write(_SharesWithReactor);
        }

        public override bool CanActivate()
        {
            return !_SharesWithReactor || Params.SaveContext.Save.Effect.IsTransferable;
        }

        protected override string DoExecuteEffect()
        {
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            UsedReaction.DegreeChange = _Change;
            UsedReaction.SharesOutcome |= _SharesWithReactor;

            return "Save degree";
        }

        // The AI changes the degree of the save of a creature that isn't its foe, and makes the outcome extreme only when the creature succeeds on half the rolls or more.
        public override bool PreviewForAI()
        {
            DefensiveSave Save = Params.SaveContext.Save;
            if (Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Save.Defender))
            {
                return false;
            }

            return _Change != SaveReaction.DegreeChanges.Extreme || Save.CountAISucceedingNaturals() >= 10;
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionDegreeEffect NewEffect = new SaveReactionDegreeEffect(Params);

            NewEffect._Change = _Change;
            NewEffect._SharesWithReactor = _SharesWithReactor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionDegreeEffect CopyEffect = (SaveReactionDegreeEffect)Copy;

            _Change = CopyEffect._Change;
            _SharesWithReactor = CopyEffect._SharesWithReactor;
        }

        #region Properties

        [Category("Save")]
        [Description("OneDegreeBetter: the outcome is one degree better. BetterFailure: a failure is a success. Extreme: a success becomes a critical success, and a failure a critical failure that can't be improved. BetterSuccess: a success becomes a critical success.")]
        [DefaultValue(SaveReaction.DegreeChanges.OneDegreeBetter)]
        public SaveReaction.DegreeChanges Change
        {
            get
            {
                return _Change;
            }
            set
            {
                _Change = value;
            }
        }

        [Category("Save")]
        [Description("The reactor takes the same outcome as the creature saving, against its own defenses.")]
        [DefaultValue(false)]
        public bool SharesWithReactor
        {
            get
            {
                return _SharesWithReactor;
            }
            set
            {
                _SharesWithReactor = value;
            }
        }

        #endregion
    }
}
