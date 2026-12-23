using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, the creatures it affects regain more Hit Points from the healing of some spells.
    public sealed class SpellHealingBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Bonus";

        private string _Kind = "Status";
        private int _Value = 0;
        private int _ValuePerHeighten = 0;
        private int _ValuePerHealingRank = 0;
        private string _TraitPaths = "";
        private string _SpellPaths = "";
        private bool _OncePerSpell = false;

        public SpellHealingBonusEffect()
            : base(Name, false)
        {
        }

        public SpellHealingBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Kind = BR.ReadString();
            _Value = BR.ReadInt32();
            _ValuePerHeighten = BR.ReadInt32();
            _ValuePerHealingRank = BR.ReadInt32();
            _TraitPaths = BR.ReadString();
            _SpellPaths = BR.ReadString();
            _OncePerSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Kind);
            BW.Write(_Value);
            BW.Write(_ValuePerHeighten);
            BW.Write(_ValuePerHealingRank);
            BW.Write(_TraitPaths);
            BW.Write(_SpellPaths);
            BW.Write(_OncePerSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int GivenValue = _Value + _ValuePerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.LastingSpell.ListHealingBonus.Add(new ActiveSpellHealingBonus(_Kind, GivenValue, _ValuePerHealingRank, _TraitPaths, _SpellPaths, _OncePerSpell));
            return _Kind + " " + GivenValue + " to healing";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingBonusEffect NewEffect = new SpellHealingBonusEffect(Params);
            NewEffect._Kind = _Kind;
            NewEffect._Value = _Value;
            NewEffect._ValuePerHeighten = _ValuePerHeighten;
            NewEffect._ValuePerHealingRank = _ValuePerHealingRank;
            NewEffect._TraitPaths = _TraitPaths;
            NewEffect._SpellPaths = _SpellPaths;
            NewEffect._OncePerSpell = _OncePerSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingBonusEffect CopyEffect = (SpellHealingBonusEffect)Copy;
            _Kind = CopyEffect._Kind;
            _Value = CopyEffect._Value;
            _ValuePerHeighten = CopyEffect._ValuePerHeighten;
            _ValuePerHealingRank = CopyEffect._ValuePerHealingRank;
            _TraitPaths = CopyEffect._TraitPaths;
            _SpellPaths = CopyEffect._SpellPaths;
            _OncePerSpell = CopyEffect._OncePerSpell;
        }

        #region Properties

        [Category("Modifier")]
        [Description("Status, Circumstance or Untyped. Only the best bonus of a kind applies.")]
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
        [Description("The Hit Points added.")]
        [DefaultValue(0)]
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
        [Description("Added for each heightening of this spell.")]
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
        [Description("Added for each rank of the spell that heals.")]
        [DefaultValue(0)]
        public int ValuePerHealingRank
        {
            get
            {
                return _ValuePerHealingRank;
            }
            set
            {
                _ValuePerHealingRank = value;
            }
        }

        [Category("Healing")]
        [Description("The paths of the traits, separated by |, of the healing it counts for, as vitality. Empty for any.")]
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

        [Category("Healing")]
        [Description("The paths of the spells, separated by |, whose healing it counts for. Empty for any.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }
            set
            {
                _SpellPaths = value;
            }
        }

        [Category("Healing")]
        [Description("True when it counts only the first time each spell heals the creature.")]
        [DefaultValue(false)]
        public bool OncePerSpell
        {
            get
            {
                return _OncePerSpell;
            }
            set
            {
                _OncePerSpell = value;
            }
        }

        #endregion
    }
}
