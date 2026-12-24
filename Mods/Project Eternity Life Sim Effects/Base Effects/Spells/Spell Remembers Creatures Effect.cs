using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user remembers each creature the cast reaches once it took effect, whatever its result, as those it already tried to frighten. The Opponent Remembered
    // requirement and the Spell Check Wariness effect read it. Added at the Spell Cast moment.
    public sealed class SpellRemembersCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Remembers Creatures";

        private string _MemoryName = "";
        private float _Hours = 1.0f;

        public SpellRemembersCreaturesEffect()
            : base(Name, false)
        {
        }

        public SpellRemembersCreaturesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
            _Hours = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
            BW.Write(_Hours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListCreatureMemory.Add(new SpellCreatureMemory(_MemoryName, _Hours));
            return "Remembers the creatures";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRemembersCreaturesEffect NewEffect = new SpellRemembersCreaturesEffect(Params);
            NewEffect._MemoryName = _MemoryName;
            NewEffect._Hours = _Hours;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRemembersCreaturesEffect CopyEffect = (SpellRemembersCreaturesEffect)Copy;
            _MemoryName = CopyEffect._MemoryName;
            _Hours = CopyEffect._Hours;
        }

        #region Properties

        [Category("Memory")]
        [Description("The name the creatures are remembered under.")]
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
        [Description("How long they are remembered, in hours. 10 minutes are 0.1666667.")]
        [DefaultValue(1.0f)]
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
