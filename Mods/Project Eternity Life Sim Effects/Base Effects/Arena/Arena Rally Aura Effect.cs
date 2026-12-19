using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Raises the damage the allies around the wearer deal, as a Bard does.
    public sealed class ArenaRallyAuraEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Arena Rally Aura";

        private float _RadiusMeters = 6f;
        private int _DamageBonus = 5;

        public ArenaRallyAuraEffect()
            : base(Name, false)
        {
        }

        public ArenaRallyAuraEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RadiusMeters = BR.ReadSingle();
            _DamageBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RadiusMeters);
            BW.Write(_DamageBonus);
        }

        public override bool CanActivate()
        {
            return Params.ArenaContext.Match != null;
        }

        protected override string DoExecuteEffect()
        {
            foreach (ArenaFighter Ally in ArenaAura.GetAlliesInRadius(Params.ArenaContext.Match, Params.BattleContext.Self, _RadiusMeters))
            {
                Ally.AuraDamageBonus = Math.Max(Ally.AuraDamageBonus, _DamageBonus);
            }

            return "Rally aura +" + _DamageBonus;
        }

        protected override BaseEffect DoCopy()
        {
            ArenaRallyAuraEffect NewEffect = new ArenaRallyAuraEffect(Params);

            NewEffect._RadiusMeters = _RadiusMeters;
            NewEffect._DamageBonus = _DamageBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ArenaRallyAuraEffect CopyEffect = (ArenaRallyAuraEffect)Copy;

            _RadiusMeters = CopyEffect._RadiusMeters;
            _DamageBonus = CopyEffect._DamageBonus;
        }

        #region Properties

        [Category("Aura")]
        [Description("How far from the wearer the aura reaches, in meters.")]
        [DefaultValue(6f)]
        public float RadiusMeters
        {
            get
            {
                return _RadiusMeters;
            }
            set
            {
                _RadiusMeters = value;
            }
        }

        [Category("Aura")]
        [Description("Damage added to each blow the allies around the wearer deal, until the next aura pulse.")]
        [DefaultValue(5)]
        public int DamageBonus
        {
            get
            {
                return _DamageBonus;
            }
            set
            {
                _DamageBonus = value;
            }
        }

        #endregion
    }
}
