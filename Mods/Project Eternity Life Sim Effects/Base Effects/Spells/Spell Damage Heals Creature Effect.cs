using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature the spell user chooses near the one the spell hurt regains a part of the damage it dealt, as a spirit that carries life from a foe to a friend. Added at the
    // Spell Cast moment.
    public sealed class SpellDamageHealsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Heals Creature";

        private int _Divisor = 2;
        private int _DistanceFeet = 30;

        public SpellDamageHealsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellDamageHealsCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Divisor = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Divisor);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellDamageHealingFollowUp(_Divisor, _DistanceFeet));
            return "Heals with its damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageHealsCreatureEffect NewEffect = new SpellDamageHealsCreatureEffect(Params);
            NewEffect._Divisor = _Divisor;
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageHealsCreatureEffect CopyEffect = (SpellDamageHealsCreatureEffect)Copy;
            _Divisor = CopyEffect._Divisor;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Healing")]
        [Description("The damage dealt is divided by it, rounded down: 2 for half of it.")]
        [DefaultValue(2)]
        public int Divisor
        {
            get
            {
                return _Divisor;
            }

            set
            {
                _Divisor = value;
            }
        }

        [Category("Healing")]
        [Description("How far from the hurt creature the healed one can stand, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
