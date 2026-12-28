using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user has more actions this turn, which can't involve anybody else: Interact actions, items, and the capabilities named here. What it had left is lost, and
    // its turn has no other action. Runs at the Spell Cast moment.
    public sealed class SpellGivesSolitaryActionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Solitary Actions";

        private int _Actions = 2;
        private string _CapabilityPaths = "";

        public SpellGivesSolitaryActionsEffect()
            : base(Name, false)
        {
        }

        public SpellGivesSolitaryActionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Actions = BR.ReadInt32();
            _CapabilityPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Actions);
            BW.Write(_CapabilityPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellSolitaryActionsFollowUp(_Actions, _CapabilityPaths));
            return _Actions + " solitary actions";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivesSolitaryActionsEffect NewEffect = new SpellGivesSolitaryActionsEffect(Params);
            NewEffect._Actions = _Actions;
            NewEffect._CapabilityPaths = _CapabilityPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivesSolitaryActionsEffect CopyEffect = (SpellGivesSolitaryActionsEffect)Copy;
            _Actions = CopyEffect._Actions;
            _CapabilityPaths = CopyEffect._CapabilityPaths;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many actions.")]
        [DefaultValue(2)]
        public int Actions
        {
            get
            {
                return _Actions;
            }

            set
            {
                _Actions = value;
            }
        }

        [Category("Effects")]
        [Description("The capabilities it can use, under Life Sim/Capabilities, separated by |, as Encounter Actions/Raise a Shield.")]
        [DefaultValue("")]
        public string CapabilityPaths
        {
            get
            {
                return _CapabilityPaths;
            }

            set
            {
                _CapabilityPaths = value;
            }
        }

        #endregion
    }
}
