using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches can use an action once for free on one of its foes, as to Recall Knowledge, before it does anything else. Runs at the Spell Cast and
    // Spell Sustain moments.
    public sealed class SpellOffersActionToCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Offers Action To Creature";

        private string _CapabilityPath = "Encounter Actions/Recall Knowledge";

        public SpellOffersActionToCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellOffersActionToCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellActionOfferToCreatureFollowUp(_CapabilityPath));
            return "Offers " + _CapabilityPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellOffersActionToCreatureEffect NewEffect = new SpellOffersActionToCreatureEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellOffersActionToCreatureEffect CopyEffect = (SpellOffersActionToCreatureEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("Path of the action, relative to the Capabilities folder and without its extension.")]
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
