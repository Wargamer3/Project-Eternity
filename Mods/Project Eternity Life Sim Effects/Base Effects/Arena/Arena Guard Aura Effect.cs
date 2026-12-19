using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lowers the damage the allies around the wearer take, as a Knight does.
    public sealed class ArenaGuardAuraEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Arena Guard Aura";

        private float _RadiusMeters = 6f;
        private int _DamageReduction = 5;

        public ArenaGuardAuraEffect()
            : base(Name, false)
        {
        }

        public ArenaGuardAuraEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RadiusMeters = BR.ReadSingle();
            _DamageReduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RadiusMeters);
            BW.Write(_DamageReduction);
        }

        public override bool CanActivate()
        {
            return Params.ArenaContext.Match != null;
        }

        protected override string DoExecuteEffect()
        {
            foreach (ArenaFighter Ally in ArenaAura.GetAlliesInRadius(Params.ArenaContext.Match, Params.BattleContext.Self, _RadiusMeters))
            {
                Ally.AuraDamageReduction = Math.Max(Ally.AuraDamageReduction, _DamageReduction);
            }

            return "Guard aura -" + _DamageReduction;
        }

        protected override BaseEffect DoCopy()
        {
            ArenaGuardAuraEffect NewEffect = new ArenaGuardAuraEffect(Params);

            NewEffect._RadiusMeters = _RadiusMeters;
            NewEffect._DamageReduction = _DamageReduction;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ArenaGuardAuraEffect CopyEffect = (ArenaGuardAuraEffect)Copy;

            _RadiusMeters = CopyEffect._RadiusMeters;
            _DamageReduction = CopyEffect._DamageReduction;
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
        [Description("Damage removed from each blow the allies around the wearer take, until the next aura pulse.")]
        [DefaultValue(5)]
        public int DamageReduction
        {
            get
            {
                return _DamageReduction;
            }
            set
            {
                _DamageReduction = value;
            }
        }

        #endregion
    }
}
