using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each minion of its user it reaches takes the hand once the spell or the action took effect, as if its master had commanded it, when it can still be commanded this turn.
    // Added at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellCommandsTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Commands Target";

        private int _MinionActions = 2;

        public SpellCommandsTargetEffect()
            : base(Name, false)
        {
        }

        public SpellCommandsTargetEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinionActions = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinionActions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellCommandFollowUp(_MinionActions));
            return "Commands its target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCommandsTargetEffect NewEffect = new SpellCommandsTargetEffect(Params);
            NewEffect._MinionActions = _MinionActions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCommandsTargetEffect CopyEffect = (SpellCommandsTargetEffect)Copy;
            _MinionActions = CopyEffect._MinionActions;
        }

        #region Properties

        [Category("Command")]
        [Description("How many actions the minion gets.")]
        [DefaultValue(2)]
        public int MinionActions
        {
            get
            {
                return _MinionActions;
            }

            set
            {
                _MinionActions = value;
            }
        }

        #endregion
    }
}
