using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action, at the rank of the spell, on the most wounded of its allies or itself, within the range of the spell, among those the
    // spell did not reach.
    public sealed class SpellActionOnAllyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Ally";

        private string _ActionPath = "";

        public SpellActionOnAllyEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnAllyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellAllyActionFollowUp(_ActionPath));
            return "Goes on with an action on an ally";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnAllyEffect NewEffect = new SpellActionOnAllyEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnAllyEffect CopyEffect = (SpellActionOnAllyEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Follow Up")]
        [Description("The action used, a spell of type Action, relative to Life Sim/Spells, without the file extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
