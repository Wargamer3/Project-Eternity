using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can ask one more question about the opponent, without another check. Runs at the After Recall Knowledge moment.
    public sealed class RecallsAnotherAnswerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Recalls Another Answer";

        private string _CapabilityPath = "Encounter Actions/Recall Knowledge";

        public RecallsAnotherAnswerEffect()
            : base(Name, false)
        {
        }

        public RecallsAnotherAnswerEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.OfferFreeAction(new FreeActionOffer(_CapabilityPath, Params.BattleContext.Opponent));
            return "One more question";
        }

        protected override BaseEffect DoCopy()
        {
            RecallsAnotherAnswerEffect NewEffect = new RecallsAnotherAnswerEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RecallsAnotherAnswerEffect CopyEffect = (RecallsAnotherAnswerEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action that asks the question, under Life Sim/Capabilities, without the extension.")]
        [DefaultValue("Encounter Actions/Recall Knowledge")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }

            set
            {
                _CapabilityPath = value;
            }
        }

        #endregion
    }
}
