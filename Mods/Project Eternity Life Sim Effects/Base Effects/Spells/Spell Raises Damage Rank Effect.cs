using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage the spell deals and the Hit Points it restores as it is cast are those of a higher rank. The rest of the spell keeps its own. Added at the Shapes Spell
    // moment, by a lasting spell whose target casts another one.
    public sealed class SpellRaisesDamageRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Damage Rank";

        private int _Ranks = 1;

        public SpellRaisesDamageRankEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesDamageRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Ranks = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Ranks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.AddedDamageRanks = _Ranks;
            return _Ranks + " more ranks of damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesDamageRankEffect NewEffect = new SpellRaisesDamageRankEffect(Params);
            NewEffect._Ranks = _Ranks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesDamageRankEffect CopyEffect = (SpellRaisesDamageRankEffect)Copy;
            _Ranks = CopyEffect._Ranks;
        }

        #region Properties

        [Category("Rank")]
        [Description("How many ranks higher.")]
        [DefaultValue(1)]
        public int Ranks
        {
            get
            {
                return _Ranks;
            }

            set
            {
                _Ranks = value;
            }
        }

        #endregion
    }
}
