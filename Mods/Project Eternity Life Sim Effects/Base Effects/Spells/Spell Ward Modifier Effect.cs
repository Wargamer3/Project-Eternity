using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user and its allies get a bonus against the other creatures the spell affects, as an ally warded against one enemy.
    public sealed class SpellWardModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ward Modifier";

        private string _Kind = "Status";
        private int _Value = 1;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "AC,Fortitude,Reflex,Will";

        public SpellWardModifierEffect()
            : base(Name, false)
        {
        }

        public SpellWardModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpellModifier GivenModifier = new ActiveSpellModifier(_Kind, _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps, _Rolls);
            SpellCastContext.LastingSpell.ListWardModifier.Add(GivenModifier);
            return _Kind + " " + GivenModifier.Value + " to " + _Rolls + " against the spell's other targets";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWardModifierEffect NewEffect = new SpellWardModifierEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWardModifierEffect CopyEffect = (SpellWardModifierEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
        }

        #region Properties

        [Category("Ward")]
        [Description("The kind of the bonus. Only the best status bonus applies to a roll.")]
        [DefaultValue("Status")]
        public string Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Ward")]
        [Description("The bonus.")]
        [DefaultValue(1)]
        public int Value
        {
            get
            {
                return _Value;
            }
            set
            {
                _Value = value;
            }
        }

        [Category("Ward")]
        [Description("Added to the bonus for each heightening of the spell.")]
        [DefaultValue(0)]
        public int ValuePerHeighten
        {
            get
            {
                return _ValuePerHeighten;
            }
            set
            {
                _ValuePerHeighten = value;
            }
        }

        [Category("Ward")]
        [Description("What the bonus counts for, separated by commas: AC, Fortitude, Reflex, Will, Attack, Damage, Perception.")]
        [DefaultValue("AC,Fortitude,Reflex,Will")]
        public string Rolls
        {
            get
            {
                return _Rolls;
            }
            set
            {
                _Rolls = value;
            }
        }

        #endregion
    }
}
