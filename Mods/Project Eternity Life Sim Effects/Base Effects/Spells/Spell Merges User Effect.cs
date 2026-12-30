using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user merges with the creature the spell affects, already transformed by another effect: it goes along with it, unseen and out of reach, and comes out
    // beside it when the spell ends. It ends when that creature falls or takes its own shape again. What the spell does to the size and the reach of the creature counts
    // even in a battle form. Added at the Spell Cast moment.
    public sealed class SpellMergesUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Merges User";

        private string _ConditionName = "";

        public SpellMergesUserEffect()
            : base(Name, false)
        {
        }

        public SpellMergesUserEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.Meld = new UserMeld(_ConditionName);
            return "Merges with the creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMergesUserEffect NewEffect = new SpellMergesUserEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMergesUserEffect CopyEffect = (SpellMergesUserEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Merging")]
        [Description("The name of the condition the spell user has meanwhile, which says what it can still do.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
