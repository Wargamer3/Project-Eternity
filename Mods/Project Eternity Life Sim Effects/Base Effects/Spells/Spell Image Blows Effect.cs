using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each image of the spell hurts one foe beside it, without a roll. They can go toward the nearest foe first.
    public sealed class SpellImageBlowsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Image Blows";

        private int _DiceCount = 1;
        private int _DieFaces = 4;
        private string _DamageType = "Slashing";
        private int _MoveFeet = 0;

        public SpellImageBlowsEffect()
            : base(Name, false)
        {
        }

        public SpellImageBlowsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DieFaces = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _MoveFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DieFaces);
            BW.Write(_DamageType);
            BW.Write(_MoveFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellImageBlowsFollowUp(_DiceCount, _DieFaces, _DamageType, _MoveFeet));
            return "Blows";
        }

        protected override BaseEffect DoCopy()
        {
            SpellImageBlowsEffect NewEffect = new SpellImageBlowsEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DieFaces = _DieFaces;
            NewEffect._DamageType = _DamageType;
            NewEffect._MoveFeet = _MoveFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellImageBlowsEffect CopyEffect = (SpellImageBlowsEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DieFaces = CopyEffect._DieFaces;
            _DamageType = CopyEffect._DamageType;
            _MoveFeet = CopyEffect._MoveFeet;
        }

        #region Properties

        [Category("Damage")]
        [Description("The dice of each blow.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }

            set
            {
                _DiceCount = value;
            }
        }

        [Category("Damage")]
        [Description("The faces of these dice.")]
        [DefaultValue(4)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }

            set
            {
                _DieFaces = value;
            }
        }

        [Category("Damage")]
        [Description("The type of the damage.")]
        [DefaultValue("Slashing")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }

            set
            {
                _DamageType = value;
            }
        }

        [Category("Move")]
        [Description("How far each one that has no foe beside it moves first, in feet. 0 for no move.")]
        [DefaultValue(0)]
        public int MoveFeet
        {
            get
            {
                return _MoveFeet;
            }

            set
            {
                _MoveFeet = value;
            }
        }

        #endregion
    }
}
