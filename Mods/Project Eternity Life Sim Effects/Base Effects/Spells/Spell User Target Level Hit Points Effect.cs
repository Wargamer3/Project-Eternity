using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user gains temporary Hit Points equal to the level of its target, or a multiple of it, as life drained from it. Runs at the Spell Cast moment.
    public sealed class SpellUserTargetLevelHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Target Level Hit Points";

        private string _When = "Failure";
        private int _Multiplier = 1;

        public SpellUserTargetLevelHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellUserTargetLevelHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Multiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_Multiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.Target == null)
            {
                return "No target";
            }

            DamagePacket Amount = new DamagePacket();
            Amount.Flat = Math.Max(0, SpellCastContext.Target.Level * _Multiplier);
            SpellCastContext.Outcome.ListSpellUserHitPoints.Add(new SpellUserHitPointsGrant(_When, Amount, false, 1, string.Empty, false, false, true));
            return "Temporary Hit Points from the target";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserTargetLevelHitPointsEffect NewEffect = new SpellUserTargetLevelHitPointsEffect(Params);
            NewEffect._When = _When;
            NewEffect._Multiplier = _Multiplier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserTargetLevelHitPointsEffect CopyEffect = (SpellUserTargetLevelHitPointsEffect)Copy;
            _When = CopyEffect._When;
            _Multiplier = CopyEffect._Multiplier;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The degree of the attack or of the target's save it gains them on.")]
        [DefaultValue("Failure")]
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

        [Category("Hit Points")]
        [Description("2 for twice the level.")]
        [DefaultValue(1)]
        public int Multiplier
        {
            get
            {
                return _Multiplier;
            }

            set
            {
                _Multiplier = value;
            }
        }

        #endregion
    }
}
