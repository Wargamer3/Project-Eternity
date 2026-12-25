using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target has a weakness, to damage of any type, to the Strikes of the spell user or of its allies that deal damage to it. Unlike extra damage, a critical hit doesn't double it.
    public sealed class SpellStrikeWeaknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Weakness";

        private const int LeastDamage = 1;

        private int _Amount = 1;
        private ActiveSpellMarkModifier.Beneficiaries _Striker = ActiveSpellMarkModifier.Beneficiaries.SpellUser;
        private bool _EndsSpell = true;

        public SpellStrikeWeaknessEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeWeaknessEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _Striker = (ActiveSpellMarkModifier.Beneficiaries)BR.ReadByte();
            _EndsSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write((byte)_Striker);
            BW.Write(_EndsSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamagePacket WeaknessDamage = new DamagePacket();
            WeaknessDamage.Flat = _Amount;
            WeaknessDamage.IsWeakness = true;
            Params.SpellCastContext.LastingSpell.ListStruckDamage.Add(new ActiveSpellStruckDamage(WeaknessDamage, _Striker, string.Empty, LeastDamage, string.Empty, false, _EndsSpell));
            return "Weakness " + _Amount + " to Strikes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeWeaknessEffect NewEffect = new SpellStrikeWeaknessEffect(Params);
            NewEffect._Amount = _Amount;
            NewEffect._Striker = _Striker;
            NewEffect._EndsSpell = _EndsSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeWeaknessEffect CopyEffect = (SpellStrikeWeaknessEffect)Copy;
            _Amount = CopyEffect._Amount;
            _Striker = CopyEffect._Striker;
            _EndsSpell = CopyEffect._EndsSpell;
        }

        #region Properties

        [Category("Weakness")]
        [Description("How much damage a Strike that hurts the target adds.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }

            set
            {
                _Amount = value;
            }
        }

        [Category("Weakness")]
        [Description("Whose Strikes the weakness counts for.")]
        [DefaultValue(ActiveSpellMarkModifier.Beneficiaries.SpellUser)]
        public ActiveSpellMarkModifier.Beneficiaries Striker
        {
            get
            {
                return _Striker;
            }

            set
            {
                _Striker = value;
            }
        }

        [Category("Weakness")]
        [Description("The spell ends for the target once a Strike used the weakness.")]
        [DefaultValue(true)]
        public bool EndsSpell
        {
            get
            {
                return _EndsSpell;
            }

            set
            {
                _EndsSpell = value;
            }
        }

        #endregion
    }
}
