using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects get a resistance equal to the rank of the spell its user casts now, until the start of the next turn of the spell user. Added at the
    // Spell User Casts Spell moment.
    public sealed class SpellResistanceOfCastRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Resistance Of Cast Rank";

        private string _DamageTypes = "Spells";

        public SpellResistanceOfCastRankEffect()
            : base(Name, false)
        {
        }

        public SpellResistanceOfCastRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.CastRankResistanceTypes = _DamageTypes;
            return "Resistance of the rank cast";
        }

        protected override BaseEffect DoCopy()
        {
            SpellResistanceOfCastRankEffect NewEffect = new SpellResistanceOfCastRankEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellResistanceOfCastRankEffect CopyEffect = (SpellResistanceOfCastRankEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Resistance")]
        [Description("The damage types, separated by |, such as Fire, or Spells for the damage of any spell.")]
        [DefaultValue("Spells")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
