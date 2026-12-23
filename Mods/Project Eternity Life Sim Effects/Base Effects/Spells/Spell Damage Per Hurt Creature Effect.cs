using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the moment counts once for each different creature the opponent damaged in its turn, as regret for its violence. Added after the Spell Damage effect.
    public sealed class SpellDamagePerHurtCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Per Hurt Creature";

        private int _Maximum = 4;

        public SpellDamagePerHurtCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellDamagePerHurtCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Maximum = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Maximum);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int CreatureCount = 0;
            if (Params.BattleContext.Opponent != null)
            {
                CreatureCount = Math.Min(_Maximum, Params.BattleContext.Opponent.Combat.ListHurtThisTurn.Count);
            }

            foreach (DamagePacket CountedDamage in Params.SpellCastContext.ListDamage)
            {
                CountedDamage.Count *= CreatureCount;
                CountedDamage.Flat *= CreatureCount;
            }

            return "Damage for each creature it hurt";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamagePerHurtCreatureEffect NewEffect = new SpellDamagePerHurtCreatureEffect(Params);
            NewEffect._Maximum = _Maximum;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamagePerHurtCreatureEffect CopyEffect = (SpellDamagePerHurtCreatureEffect)Copy;
            _Maximum = CopyEffect._Maximum;
        }

        #region Properties

        [Category("Damage")]
        [Description("The most creatures that count.")]
        [DefaultValue(4)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        #endregion
    }
}
