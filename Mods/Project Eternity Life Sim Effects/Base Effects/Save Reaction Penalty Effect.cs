using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature saves with a status penalty, as the prey of a hunter against its divine spells. Added at the Before Save moment.
    public sealed class SaveReactionPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Penalty";

        private int _StatusPenalty = 1;

        public SaveReactionPenaltyEffect()
            : base(Name, false)
        {
        }

        public SaveReactionPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StatusPenalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StatusPenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            UsedReaction.StatusPenalty = Math.Max(UsedReaction.StatusPenalty, _StatusPenalty);
            return "Save penalty " + _StatusPenalty;
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionPenaltyEffect NewEffect = new SaveReactionPenaltyEffect(Params);
            NewEffect._StatusPenalty = _StatusPenalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionPenaltyEffect CopyEffect = (SaveReactionPenaltyEffect)Copy;
            _StatusPenalty = CopyEffect._StatusPenalty;
        }

        #region Properties

        [Category("Save")]
        [Description("The status penalty to the save. The worst status penalty counts.")]
        [DefaultValue(1)]
        public int StatusPenalty
        {
            get
            {
                return _StatusPenalty;
            }
            set
            {
                _StatusPenalty = value;
            }
        }

        #endregion
    }
}
