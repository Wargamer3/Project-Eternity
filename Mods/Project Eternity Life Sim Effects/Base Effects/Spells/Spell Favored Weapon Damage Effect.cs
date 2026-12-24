using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage of the type of the favored weapon of its user's deity, any of them for a weapon with several, or of another type when that one harms the target more. A user without a
    // deity, or whose deity favors no weapon, deals the other type.
    public sealed class SpellFavoredWeaponDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Favored Weapon Damage";

        private int _DiceCount = 4;
        private int _DicePerHeighten = 1;
        private int _DiceFaces = 10;
        private string _OtherType = "Spirit";

        public SpellFavoredWeaponDamageEffect()
            : base(Name, false)
        {
        }

        public SpellFavoredWeaponDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DicePerHeighten = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _OtherType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DicePerHeighten);
            BW.Write(_DiceFaces);
            BW.Write(_OtherType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Dice = _DiceCount + _DicePerHeighten * SpellCastContext.HeightenSteps;
            string DamageType = GetDamageType(Dice * (_DiceFaces + 1) / 2);
            DamagePacket WeaponDamage = new DamagePacket();
            WeaponDamage.Count = Dice;
            WeaponDamage.Faces = _DiceFaces;
            WeaponDamage.Type = DamageType;
            WeaponDamage.IsMagical = true;
            SpellCastContext.ListDamage.Add(WeaponDamage);
            return Dice + "d" + _DiceFaces + " " + DamageType;
        }

        private string GetDamageType(int AverageDamage)
        {
            PlayerCharacter Target = Params.BattleContext.Opponent;
            string BestType = _OtherType;
            int MostDamage = LifeSimCombatOperations.GetDamageAfterResistance(Target, _OtherType, AverageDamage);
            foreach (string WeaponType in GetFavoredTypes(Params.SpellCastContext.LastingSpell.SpellUser))
            {
                int TypeDamage = LifeSimCombatOperations.GetDamageAfterResistance(Target, WeaponType, AverageDamage);
                if (TypeDamage >= MostDamage)
                {
                    MostDamage = TypeDamage;
                    BestType = WeaponType;
                }
            }

            return BestType;
        }

        private static List<string> GetFavoredTypes(PlayerCharacter SpellUser)
        {
            List<string> ListType = new List<string>();
            foreach (string FavoriteWeapon in SpellUser.Deity.DevoteeBenefits.ListFavoriteWeapon)
            {
                // An attack of the body, as Jaws, is told by its name.
                string WeaponPath = GearCatalog.FindPath(GearCatalog.GearKinds.Weapon, FavoriteWeapon);
                if (WeaponPath.Length > 0)
                {
                    Weapon FavoredWeapon = new Weapon(WeaponPath, null);
                    ListType.Add(FavoredWeapon.DamageType);
                    ListType.AddRange(PracticeMath.GetVersatileTypes(SpellUser, FavoredWeapon));
                }
            }

            return ListType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellFavoredWeaponDamageEffect NewEffect = new SpellFavoredWeaponDamageEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DicePerHeighten = _DicePerHeighten;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._OtherType = _OtherType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFavoredWeaponDamageEffect CopyEffect = (SpellFavoredWeaponDamageEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DicePerHeighten = CopyEffect._DicePerHeighten;
            _DiceFaces = CopyEffect._DiceFaces;
            _OtherType = CopyEffect._OtherType;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice.")]
        [DefaultValue(4)]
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
        [Description("Dice added for each heightening of the spell.")]
        [DefaultValue(1)]
        public int DicePerHeighten
        {
            get
            {
                return _DicePerHeighten;
            }
            set
            {
                _DicePerHeighten = value;
            }
        }

        [Category("Damage")]
        [Description("The faces of the dice.")]
        [DefaultValue(10)]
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
        [Description("The type dealt instead when it harms the target more.")]
        [DefaultValue("Spirit")]
        public string OtherType
        {
            get
            {
                return _OtherType;
            }
            set
            {
                _OtherType = value;
            }
        }

        #endregion
    }
}
