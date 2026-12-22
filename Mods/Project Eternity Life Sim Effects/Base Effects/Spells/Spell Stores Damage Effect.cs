using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell keeps damage for later as a charge (ActiveSpell.StoredDamage), as a wheel's motes of thermal energy: added at the Spell Cast moment, or at a moment
    // of the lasting spell, at most once a turn when said, up to the spell's rank when said.
    public sealed class SpellStoresDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Stores Damage";

        private int _Amount = 1;
        private bool _OncePerTurn = false;
        private bool _MaximumIsRank = false;

        public SpellStoresDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStoresDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _OncePerTurn = BR.ReadBoolean();
            _MaximumIsRank = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_OncePerTurn);
            BW.Write(_MaximumIsRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            if (_OncePerTurn)
            {
                // Counted by the turn of the fight, at the lasting spell's moments.
                Skirmish Fight = Params.BattleContext.Fight;
                if (LastingSpell.ChargedRound == Fight.Round && LastingSpell.ChargedTurn == Fight.Turn)
                {
                    return "Already charged this turn";
                }

                LastingSpell.ChargedRound = Fight.Round;
                LastingSpell.ChargedTurn = Fight.Turn;
            }

            LastingSpell.StoredDamage += _Amount;
            if (_MaximumIsRank)
            {
                LastingSpell.StoredDamage = Math.Min(LastingSpell.StoredDamage, SpellCastContext.CastRank);
            }

            return "Stores damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStoresDamageEffect NewEffect = new SpellStoresDamageEffect(Params);

            NewEffect._Amount = _Amount;
            NewEffect._OncePerTurn = _OncePerTurn;
            NewEffect._MaximumIsRank = _MaximumIsRank;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStoresDamageEffect CopyEffect = (SpellStoresDamageEffect)Copy;

            _Amount = CopyEffect._Amount;
            _OncePerTurn = CopyEffect._OncePerTurn;
            _MaximumIsRank = CopyEffect._MaximumIsRank;
        }

        #region Properties

        [Category("Charge")]
        [Description("The damage the spell keeps.")]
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

        [Category("Charge")]
        [Description("True when the spell gains its charge at most once a turn.")]
        [DefaultValue(false)]
        public bool OncePerTurn
        {
            get
            {
                return _OncePerTurn;
            }
            set
            {
                _OncePerTurn = value;
            }
        }

        [Category("Charge")]
        [Description("True when the charge can't exceed the rank the spell was cast at.")]
        [DefaultValue(false)]
        public bool MaximumIsRank
        {
            get
            {
                return _MaximumIsRank;
            }
            set
            {
                _MaximumIsRank = value;
            }
        }

        #endregion
    }
}
