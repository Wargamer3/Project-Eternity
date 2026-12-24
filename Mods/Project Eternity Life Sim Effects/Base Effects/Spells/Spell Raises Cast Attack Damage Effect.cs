using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells its user casts with an attack roll deal more damage, of the type they already deal, on some results of the attack. Runs at the Spell User Casts Spell moment.
    public sealed class SpellRaisesCastAttackDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Cast Attack Damage";

        private int _Amount = 2;
        private string _When = "NotCriticalFailure";

        public SpellRaisesCastAttackDamageEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesCastAttackDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext CastingSpellContext = Params.SpellCastContext.CastingSpellContext;
            if (CastingSpellContext.Defense != Spell.Defenses.AC || CastingSpellContext.ListDamage.Count == 0)
            {
                return "No attack to add damage to";
            }

            DamagePacket AddedDamage = new DamagePacket();
            AddedDamage.Flat = _Amount;
            AddedDamage.Type = CastingSpellContext.ListDamage[0].Type;
            AddedDamage.When = _When;
            CastingSpellContext.ListDamage.Add(AddedDamage);
            return _Amount + " more damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesCastAttackDamageEffect NewEffect = new SpellRaisesCastAttackDamageEffect(Params);
            NewEffect._Amount = _Amount;
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesCastAttackDamageEffect CopyEffect = (SpellRaisesCastAttackDamageEffect)Copy;
            _Amount = CopyEffect._Amount;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Damage")]
        [Description("Damage added to the spell.")]
        [DefaultValue(2)]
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

        [Category("Damage")]
        [Description("Results of the attack the damage is dealt on, such as Hit or NotCriticalFailure.")]
        [DefaultValue("NotCriticalFailure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
