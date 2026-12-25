using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action deals damage that grows at some levels of its user, as the vengeance of a champion. Added at the Spell Cast moment.
    public sealed class SpellDamageByLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage By Level";

        private string _Levels = "1,5,9,12,16,19";
        private int _DiceCountPerStep = 1;
        private int _DiceFaces = 6;
        private int _FlatPerStep = 0;
        private string _DamageType = "Spirit";
        private string _When = "Hit";
        private bool _Basic = false;

        public SpellDamageByLevelEffect()
            : base(Name, false)
        {
        }

        public SpellDamageByLevelEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Levels = BR.ReadString();
            _DiceCountPerStep = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _FlatPerStep = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
            _Basic = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Levels);
            BW.Write(_DiceCountPerStep);
            BW.Write(_DiceFaces);
            BW.Write(_FlatPerStep);
            BW.Write(_DamageType);
            BW.Write(_When);
            BW.Write(_Basic);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int StepCount = 0;
            foreach (string StepLevel in _Levels.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (SpellCastContext.LastingSpell.SpellUser.Level >= int.Parse(StepLevel))
                {
                    StepCount++;
                }
            }

            DamagePacket SpellDamage = new DamagePacket();
            SpellDamage.Count = _DiceCountPerStep * StepCount;
            SpellDamage.Faces = _DiceFaces;
            SpellDamage.Flat = _FlatPerStep * StepCount;
            SpellDamage.Type = _DamageType;
            SpellDamage.When = _When;
            SpellDamage.Basic = _Basic;
            SpellDamage.IsMagical = true;
            SpellCastContext.ListDamage.Add(SpellDamage);
            return _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageByLevelEffect NewEffect = new SpellDamageByLevelEffect(Params);
            NewEffect._Levels = _Levels;
            NewEffect._DiceCountPerStep = _DiceCountPerStep;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._FlatPerStep = _FlatPerStep;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageByLevelEffect CopyEffect = (SpellDamageByLevelEffect)Copy;
            _Levels = CopyEffect._Levels;
            _DiceCountPerStep = CopyEffect._DiceCountPerStep;
            _DiceFaces = CopyEffect._DiceFaces;
            _FlatPerStep = CopyEffect._FlatPerStep;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Damage")]
        [Description("Levels at which the damage grows, separated by commas: the first one for the damage it starts with.")]
        [DefaultValue("1,5,9,12,16,19")]
        public string Levels
        {
            get
            {
                return _Levels;
            }

            set
            {
                _Levels = value;
            }
        }

        [Category("Damage")]
        [Description("Dice each of those levels adds.")]
        [DefaultValue(1)]
        public int DiceCountPerStep
        {
            get
            {
                return _DiceCountPerStep;
            }

            set
            {
                _DiceCountPerStep = value;
            }
        }

        [Category("Damage")]
        [Description("Faces of the dice.")]
        [DefaultValue(6)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }

            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Damage")]
        [Description("Flat damage each of those levels adds.")]
        [DefaultValue(0)]
        public int FlatPerStep
        {
            get
            {
                return _FlatPerStep;
            }

            set
            {
                _FlatPerStep = value;
            }
        }

        [Category("Damage")]
        [Description("Type of the damage.")]
        [DefaultValue("Spirit")]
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

        [Category("Damage")]
        [Description("The degree that deals the damage, as in Life Sim Spell Damage.")]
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

        [Category("Damage")]
        [Description("True for damage a basic save halves or doubles.")]
        [DefaultValue(false)]
        public bool Basic
        {
            get
            {
                return _Basic;
            }

            set
            {
                _Basic = value;
            }
        }

        #endregion
    }
}
