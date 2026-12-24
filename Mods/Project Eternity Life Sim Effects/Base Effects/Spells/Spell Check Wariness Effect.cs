using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell user remembers under a name are wary of it: the DC of its check against them is higher. Added at the Spell Cast moment, after the Spell User
    // Check effect.
    public sealed class SpellCheckWarinessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Wariness";

        private string _MemoryName = "";
        private int _Bonus = 4;

        public SpellCheckWarinessEffect()
            : base(Name, false)
        {
        }

        public SpellCheckWarinessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MemoryName = BR.ReadString();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MemoryName);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.WarinessMemory = _MemoryName;
            Params.SpellCastContext.Outcome.UserCheck.WarinessBonus = _Bonus;
            return "Wary creatures";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckWarinessEffect NewEffect = new SpellCheckWarinessEffect(Params);
            NewEffect._MemoryName = _MemoryName;
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckWarinessEffect CopyEffect = (SpellCheckWarinessEffect)Copy;
            _MemoryName = CopyEffect._MemoryName;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Memory")]
        [Description("The name under which the Spell Remembers Creatures effect kept the creatures.")]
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

        [Category("Difficulty")]
        [Description("The circumstance bonus to the DC of those creatures.")]
        [DefaultValue(4)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }
            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
