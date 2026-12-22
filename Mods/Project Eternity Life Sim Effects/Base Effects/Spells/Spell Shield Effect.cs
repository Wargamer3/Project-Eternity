using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell gives the creatures it affects a shield, as a shield of force, of fire or of bone: raised, it adds its bonus to AC, and Shield Block uses its
    // Hardness; with Hit Points it takes what gets through and is destroyed at 0 (SpellShield, ShieldBlock). Added at the Spell Cast moment; at a higher rank, a
    // later activation with a Spell Cast Rank requirement describes the shield again.
    public sealed class SpellShieldEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shield";

        private int _RaisedBonus = 1;
        private int _Hardness = 5;
        private int _HardnessPerHeighten = 0;
        private bool _HasHitPoints = false;
        private int _HitPoints = 0;
        private int _HitPointsPerHeighten = 0;
        private string _ImmuneDamageTypes = "";
        private string _HardierAgainstTypes = "";
        private int _HardierAgainstBonus = 0;
        private string _HalvedAgainstTrait = "";
        private bool _BlocksMagicalDamage = false;
        private bool _RaisedOnCast = false;
        private bool _RaisedOnSustain = false;
        private bool _RecreatedOnSustain = false;
        private bool _EndsSpellOnBlock = false;
        private int _RecastDelayRounds = 0;
        private int _RetaliationDiceCount = 0;
        private int _RetaliationDiceFaces = 6;
        private int _RetaliationDicePerHeighten = 0;
        private string _RetaliationDamageType = "";
        private string _RetaliationSave = "";
        private bool _RetaliatesOnlyAdjacentOrUnarmed = false;
        private int _RetaliationWithinFeet = 0;

        public SpellShieldEffect()
            : base(Name, false)
        {
        }

        public SpellShieldEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RaisedBonus = BR.ReadInt32();
            _Hardness = BR.ReadInt32();
            _HardnessPerHeighten = BR.ReadInt32();
            _HasHitPoints = BR.ReadBoolean();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _ImmuneDamageTypes = BR.ReadString();
            _HardierAgainstTypes = BR.ReadString();
            _HardierAgainstBonus = BR.ReadInt32();
            _HalvedAgainstTrait = BR.ReadString();
            _BlocksMagicalDamage = BR.ReadBoolean();
            _RaisedOnCast = BR.ReadBoolean();
            _RaisedOnSustain = BR.ReadBoolean();
            _RecreatedOnSustain = BR.ReadBoolean();
            _EndsSpellOnBlock = BR.ReadBoolean();
            _RecastDelayRounds = BR.ReadInt32();
            _RetaliationDiceCount = BR.ReadInt32();
            _RetaliationDiceFaces = BR.ReadInt32();
            _RetaliationDicePerHeighten = BR.ReadInt32();
            _RetaliationDamageType = BR.ReadString();
            _RetaliationSave = BR.ReadString();
            _RetaliatesOnlyAdjacentOrUnarmed = BR.ReadBoolean();
            _RetaliationWithinFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RaisedBonus);
            BW.Write(_Hardness);
            BW.Write(_HardnessPerHeighten);
            BW.Write(_HasHitPoints);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_ImmuneDamageTypes);
            BW.Write(_HardierAgainstTypes);
            BW.Write(_HardierAgainstBonus);
            BW.Write(_HalvedAgainstTrait);
            BW.Write(_BlocksMagicalDamage);
            BW.Write(_RaisedOnCast);
            BW.Write(_RaisedOnSustain);
            BW.Write(_RecreatedOnSustain);
            BW.Write(_EndsSpellOnBlock);
            BW.Write(_RecastDelayRounds);
            BW.Write(_RetaliationDiceCount);
            BW.Write(_RetaliationDiceFaces);
            BW.Write(_RetaliationDicePerHeighten);
            BW.Write(_RetaliationDamageType);
            BW.Write(_RetaliationSave);
            BW.Write(_RetaliatesOnlyAdjacentOrUnarmed);
            BW.Write(_RetaliationWithinFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellShield Shield = SpellCastContext.Shield;
            Shield.Clear();
            Shield.IsRequested = true;
            Shield.RaisedBonus = _RaisedBonus;
            Shield.Hardness = _Hardness + _HardnessPerHeighten * SpellCastContext.HeightenSteps;
            Shield.HasHitPoints = _HasHitPoints;
            Shield.MaxHitPoints = _HitPoints + _HitPointsPerHeighten * SpellCastContext.HeightenSteps;
            Shield.HitPoints = Shield.MaxHitPoints;
            Shield.ImmuneDamageTypes = _ImmuneDamageTypes;
            Shield.HardierAgainstTypes = _HardierAgainstTypes;
            Shield.HardierAgainstBonus = _HardierAgainstBonus;
            Shield.HalvedAgainstTrait = _HalvedAgainstTrait;
            Shield.BlocksMagicalDamage = _BlocksMagicalDamage;
            Shield.RaisedOnCast = _RaisedOnCast;
            Shield.RaisedOnSustain = _RaisedOnSustain;
            Shield.RecreatedOnSustain = _RecreatedOnSustain;
            Shield.EndsSpellOnBlock = _EndsSpellOnBlock;
            Shield.RecastDelayRounds = _RecastDelayRounds;
            Shield.RetaliationSave = _RetaliationSave;
            Shield.RetaliatesOnlyAdjacentOrUnarmed = _RetaliatesOnlyAdjacentOrUnarmed;
            Shield.RetaliationWithinFeet = _RetaliationWithinFeet;
            if (_RetaliationDiceCount > 0)
            {
                DamagePacket Retaliation = new DamagePacket();
                Retaliation.Count = _RetaliationDiceCount + _RetaliationDicePerHeighten * SpellCastContext.HeightenSteps;
                Retaliation.Faces = _RetaliationDiceFaces;
                Retaliation.Type = _RetaliationDamageType;
                Retaliation.IsMagical = true;
                Shield.ListRetaliation.Add(Retaliation);
            }

            return "Shield";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShieldEffect NewEffect = new SpellShieldEffect(Params);

            NewEffect._RaisedBonus = _RaisedBonus;
            NewEffect._Hardness = _Hardness;
            NewEffect._HardnessPerHeighten = _HardnessPerHeighten;
            NewEffect._HasHitPoints = _HasHitPoints;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._ImmuneDamageTypes = _ImmuneDamageTypes;
            NewEffect._HardierAgainstTypes = _HardierAgainstTypes;
            NewEffect._HardierAgainstBonus = _HardierAgainstBonus;
            NewEffect._HalvedAgainstTrait = _HalvedAgainstTrait;
            NewEffect._BlocksMagicalDamage = _BlocksMagicalDamage;
            NewEffect._RaisedOnCast = _RaisedOnCast;
            NewEffect._RaisedOnSustain = _RaisedOnSustain;
            NewEffect._RecreatedOnSustain = _RecreatedOnSustain;
            NewEffect._EndsSpellOnBlock = _EndsSpellOnBlock;
            NewEffect._RecastDelayRounds = _RecastDelayRounds;
            NewEffect._RetaliationDiceCount = _RetaliationDiceCount;
            NewEffect._RetaliationDiceFaces = _RetaliationDiceFaces;
            NewEffect._RetaliationDicePerHeighten = _RetaliationDicePerHeighten;
            NewEffect._RetaliationDamageType = _RetaliationDamageType;
            NewEffect._RetaliationSave = _RetaliationSave;
            NewEffect._RetaliatesOnlyAdjacentOrUnarmed = _RetaliatesOnlyAdjacentOrUnarmed;
            NewEffect._RetaliationWithinFeet = _RetaliationWithinFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShieldEffect CopyEffect = (SpellShieldEffect)Copy;

            _RaisedBonus = CopyEffect._RaisedBonus;
            _Hardness = CopyEffect._Hardness;
            _HardnessPerHeighten = CopyEffect._HardnessPerHeighten;
            _HasHitPoints = CopyEffect._HasHitPoints;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _ImmuneDamageTypes = CopyEffect._ImmuneDamageTypes;
            _HardierAgainstTypes = CopyEffect._HardierAgainstTypes;
            _HardierAgainstBonus = CopyEffect._HardierAgainstBonus;
            _HalvedAgainstTrait = CopyEffect._HalvedAgainstTrait;
            _BlocksMagicalDamage = CopyEffect._BlocksMagicalDamage;
            _RaisedOnCast = CopyEffect._RaisedOnCast;
            _RaisedOnSustain = CopyEffect._RaisedOnSustain;
            _RecreatedOnSustain = CopyEffect._RecreatedOnSustain;
            _EndsSpellOnBlock = CopyEffect._EndsSpellOnBlock;
            _RecastDelayRounds = CopyEffect._RecastDelayRounds;
            _RetaliationDiceCount = CopyEffect._RetaliationDiceCount;
            _RetaliationDiceFaces = CopyEffect._RetaliationDiceFaces;
            _RetaliationDicePerHeighten = CopyEffect._RetaliationDicePerHeighten;
            _RetaliationDamageType = CopyEffect._RetaliationDamageType;
            _RetaliationSave = CopyEffect._RetaliationSave;
            _RetaliatesOnlyAdjacentOrUnarmed = CopyEffect._RetaliatesOnlyAdjacentOrUnarmed;
            _RetaliationWithinFeet = CopyEffect._RetaliationWithinFeet;
        }

        #region Properties

        [Category("Shield")]
        [Description("The circumstance bonus to AC the raised shield gives.")]
        [DefaultValue(1)]
        public int RaisedBonus
        {
            get
            {
                return _RaisedBonus;
            }
            set
            {
                _RaisedBonus = value;
            }
        }

        [Category("Shield")]
        [Description("The Hardness of the shield.")]
        [DefaultValue(5)]
        public int Hardness
        {
            get
            {
                return _Hardness;
            }
            set
            {
                _Hardness = value;
            }
        }

        [Category("Shield")]
        [Description("The Hardness the shield gains for each step the spell is heightened.")]
        [DefaultValue(0)]
        public int HardnessPerHeighten
        {
            get
            {
                return _HardnessPerHeighten;
            }
            set
            {
                _HardnessPerHeighten = value;
            }
        }

        [Category("Shield")]
        [Description("True when the shield has Hit Points of its own, without a Broken Threshold, and is destroyed at 0.")]
        [DefaultValue(false)]
        public bool HasHitPoints
        {
            get
            {
                return _HasHitPoints;
            }
            set
            {
                _HasHitPoints = value;
            }
        }

        [Category("Shield")]
        [Description("The Hit Points of the shield.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }
            set
            {
                _HitPoints = value;
            }
        }

        [Category("Shield")]
        [Description("The Hit Points the shield gains for each step the spell is heightened.")]
        [DefaultValue(0)]
        public int HitPointsPerHeighten
        {
            get
            {
                return _HitPointsPerHeighten;
            }
            set
            {
                _HitPointsPerHeighten = value;
            }
        }

        [Category("Shield")]
        [Description("The damage types, separated by |, the shield takes no damage from, as Fire.")]
        [DefaultValue("")]
        public string ImmuneDamageTypes
        {
            get
            {
                return _ImmuneDamageTypes;
            }
            set
            {
                _ImmuneDamageTypes = value;
            }
        }

        [Category("Shield")]
        [Description("The damage types, separated by |, the shield's Hardness is higher against, as Piercing|Slashing.")]
        [DefaultValue("")]
        public string HardierAgainstTypes
        {
            get
            {
                return _HardierAgainstTypes;
            }
            set
            {
                _HardierAgainstTypes = value;
            }
        }

        [Category("Shield")]
        [Description("How much higher the Hardness is against those types.")]
        [DefaultValue(0)]
        public int HardierAgainstBonus
        {
            get
            {
                return _HardierAgainstBonus;
            }
            set
            {
                _HardierAgainstBonus = value;
            }
        }

        [Category("Shield")]
        [Description("The trait of an effect the shield's Hardness is halved against, as Water. Empty for none.")]
        [DefaultValue("")]
        public string HalvedAgainstTrait
        {
            get
            {
                return _HalvedAgainstTrait;
            }
            set
            {
                _HalvedAgainstTrait = value;
            }
        }

        [Category("Shield")]
        [Description("True when the shield blocks the damage of any spell or magical effect, not only the physical damage of an attack.")]
        [DefaultValue(false)]
        public bool BlocksMagicalDamage
        {
            get
            {
                return _BlocksMagicalDamage;
            }
            set
            {
                _BlocksMagicalDamage = value;
            }
        }

        [Category("Shield")]
        [Description("True when casting the spell counts as Raising the Shield for the creatures it affects.")]
        [DefaultValue(false)]
        public bool RaisedOnCast
        {
            get
            {
                return _RaisedOnCast;
            }
            set
            {
                _RaisedOnCast = value;
            }
        }

        [Category("Shield")]
        [Description("True when Sustaining the spell raises the shield again.")]
        [DefaultValue(false)]
        public bool RaisedOnSustain
        {
            get
            {
                return _RaisedOnSustain;
            }
            set
            {
                _RaisedOnSustain = value;
            }
        }

        [Category("Shield")]
        [Description("True when a destroyed shield comes back whole when the spell is Sustained; the spell doesn't end with it.")]
        [DefaultValue(false)]
        public bool RecreatedOnSustain
        {
            get
            {
                return _RecreatedOnSustain;
            }
            set
            {
                _RecreatedOnSustain = value;
            }
        }

        [Category("Shield")]
        [Description("True when the spell ends once the shield blocks.")]
        [DefaultValue(false)]
        public bool EndsSpellOnBlock
        {
            get
            {
                return _EndsSpellOnBlock;
            }
            set
            {
                _EndsSpellOnBlock = value;
            }
        }

        [Category("Shield")]
        [Description("After the shield blocked and the spell ended, the rounds before its user can cast it again: 100 for 10 minutes.")]
        [DefaultValue(0)]
        public int RecastDelayRounds
        {
            get
            {
                return _RecastDelayRounds;
            }
            set
            {
                _RecastDelayRounds = value;
            }
        }

        [Category("Retaliation")]
        [Description("The dice of damage the shield deals the attacker when it blocks. 0 for none.")]
        [DefaultValue(0)]
        public int RetaliationDiceCount
        {
            get
            {
                return _RetaliationDiceCount;
            }
            set
            {
                _RetaliationDiceCount = value;
            }
        }

        [Category("Retaliation")]
        [Description("The faces of those dice.")]
        [DefaultValue(6)]
        public int RetaliationDiceFaces
        {
            get
            {
                return _RetaliationDiceFaces;
            }
            set
            {
                _RetaliationDiceFaces = value;
            }
        }

        [Category("Retaliation")]
        [Description("The dice the damage gains for each step the spell is heightened.")]
        [DefaultValue(0)]
        public int RetaliationDicePerHeighten
        {
            get
            {
                return _RetaliationDicePerHeighten;
            }
            set
            {
                _RetaliationDicePerHeighten = value;
            }
        }

        [Category("Retaliation")]
        [Description("The type of that damage, as Fire.")]
        [DefaultValue("")]
        public string RetaliationDamageType
        {
            get
            {
                return _RetaliationDamageType;
            }
            set
            {
                _RetaliationDamageType = value;
            }
        }

        [Category("Retaliation")]
        [Description("The basic save the attacker makes against it, as Reflex. Empty for none.")]
        [DefaultValue("")]
        public string RetaliationSave
        {
            get
            {
                return _RetaliationSave;
            }
            set
            {
                _RetaliationSave = value;
            }
        }

        [Category("Retaliation")]
        [Description("True when only a melee attack that is unarmed or made by an adjacent attacker is answered.")]
        [DefaultValue(false)]
        public bool RetaliatesOnlyAdjacentOrUnarmed
        {
            get
            {
                return _RetaliatesOnlyAdjacentOrUnarmed;
            }
            set
            {
                _RetaliatesOnlyAdjacentOrUnarmed = value;
            }
        }

        [Category("Retaliation")]
        [Description("Only an attacker within this distance is answered. 0 for any distance.")]
        [DefaultValue(0)]
        public int RetaliationWithinFeet
        {
            get
            {
                return _RetaliationWithinFeet;
            }
            set
            {
                _RetaliationWithinFeet = value;
            }
        }

        #endregion
    }
}
