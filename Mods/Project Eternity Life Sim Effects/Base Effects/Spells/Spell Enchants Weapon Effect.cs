using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast on a weapon its user chooses, and its skills act only on the Strikes made with that weapon (SpellWeaponRules). Runs at the Spell Cast moment.
    public sealed class SpellEnchantsWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Enchants Weapon";

        private SpellWeaponRules.Holders _Holder = SpellWeaponRules.Holders.SpellTarget;
        private bool _AllowsHeldWeapon = true;
        private bool _AllowsUnarmedAttacks = false;
        private bool _UnarmedNeedsFreeHand = false;
        private string _Materials = "";
        private string _WeaponGroups = "";
        private bool _EndsWhenReleased = false;
        private bool _KeepsWeaponInHand = false;

        public SpellEnchantsWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellEnchantsWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Holder = (SpellWeaponRules.Holders)BR.ReadByte();
            _AllowsHeldWeapon = BR.ReadBoolean();
            _AllowsUnarmedAttacks = BR.ReadBoolean();
            _UnarmedNeedsFreeHand = BR.ReadBoolean();
            _Materials = BR.ReadString();
            _WeaponGroups = BR.ReadString();
            _EndsWhenReleased = BR.ReadBoolean();
            _KeepsWeaponInHand = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Holder);
            BW.Write(_AllowsHeldWeapon);
            BW.Write(_AllowsUnarmedAttacks);
            BW.Write(_UnarmedNeedsFreeHand);
            BW.Write(_Materials);
            BW.Write(_WeaponGroups);
            BW.Write(_EndsWhenReleased);
            BW.Write(_KeepsWeaponInHand);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellWeaponRules WeaponRules = SpellCastContext.WeaponRules;
            WeaponRules.Holder = _Holder;
            WeaponRules.AllowsHeldWeapon = _AllowsHeldWeapon;
            WeaponRules.AllowsUnarmedAttacks = _AllowsUnarmedAttacks;
            WeaponRules.UnarmedNeedsFreeHand = _UnarmedNeedsFreeHand;
            WeaponRules.Materials = _Materials;
            WeaponRules.WeaponGroups = _WeaponGroups;
            SpellCastContext.LastingSpell.EndsWhenWeaponReleased = _EndsWhenReleased;
            SpellCastContext.LastingSpell.KeepsWeaponInHand = _KeepsWeaponInHand;
            return "Cast on a weapon";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEnchantsWeaponEffect NewEffect = new SpellEnchantsWeaponEffect(Params);
            NewEffect._Holder = _Holder;
            NewEffect._AllowsHeldWeapon = _AllowsHeldWeapon;
            NewEffect._AllowsUnarmedAttacks = _AllowsUnarmedAttacks;
            NewEffect._UnarmedNeedsFreeHand = _UnarmedNeedsFreeHand;
            NewEffect._Materials = _Materials;
            NewEffect._WeaponGroups = _WeaponGroups;
            NewEffect._EndsWhenReleased = _EndsWhenReleased;
            NewEffect._KeepsWeaponInHand = _KeepsWeaponInHand;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEnchantsWeaponEffect CopyEffect = (SpellEnchantsWeaponEffect)Copy;
            _Holder = CopyEffect._Holder;
            _AllowsHeldWeapon = CopyEffect._AllowsHeldWeapon;
            _AllowsUnarmedAttacks = CopyEffect._AllowsUnarmedAttacks;
            _UnarmedNeedsFreeHand = CopyEffect._UnarmedNeedsFreeHand;
            _Materials = CopyEffect._Materials;
            _WeaponGroups = CopyEffect._WeaponGroups;
            _EndsWhenReleased = CopyEffect._EndsWhenReleased;
            _KeepsWeaponInHand = CopyEffect._KeepsWeaponInHand;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Whose weapon the spell can be cast on: SpellTarget for that of the creature the spell targets, SpellUser for its user's own, SpellUserOrAlly for one of its user or of a creature that is not its enemy, for a spell that targets another creature.")]
        [DefaultValue(SpellWeaponRules.Holders.SpellTarget)]
        public SpellWeaponRules.Holders Holder
        {
            get
            {
                return _Holder;
            }
            set
            {
                _Holder = value;
            }
        }

        [Category("Weapon")]
        [Description("The spell can be cast on a weapon in hand.")]
        [DefaultValue(true)]
        public bool AllowsHeldWeapon
        {
            get
            {
                return _AllowsHeldWeapon;
            }
            set
            {
                _AllowsHeldWeapon = value;
            }
        }

        [Category("Weapon")]
        [Description("The spell can be cast on the unarmed attacks, which count as one weapon.")]
        [DefaultValue(false)]
        public bool AllowsUnarmedAttacks
        {
            get
            {
                return _AllowsUnarmedAttacks;
            }
            set
            {
                _AllowsUnarmedAttacks = value;
            }
        }

        [Category("Weapon")]
        [Description("The unarmed attacks can be chosen only with a hand free.")]
        [DefaultValue(false)]
        public bool UnarmedNeedsFreeHand
        {
            get
            {
                return _UnarmedNeedsFreeHand;
            }
            set
            {
                _UnarmedNeedsFreeHand = value;
            }
        }

        [Category("Weapon")]
        [Description("Materials the weapon can be made of, such as Steel, separated by |. Empty for any.")]
        [DefaultValue("")]
        public string Materials
        {
            get
            {
                return _Materials;
            }
            set
            {
                _Materials = value;
            }
        }

        [Category("Weapon")]
        [Description("Groups the weapon can belong to, such as Club, separated by |. Empty for any.")]
        [DefaultValue("")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }
            set
            {
                _WeaponGroups = value;
            }
        }

        [Category("Duration")]
        [Description("The spell ends once the weapon leaves the hand of its holder. A thrown weapon that returns does not end it.")]
        [DefaultValue(false)]
        public bool EndsWhenReleased
        {
            get
            {
                return _EndsWhenReleased;
            }
            set
            {
                _EndsWhenReleased = value;
            }
        }

        [Category("Weapon")]
        [Description("Nothing can make the holder drop the weapon while the spell lasts.")]
        [DefaultValue(false)]
        public bool KeepsWeaponInHand
        {
            get
            {
                return _KeepsWeaponInHand;
            }
            set
            {
                _KeepsWeaponInHand = value;
            }
        }

        #endregion
    }
}
