using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // In its turn, the creature can spend more actions to succeed at the save the spell asks at this moment without rolling it, as taking its time to draw a cursed weapon.
    public sealed class SpellActionAvoidsSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action Avoids Save";

        private int _Actions = 1;

        public SpellActionAvoidsSaveEffect()
            : base(Name, false)
        {
        }

        public SpellActionAvoidsSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Actions = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Actions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ActionsToAvoidSave = _Actions;
            return _Actions + " actions avoid the save";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionAvoidsSaveEffect NewEffect = new SpellActionAvoidsSaveEffect(Params);
            NewEffect._Actions = _Actions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionAvoidsSaveEffect CopyEffect = (SpellActionAvoidsSaveEffect)Copy;
            _Actions = CopyEffect._Actions;
        }

        #region Properties

        [Category("Save")]
        [Description("How many more actions it takes.")]
        [DefaultValue(1)]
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

        #endregion
    }
}
