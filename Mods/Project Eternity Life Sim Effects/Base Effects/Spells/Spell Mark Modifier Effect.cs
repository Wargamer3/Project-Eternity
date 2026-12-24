using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Some creatures get a bonus to their rolls against those the spell affects, as against a target the spell marks.
    public sealed class SpellMarkModifierEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Mark Modifier";

        private string _Kind = "Status";
        private int _Value = 1;
        private int _ValuePerHeighten = 0;
        private string _Rolls = "Attack";
        private ActiveSpellMarkModifier.Beneficiaries _Beneficiary = ActiveSpellMarkModifier.Beneficiaries.SpellUser;
        private string _SharedTraitPath = "";

        public SpellMarkModifierEffect()
            : base(Name, false)
        {
        }

        public SpellMarkModifierEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _Rolls = BR.ReadString();
            _Beneficiary = (ActiveSpellMarkModifier.Beneficiaries)BR.ReadByte();
            _SharedTraitPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_Rolls);
            BW.Write((byte)_Beneficiary);
            BW.Write(_SharedTraitPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpellModifier GivenModifier = new ActiveSpellModifier(_Kind, _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps, _Rolls);
            SpellCastContext.LastingSpell.ListMarkModifier.Add(new ActiveSpellMarkModifier(GivenModifier, _Beneficiary, _SharedTraitPath));
            return _Kind + " " + GivenModifier.Value + " to " + _Rolls + " against its target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMarkModifierEffect NewEffect = new SpellMarkModifierEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._Rolls = _Rolls;
            NewEffect._Beneficiary = _Beneficiary;
            NewEffect._SharedTraitPath = _SharedTraitPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMarkModifierEffect CopyEffect = (SpellMarkModifierEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _Rolls = CopyEffect._Rolls;
            _Beneficiary = CopyEffect._Beneficiary;
            _SharedTraitPath = CopyEffect._SharedTraitPath;
        }

        #region Properties

        [Category("Mark")]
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

        [Category("Mark")]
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

        [Category("Mark")]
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

        [Category("Mark")]
        [Description("What the bonus counts for, separated by commas: Attack, Damage, Skill or a skill, Perception, AC, Fortitude, Reflex, Will.")]
        [DefaultValue("Attack")]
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

        [Category("Mark")]
        [Description("Who it helps: the spell user, the spell user and its allies, its allies only, or everyone.")]
        [DefaultValue(ActiveSpellMarkModifier.Beneficiaries.SpellUser)]
        public ActiveSpellMarkModifier.Beneficiaries Beneficiary
        {
            get
            {
                return _Beneficiary;
            }
            set
            {
                _Beneficiary = value;
            }
        }

        [Category("Mark")]
        [Description("Path of the trait of the spell user, without the extension, that a creature it shares the spell with needs to share too to get its bonus. Empty for a bonus it always shares.")]
        [DefaultValue("")]
        public string SharedTraitPath
        {
            get
            {
                return _SharedTraitPath;
            }
            set
            {
                _SharedTraitPath = value;
            }
        }

        #endregion
    }
}
