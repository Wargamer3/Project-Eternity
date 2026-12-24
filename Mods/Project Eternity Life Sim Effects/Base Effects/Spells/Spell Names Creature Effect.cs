using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast moment, the user names creatures besides its target once the target is chosen, for the requirements about a named creature, as the ally its target must leave
    // alone. For a spell with one target.
    public sealed class SpellNamesCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Names Creature";

        private SpellNamingRules.NamedCreatures _NamedCreature = SpellNamingRules.NamedCreatures.SpellUserOrAlly;
        private int _MaxCreatures = 1;
        private bool _CanNameNoCreature = false;
        private bool _NamesSpellUser = false;
        private int _RangeFeet = 0;
        private bool _SeenByBoth = false;

        public SpellNamesCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellNamesCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _NamedCreature = (SpellNamingRules.NamedCreatures)BR.ReadByte();
            _MaxCreatures = BR.ReadInt32();
            _CanNameNoCreature = BR.ReadBoolean();
            _NamesSpellUser = BR.ReadBoolean();
            _RangeFeet = BR.ReadInt32();
            _SeenByBoth = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_NamedCreature);
            BW.Write(_MaxCreatures);
            BW.Write(_CanNameNoCreature);
            BW.Write(_NamesSpellUser);
            BW.Write(_RangeFeet);
            BW.Write(_SeenByBoth);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellNamingRules NamingRules = Params.SpellCastContext.NamingRules;
            NamingRules.NamedCreature = _NamedCreature;
            NamingRules.MaxCreatures = _MaxCreatures;
            NamingRules.CanNameNoCreature = _CanNameNoCreature;
            NamingRules.NamesSpellUser = _NamesSpellUser;
            NamingRules.CreatureRangeFeet = _RangeFeet;
            NamingRules.SeenByBoth = _SeenByBoth;
            return "Its user names a creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellNamesCreatureEffect NewEffect = new SpellNamesCreatureEffect(Params);
            NewEffect._NamedCreature = _NamedCreature;
            NewEffect._MaxCreatures = _MaxCreatures;
            NewEffect._CanNameNoCreature = _CanNameNoCreature;
            NewEffect._NamesSpellUser = _NamesSpellUser;
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._SeenByBoth = _SeenByBoth;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellNamesCreatureEffect CopyEffect = (SpellNamesCreatureEffect)Copy;
            _NamedCreature = CopyEffect._NamedCreature;
            _MaxCreatures = CopyEffect._MaxCreatures;
            _CanNameNoCreature = CopyEffect._CanNameNoCreature;
            _NamesSpellUser = CopyEffect._NamesSpellUser;
            _RangeFeet = CopyEffect._RangeFeet;
            _SeenByBoth = CopyEffect._SeenByBoth;
        }

        #region Properties

        [Category("Creature")]
        [Description("Who it can be: the spell user or an ally, an ally only, or any creature but the target.")]
        [DefaultValue(SpellNamingRules.NamedCreatures.SpellUserOrAlly)]
        public SpellNamingRules.NamedCreatures NamedCreature
        {
            get
            {
                return _NamedCreature;
            }
            set
            {
                _NamedCreature = value;
            }
        }

        [Category("Creature")]
        [Description("How many creatures its user can name.")]
        [DefaultValue(1)]
        public int MaxCreatures
        {
            get
            {
                return _MaxCreatures;
            }
            set
            {
                _MaxCreatures = value;
            }
        }

        [Category("Creature")]
        [Description("Its user can name none, as when it is protected itself anyway.")]
        [DefaultValue(false)]
        public bool CanNameNoCreature
        {
            get
            {
                return _CanNameNoCreature;
            }
            set
            {
                _CanNameNoCreature = value;
            }
        }

        [Category("Creature")]
        [Description("The spell user is named besides the creatures it chooses.")]
        [DefaultValue(false)]
        public bool NamesSpellUser
        {
            get
            {
                return _NamesSpellUser;
            }
            set
            {
                _NamesSpellUser = value;
            }
        }

        [Category("Creature")]
        [Description("How far from the spell user they can be. 0 for any distance.")]
        [DefaultValue(0)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }
            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Creature")]
        [Description("The spell user and the target must both see them.")]
        [DefaultValue(false)]
        public bool SeenByBoth
        {
            get
            {
                return _SeenByBoth;
            }
            set
            {
                _SeenByBoth = value;
            }
        }

        #endregion
    }
}
