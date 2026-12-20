using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // After the attack missed, offers the character a reaction Strike against the attacker with the weapon of its stance.
    public sealed class StanceCounterstrikeOfferEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Stance Counterstrike Offer";

        private string _StancePath = "";
        private int _AttackPenalty = 0;

        public StanceCounterstrikeOfferEffect()
            : base(Name, false)
        {
        }

        public StanceCounterstrikeOfferEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
            _AttackPenalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_AttackPenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            LifeSimTargetedAttackContext TargetedAttackContext = Params.TargetedAttackContext;
            TargetedAttackContext.ReactionSequence = new StanceCounterstrike(BattleContext.Fight, BattleContext.Self, BattleContext.Opponent, _StancePath, TargetedAttackContext.UsedReaction.Name, _AttackPenalty);

            return "Counterstrike offered";
        }

        protected override BaseEffect DoCopy()
        {
            StanceCounterstrikeOfferEffect NewEffect = new StanceCounterstrikeOfferEffect(Params);

            NewEffect._StancePath = _StancePath;
            NewEffect._AttackPenalty = _AttackPenalty;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StanceCounterstrikeOfferEffect CopyEffect = (StanceCounterstrikeOfferEffect)Copy;

            _StancePath = CopyEffect._StancePath;
            _AttackPenalty = CopyEffect._AttackPenalty;
        }

        // The counterstrike the character can make once the attack has missed.
        private sealed class StanceCounterstrike : EncounterSequence
        {
            public enum Stages { OfferCounterstrike, MakeCounterstrike, WaitForCounterstrike }

            private readonly Skirmish Fight;
            private readonly PlayerCharacter Defender;
            private readonly PlayerCharacter Attacker;
            private readonly string StancePath;
            private readonly string ReactionName;
            private readonly int AttackPenalty;
            private Stages Stage;
            private EncounterDecision CounterstrikeDecision;
            private EncounterReactionStrike Counterstrike;

            public StanceCounterstrike(Skirmish Fight, PlayerCharacter Defender, PlayerCharacter Attacker, string StancePath, string ReactionName, int AttackPenalty)
            {
                this.Fight = Fight;
                this.Defender = Defender;
                this.Attacker = Attacker;
                this.StancePath = StancePath;
                this.ReactionName = ReactionName;
                this.AttackPenalty = AttackPenalty;
                Stage = Stages.OfferCounterstrike;
            }

            public override void PlayStages()
            {
                if (Stage == Stages.OfferCounterstrike)
                {
                    Weapon OfferedAttack = GetCounterstrikeWeapon();
                    if (OfferedAttack == null)
                    {
                        IsComplete = true;
                        return;
                    }

                    CounterstrikeDecision = Fight.AskCombatDecision(Defender, Attacker.Name + " misses.", "Counter with " + OfferedAttack.Name + " (-" + AttackPenalty + ")", "Decline");
                    Stage = Stages.MakeCounterstrike;
                }

                if (Stage == Stages.MakeCounterstrike)
                {
                    if (!CounterstrikeDecision.Answered)
                    {
                        return;
                    }

                    // The answer can come later: the weapon is checked again.
                    Weapon Attack = GetCounterstrikeWeapon();
                    if (CounterstrikeDecision.Accepted && Attack != null)
                    {
                        Counterstrike = Fight.Strikes.StartReactionStrike(Defender, Attacker, Attack, RandomHelper.Next(20) + 1, ReactionName, AttackPenalty, false);
                    }

                    if (Counterstrike == null)
                    {
                        IsComplete = true;
                        return;
                    }

                    Stage = Stages.WaitForCounterstrike;
                }

                if (Counterstrike.IsComplete)
                {
                    IsComplete = true;
                }
            }

            private Weapon GetCounterstrikeWeapon()
            {
                Weapon Attack = Defender.Combat.GetStanceStrikeWeapon(StancePath);
                if (Defender.CurrentHP > 0 && Attacker.CurrentHP > 0 && Attack != null && Defender.Combat.AllowsStrike(Attack)
                    && CombatFrame.Distance(Defender, Attacker) <= PracticeMath.WeaponReach(Attack) + PracticeMath.ToUnits(Defender.Combat.ReachBonusFeet)
                    && Fight.HasLineOfEffect(Defender, Attacker))
                {
                    return Attack;
                }

                return null;
            }
        }

        #region Properties

        [Category("Stance")]
        [Description("Capability path of the stance that supplies the counterstrike weapon.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Strike")]
        [Description("Penalty to the attack roll of the counterstrike.")]
        [DefaultValue(0)]
        public int AttackPenalty
        {
            get
            {
                return _AttackPenalty;
            }
            set
            {
                _AttackPenalty = value;
            }
        }

        #endregion
    }
}
