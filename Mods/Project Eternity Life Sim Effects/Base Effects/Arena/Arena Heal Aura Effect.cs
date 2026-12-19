using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Heals the allies around the wearer at each aura pulse, as a Nurse does.
    public sealed class ArenaHealAuraEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Arena Heal Aura";

        private float _RadiusMeters = 6f;
        private int _HitPoints = 4;

        public ArenaHealAuraEffect()
            : base(Name, false)
        {
        }

        public ArenaHealAuraEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RadiusMeters = BR.ReadSingle();
            _HitPoints = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RadiusMeters);
            BW.Write(_HitPoints);
        }

        public override bool CanActivate()
        {
            return Params.ArenaContext.Match != null;
        }

        protected override string DoExecuteEffect()
        {
            foreach (ArenaFighter Ally in ArenaAura.GetAlliesInRadius(Params.ArenaContext.Match, Params.BattleContext.Self, _RadiusMeters))
            {
                Ally.Character.CurrentHP = Math.Min(Ally.Character.MaxHP, Ally.Character.CurrentHP + _HitPoints);
            }

            return "Heal aura +" + _HitPoints;
        }

        protected override BaseEffect DoCopy()
        {
            ArenaHealAuraEffect NewEffect = new ArenaHealAuraEffect(Params);

            NewEffect._RadiusMeters = _RadiusMeters;
            NewEffect._HitPoints = _HitPoints;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ArenaHealAuraEffect CopyEffect = (ArenaHealAuraEffect)Copy;

            _RadiusMeters = CopyEffect._RadiusMeters;
            _HitPoints = CopyEffect._HitPoints;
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
        [Description("Hit points each ally around the wearer gets back at each aura pulse.")]
        [DefaultValue(4)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }
            set
            {
                _HitPoints = value;
            }
        }

        #endregion
    }
}
