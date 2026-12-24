using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell or action took effect, its user can use another action for free on a creature it reached, as a hunter that studies the prey it has just chosen. The action is
    // one that reads what it costs on a creature, as Recall Knowledge. Runs at the Spell Cast moment.
    public sealed class SpellFreeActionOfferEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Free Action Offer";

        private string _CapabilityPath = "";

        public SpellFreeActionOfferEffect()
            : base(Name, false)
        {
        }

        public SpellFreeActionOfferEffect(LifeSimCharacterParams Params)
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

        // Outside an encounter there is nothing to offer, and the spell is cast without it.
        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellFreeActionOfferFollowUp(_CapabilityPath));
            return "Offers " + _CapabilityPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellFreeActionOfferEffect NewEffect = new SpellFreeActionOfferEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFreeActionOfferEffect CopyEffect = (SpellFreeActionOfferEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action, relative to the Capabilities folder and without its extension.")]
        [DefaultValue("")]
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
