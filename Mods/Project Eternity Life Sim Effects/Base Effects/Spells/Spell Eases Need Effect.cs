using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A need of each creature the spell reaches goes down, as one that is washed or entertained.
    public sealed class SpellEasesNeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Eases Need";

        private LifeNeeds _Need = LifeNeeds.Hygiene;
        private int _Relief = 20;
        private int _LeastLeft = 0;

        public SpellEasesNeedEffect()
            : base(Name, false)
        {
        }

        public SpellEasesNeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Need = (LifeNeeds)BR.ReadByte();
            _Relief = BR.ReadInt32();
            _LeastLeft = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Need);
            BW.Write(_Relief);
            BW.Write(_LeastLeft);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListNeedRelief.Add(new SpellNeedRelief(_Need, _Relief, _LeastLeft));
            return "Eases " + _Need;
        }

        protected override BaseEffect DoCopy()
        {
            SpellEasesNeedEffect NewEffect = new SpellEasesNeedEffect(Params);
            NewEffect._Need = _Need;
            NewEffect._Relief = _Relief;
            NewEffect._LeastLeft = _LeastLeft;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEasesNeedEffect CopyEffect = (SpellEasesNeedEffect)Copy;
            _Need = CopyEffect._Need;
            _Relief = CopyEffect._Relief;
            _LeastLeft = CopyEffect._LeastLeft;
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

        [Category("Needs")]
        [Description("How much it goes down. A bath takes 35, a talk 25.")]
        [DefaultValue(20)]
        public int Relief
        {
            get
            {
                return _Relief;
            }

            set
            {
                _Relief = value;
            }
        }

        [Category("Needs")]
        [Description("What is left of the need at best, for a small trick that doesn't replace a bath or a night. 0 to satisfy it.")]
        [DefaultValue(0)]
        public int LeastLeft
        {
            get
            {
                return _LeastLeft;
            }

            set
            {
                _LeastLeft = value;
            }
        }

        #endregion
    }
}
