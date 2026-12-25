using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell summons goes on with an action on itself, without spending anything, as the power of an element that fills it. The action has the rank of the
    // spell. Added at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellActionOnSummonedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Summoned";

        private string _ActionPath = "";

        public SpellActionOnSummonedEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnSummonedEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellSummonedActionFollowUp(_ActionPath));
            return "Goes on with an action on what it summons";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnSummonedEffect NewEffect = new SpellActionOnSummonedEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnSummonedEffect CopyEffect = (SpellActionOnSummonedEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the action under Life Sim/Spells.")]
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
