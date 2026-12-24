using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the Strike fails, and does not critically fail, it deals what a hit would, without any of its dice: a hit with its own weapon, or with the other of the two melee
    // weapons its attacker wields. Runs at the Before Strike Roll moment.
    public sealed class StrikeFailureFlatDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Failure Flat Damage";

        private bool _FromOtherWeapon = false;

        public StrikeFailureFlatDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeFailureFlatDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FromOtherWeapon = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_FromOtherWeapon);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.CombatEncounter != null && Params.BattleContext.Opponent != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Striker = Params.BattleContext.Self;
            PlayerCharacter StruckCreature = Params.BattleContext.Opponent;
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (_FromOtherWeapon)
            {
                foreach (Weapon PairedWeapon in WeaponGrip.GetMeleePair(Striker))
                {
                    if (PairedWeapon != Roll.Weapon)
                    {
                        PairedWeapon.EnsureTraits();
                        AddFlatDamage(Striker, StruckCreature, PairedWeapon, Roll);
                    }
                }
            }
            else
            {
                AddFlatDamage(Striker, StruckCreature, Roll.Weapon, Roll);
            }

            // The hit was a roll of its own.
            Params.BattleContext.Self = Striker;
            Params.BattleContext.Opponent = StruckCreature;
            Params.BattleContext.Roll = Roll;
            return "Grazes on a failure";
        }

        private static void AddFlatDamage(PlayerCharacter Striker, PlayerCharacter StruckCreature, Weapon HitWeapon, StrikeRoll Roll)
        {
            Roll.ListFailureDamage.AddRange(Striker.Combat.CombatEncounter.Fight.Strikes.GetFlatHitDamage(Striker, StruckCreature, HitWeapon));
        }

        protected override BaseEffect DoCopy()
        {
            StrikeFailureFlatDamageEffect NewEffect = new StrikeFailureFlatDamageEffect(Params);
            NewEffect._FromOtherWeapon = _FromOtherWeapon;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeFailureFlatDamageEffect CopyEffect = (StrikeFailureFlatDamageEffect)Copy;
            _FromOtherWeapon = CopyEffect._FromOtherWeapon;
        }

        #region Properties

        [Category("Damage")]
        [Description("True when the damage is that of a hit with the other of the two melee weapons the attacker wields.")]
        [DefaultValue(false)]
        public bool FromOtherWeapon
        {
            get
            {
                return _FromOtherWeapon;
            }
            set
            {
                _FromOtherWeapon = value;
            }
        }

        #endregion
    }
}
