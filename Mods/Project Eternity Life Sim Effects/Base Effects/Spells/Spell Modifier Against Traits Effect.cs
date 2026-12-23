using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives the creatures it affects a bonus against the creatures with one of the traits only, as a ward against the undead.
    public sealed class SpellModifierAgainstTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Modifier Against Traits";

        private string _Kind = "Status";
        private int _Value = 1;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "AC,Fortitude,Reflex,Will";
        private string _TraitPaths = "";

        public SpellModifierAgainstTraitsEffect()
            : base(Name, false)
        {
        }

        public SpellModifierAgainstTraitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpellModifier GivenModifier = new ActiveSpellModifier(_Kind, _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps, _Rolls);
            SpellCastContext.LastingSpell.ListTraitModifier.Add(new ActiveSpellTraitModifier(GivenModifier, _TraitPaths));
            return _Kind + " " + GivenModifier.Value + " to " + _Rolls + " against " + _TraitPaths;
        }

        protected override BaseEffect DoCopy()
        {
            SpellModifierAgainstTraitsEffect NewEffect = new SpellModifierAgainstTraitsEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellModifierAgainstTraitsEffect CopyEffect = (SpellModifierAgainstTraitsEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Modifier")]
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

        [Category("Modifier")]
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

        [Category("Modifier")]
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

        [Category("Modifier")]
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

        [Category("Opponent")]
        [Description("The paths of the creature traits, separated by |, it counts against.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
