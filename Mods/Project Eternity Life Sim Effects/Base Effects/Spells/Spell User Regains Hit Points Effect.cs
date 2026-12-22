using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save or the spell attack, the spell user regains Hit Points, as many as the target lost to the spell divided, as one that feeds on the
    // target's fear (SpellUserHitPointsGrant). Added at the Spell Cast moment.
    public sealed class SpellUserRegainsHitPointsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Regains Hit Points";

        private string _When = "Failure|CriticalFailure";
        private int _LostHitPointsDivisor = 2;

        public SpellUserRegainsHitPointsEffect()
            : base(Name, false)
        {
        }

        public SpellUserRegainsHitPointsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _LostHitPointsDivisor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_LostHitPointsDivisor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListSpellUserHitPoints.Add(new SpellUserHitPointsGrant(_When, new DamagePacket(), true, _LostHitPointsDivisor, "", false, false, false));

            return "Spell user regains Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserRegainsHitPointsEffect NewEffect = new SpellUserRegainsHitPointsEffect(Params);

            NewEffect._When = _When;
            NewEffect._LostHitPointsDivisor = _LostHitPointsDivisor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserRegainsHitPointsEffect CopyEffect = (SpellUserRegainsHitPointsEffect)Copy;

            _When = CopyEffect._When;
            _LostHitPointsDivisor = CopyEffect._LostHitPointsDivisor;
        }

        #region Properties

        [Category("Hit Points")]
        [Description("The degrees, separated by |, as Failure|CriticalFailure.")]
        [DefaultValue("Failure|CriticalFailure")]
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
        [Description("The Hit Points the target lost are divided by it, rounded down: 2 for half of them.")]
        [DefaultValue(2)]
        public int LostHitPointsDivisor
        {
            get
            {
                return _LostHitPointsDivisor;
            }
            set
            {
                _LostHitPointsDivisor = value;
            }
        }

        #endregion
    }
}
