using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On a result, the spell user can ask a question about the creature as if it had succeeded at Recall Knowledge. Runs at the Spell Cast moment.
    public sealed class SpellRecallsAnswerEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Recalls Answer";

        private string _When = "Success|Critical";
        private string _CapabilityPath = "Encounter Actions/Recall Knowledge";

        public SpellRecallsAnswerEffect()
            : base(Name, false)
        {
        }

        public SpellRecallsAnswerEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _CapabilityPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_CapabilityPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new RecalledAnswerFollowUp(_When, _CapabilityPath));
            return "Can ask a question";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRecallsAnswerEffect NewEffect = new SpellRecallsAnswerEffect(Params);
            NewEffect._When = _When;
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRecallsAnswerEffect CopyEffect = (SpellRecallsAnswerEffect)Copy;
            _When = CopyEffect._When;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Result")]
        [Description("The results that give it, separated by |, such as Success or Critical.")]
        [DefaultValue("Success|Critical")]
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
