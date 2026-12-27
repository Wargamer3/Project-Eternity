using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Changes for how long the user of the action remembers a creature its check was against, by the result, as a fright that wears off sooner than usual.
    public sealed class SpellMemoryChangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Memory Change";

        private string _MemoryName = "";
        private string _When = "Hit";
        private float _Hours = 0f;

        public SpellMemoryChangeEffect()
            : base(Name, false)
        {
        }

        public SpellMemoryChangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
            _When = BR.ReadString();
            _Hours = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
            BW.Write(_When);
            BW.Write(_Hours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListMemoryChange.Add(new SpellMemoryChange(_MemoryName, _When, _Hours));
            return "Remembers the creatures for another time";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMemoryChangeEffect NewEffect = new SpellMemoryChangeEffect(Params);
            NewEffect._MemoryName = _MemoryName;
            NewEffect._When = _When;
            NewEffect._Hours = _Hours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMemoryChangeEffect CopyEffect = (SpellMemoryChangeEffect)Copy;
            _MemoryName = CopyEffect._MemoryName;
            _When = CopyEffect._When;
            _Hours = CopyEffect._Hours;
        }

        #region Properties

        [Category("Memory")]
        [Description("The name it is remembered under, as Demoralize.")]
        [DefaultValue("")]
        public string MemoryName
        {
            get
            {
                return _MemoryName;
            }

            set
            {
                _MemoryName = value;
            }
        }

        [Category("Memory")]
        [Description("Degree of the check that changes it: Critical, Success, Failure or CriticalFailure, several separated by |. Hit for a success or a critical success.")]
        [DefaultValue("Hit")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        [Category("Memory")]
        [Description("For how many hours it is remembered from now on. A round is 0.00167. 0 to forget it at once.")]
        [DefaultValue(0f)]
        public float Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
