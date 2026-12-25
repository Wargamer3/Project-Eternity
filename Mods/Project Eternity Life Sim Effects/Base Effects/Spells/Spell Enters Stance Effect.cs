using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once it took effect, its user enters one of its stances without another action, when it knows it and can. Runs at the Spell Cast moment.
    public sealed class SpellEntersStanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Enters Stance";

        private string _StancePath = "";

        public SpellEntersStanceEffect()
            : base(Name, false)
        {
        }

        public SpellEntersStanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StancePath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellStanceEntryFollowUp(_StancePath));
            return "Enters a stance";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEntersStanceEffect NewEffect = new SpellEntersStanceEffect(Params);
            NewEffect._StancePath = _StancePath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEntersStanceEffect CopyEffect = (SpellEntersStanceEffect)Copy;
            _StancePath = CopyEffect._StancePath;
        }

        #region Properties

        [Category("Stance")]
        [Description("Path of the capability of the stance under Life Sim/Capabilities, without the extension.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }

            set
            {
                _StancePath = value;
            }
        }

        #endregion
    }
}
