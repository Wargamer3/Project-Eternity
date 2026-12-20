using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DealDamagePercentOfMaxHPEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Deal Damage Percent Of Max HP";
        private const int KillPoints = 100;
        private const int HitPointsPerEffectiveness = 5;
        private const int MinimumTargetPoints = 81;

        private int _Percent = 50;

        public DealDamagePercentOfMaxHPEffect()
            : base(Name, false)
        {
        }

        public DealDamagePercentOfMaxHPEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (ExpectedCreatureState == null || Preview.SpellContext == null)
            {
                return false;
            }

            int Damage = DealDamageEffect.GetSpellDamage(ExpectedCreatureState.MaxHP * _Percent / 100, Preview.SpellDamageReduction);
            bool Survives = Damage < ExpectedCreatureState.HP;
            ExpectedCreatureState.HP = Math.Max(0, ExpectedCreatureState.HP - Damage);

            int Points = KillPoints;
            if (Survives)
            {
                Points = (Preview.SpellUserPreferences.SpellEffectiveness - 1) * HitPointsPerEffectiveness;
            }

            if (ExpectedCreatureState.Owner.TeamIndex == Preview.SpellContext.SpellUser.TeamIndex)
            {
                Points = -Points;
            }

            Preview.SpellWideEstimates.AddTargetPoints(Points);
            Preview.SpellWideEstimates.RequireTargetPoints(MinimumTargetPoints);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            int Damage = Opponent.Creature.MaxHP * _Percent / 100;
            if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                if (Opponent.Creature.IsProtectedFromDamage(LocalContext.EffectActivationPhase))
                {
                    return "Protected";
                }

                Damage = DealDamageEffect.GetSpellDamage(Damage, Params.Map.GetGlobalCreatureAbilities().SpellDamageReduction);
            }

            int PreviousHP = Opponent.FinalHP;
            Opponent.ReceiveDamage(Damage);
            int HPLost = PreviousHP - Opponent.FinalHP;

            Params.RemoveDeadBattleCreaturesFromBoard();

            return "Lost " + HPLost + " HP";
        }

        protected override BaseEffect DoCopy()
        {
            DealDamagePercentOfMaxHPEffect NewEffect = new DealDamagePercentOfMaxHPEffect(Params);

            NewEffect.Percent = Percent;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DealDamagePercentOfMaxHPEffect NewEffect = (DealDamagePercentOfMaxHPEffect)Copy;

            Percent = NewEffect.Percent;
        }

        #region Properties

        [Category("Effects")]
        [Description("Percentage of the opponent's max HP dealt as damage.")]
        [DefaultValue(50)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
