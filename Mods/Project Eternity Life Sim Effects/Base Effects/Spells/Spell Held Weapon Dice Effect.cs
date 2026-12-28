using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals dice of the size and the type of its user's attack, without what the attack adds, as a weapon that multiplies. Added at the Spell Cast moment.
    public sealed class SpellHeldWeaponDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Held Weapon Dice";

        private int _DiceCount = 4;
        private int _DiceCountPerHeighten = 1;
        private bool _Basic = true;

        public SpellHeldWeaponDiceEffect()
            : base(Name, false)
        {
        }

        public SpellHeldWeaponDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _Basic = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_Basic);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            Weapon HeldWeapon = SpellWeaponDamage.GetAttack(SpellUser, "First");
            if (HeldWeapon == null)
            {
                return "No weapon";
            }

            DamagePacket WeaponDice = new DamagePacket();
            WeaponDice.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            WeaponDice.Faces = SpellWeaponDamage.GetDamage(SpellUser, HeldWeapon)[0].Faces;
            WeaponDice.Type = HeldWeapon.DamageType;
            WeaponDice.IsMagical = true;
            WeaponDice.Basic = _Basic;
            SpellCastContext.ListDamage.Add(WeaponDice);
            return WeaponDice.Count + "d" + WeaponDice.Faces + " " + WeaponDice.Type;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHeldWeaponDiceEffect NewEffect = new SpellHeldWeaponDiceEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHeldWeaponDiceEffect CopyEffect = (SpellHeldWeaponDiceEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice at the rank of the spell.")]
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
        [Description("How many dice more for each step the spell is heightened.")]
        [DefaultValue(1)]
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

        [Category("Damage")]
        [Description("True for the damage of a basic save.")]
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

        #endregion
    }
}
