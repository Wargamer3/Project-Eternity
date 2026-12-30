using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A need of the creatures the spell affects doesn't grow while it lasts, as one on which dirt slides off.
    public sealed class SpellSteadiesNeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Steadies Need";

        private LifeNeeds _Need = LifeNeeds.Hygiene;

        public SpellSteadiesNeedEffect()
            : base(Name, false)
        {
        }

        public SpellSteadiesNeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Need = (LifeNeeds)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Need);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.ListSteadyNeed.Add(_Need);
            return "Steadies " + _Need;
        }

        protected override BaseEffect DoCopy()
        {
            SpellSteadiesNeedEffect NewEffect = new SpellSteadiesNeedEffect(Params);
            NewEffect._Need = _Need;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSteadiesNeedEffect CopyEffect = (SpellSteadiesNeedEffect)Copy;
            _Need = CopyEffect._Need;
        }

        #region Properties

        [Category("Needs")]
        [Description("Which need: 0 is satisfied, 100 its worst.")]
        [DefaultValue(LifeNeeds.Hygiene)]
        public LifeNeeds Need
        {
            get
            {
                return _Need;
            }

            set
            {
                _Need = value;
            }
        }

        #endregion
    }
}
