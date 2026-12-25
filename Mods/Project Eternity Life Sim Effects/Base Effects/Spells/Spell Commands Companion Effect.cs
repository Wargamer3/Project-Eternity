using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion of the spell user acts at once, as if its master commanded it, without the action the command costs. Added at the Spell Cast moment.
    public sealed class SpellCommandsCompanionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Commands Companion";

        private int _CompanionActions = 2;

        public SpellCommandsCompanionEffect()
            : base(Name, false)
        {
        }

        public SpellCommandsCompanionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionActions = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CompanionActions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellCompanionCommandFollowUp(_CompanionActions));
            return "Commands a companion";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCommandsCompanionEffect NewEffect = new SpellCommandsCompanionEffect(Params);
            NewEffect._CompanionActions = _CompanionActions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCommandsCompanionEffect CopyEffect = (SpellCommandsCompanionEffect)Copy;
            _CompanionActions = CopyEffect._CompanionActions;
        }

        #region Properties

        [Category("Companion")]
        [Description("The actions the companion gains.")]
        [DefaultValue(2)]
        public int CompanionActions
        {
            get
            {
                return _CompanionActions;
            }

            set
            {
                _CompanionActions = value;
            }
        }

        #endregion
    }
}
