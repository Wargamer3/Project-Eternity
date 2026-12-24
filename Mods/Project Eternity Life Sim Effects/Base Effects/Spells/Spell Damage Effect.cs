using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals damage, heightened with the rank it is cast at. Added at the Spell Cast moment.
    public sealed class SpellDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage";

        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;
        private bool _ScalesWithActions = false;
        private string _DamageType = "Force";
        private string _When = "Hit";
        private string _PersistentWhen = "";
        private string _PersistentLastsWithCondition = "";
        private bool _Basic = true;

        public SpellDamageEffect()
            : base(Name, false)
        {
        }

        public SpellDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
            _ScalesWithActions = BR.ReadBoolean();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
            _PersistentWhen = BR.ReadString();
            _Basic = BR.ReadBoolean();
            _PersistentLastsWithCondition = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_FlatPerHeighten);
            BW.Write(_ScalesWithActions);
            BW.Write(_DamageType);
            BW.Write(_When);
            BW.Write(_PersistentWhen);
            BW.Write(_Basic);
            BW.Write(_PersistentLastsWithCondition);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket SpellDamage = new DamagePacket();
            SpellDamage.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            SpellDamage.Faces = _DiceFaces;
            SpellDamage.Flat = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            if (_ScalesWithActions)
            {
                SpellDamage.Count *= SpellCastContext.ActionsSpent;
                SpellDamage.Flat *= SpellCastContext.ActionsSpent;
            }

            SpellDamage.Type = _DamageType;
            SpellDamage.When = _When;
            SpellDamage.PersistentWhen = _PersistentWhen;
            SpellDamage.LastsWithCondition = _PersistentLastsWithCondition;
            SpellDamage.Basic = _Basic;
            SpellDamage.IsMagical = true;
            SpellCastContext.ListDamage.Add(SpellDamage);
            return _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageEffect NewEffect = new SpellDamageEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            NewEffect._ScalesWithActions = _ScalesWithActions;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            NewEffect._PersistentWhen = _PersistentWhen;
            NewEffect._PersistentLastsWithCondition = _PersistentLastsWithCondition;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageEffect CopyEffect = (SpellDamageEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
            _ScalesWithActions = CopyEffect._ScalesWithActions;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
            _PersistentWhen = CopyEffect._PersistentWhen;
            _PersistentLastsWithCondition = CopyEffect._PersistentLastsWithCondition;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Dice")]
        [Description("Number of dice at the rank of the spell.")]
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

        [Category("Dice")]
        [Description("Number of faces of each die.")]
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

        [Category("Dice")]
        [Description("Amount added to the dice at the rank of the spell.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        [Category("Heightening")]
        [Description("Dice added for each heightened entry the cast rank reaches, one every heighten interval of the spell above its rank.")]
        [DefaultValue(0)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        [Category("Heightening")]
        [Description("Amount added for each heightened entry the cast rank reaches.")]
        [DefaultValue(0)]
        public int FlatPerHeighten
        {
            get
            {
                return _FlatPerHeighten;
            }
            set
            {
                _FlatPerHeighten = value;
            }
        }

        [Category("Dice")]
        [Description("Multiplies the dice and the amount by the actions spent on the spell, such as one shard of Force Barrage for each action.")]
        [DefaultValue(false)]
        public bool ScalesWithActions
        {
            get
            {
                return _ScalesWithActions;
            }
            set
            {
                _ScalesWithActions = value;
            }
        }

        [Category("Damage")]
        [Description("Type of the damage.")]
        [DefaultValue("Force")]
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
        [Description("Spell attack: Hit (doubled on a critical hit), Success, Failure or Critical. Save: Hit deals it on a failed save; Always, Success, FailureOnly, Failure or CriticalFailure deal it in full on that degree. Persistent. MoveStopped(BySolid): the forced movement stops short.")]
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
        [Description("For persistent damage, the degree that attaches it, as a condition's When: Failure, CriticalFailure, Hit or Critical. Empty attaches it on a critical failure for a save and a critical hit for a spell attack.")]
        [DefaultValue("")]
        public string PersistentWhen
        {
            get
            {
                return _PersistentWhen;
            }
            set
            {
                _PersistentWhen = value;
            }
        }

        [Category("Damage")]
        [Description("Basic save damage: none on a critical success, half on a success, double on a critical failure. A basic persistent damage attaches the same way.")]
        [DefaultValue(true)]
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

        [Category("Damage")]
        [Description("The condition the persistent damage lasts with: it ends once the creature no longer has a condition of this name, as pain that lasts while it stays sickened. Empty for none.")]
        [DefaultValue("")]
        public string PersistentLastsWithCondition
        {
            get
            {
                return _PersistentLastsWithCondition;
            }
            set
            {
                _PersistentLastsWithCondition = value;
            }
        }

        #endregion
    }
}
