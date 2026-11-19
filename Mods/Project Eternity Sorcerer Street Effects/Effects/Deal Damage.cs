using System;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DealDamageEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Deal Damage";

        private string _DamageToDeal;

        public DealDamageEffect()
            : base(Name, false)
        {
            _DamageToDeal = string.Empty;
        }

        public DealDamageEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _DamageToDeal = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageToDeal = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageToDeal);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            if (!int.TryParse(_DamageToDeal, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Damage) || Damage < 0)
            {
                return false;
            }

            ExpectedCreatureState.HP = Math.Max(0, ExpectedCreatureState.HP - GetSpellDamage(Damage, Params.AISpellPreview.SpellDamageReduction));
            return true;
        }

        private static int GetSpellDamage(int Damage, int SpellDamageReduction)
        {
            return Math.Max(0, Damage - SpellDamageReduction);
        }

        protected override string DoExecuteEffect()
        {
            string EvaluationResult = Params.ActiveParser.Evaluate(_DamageToDeal);

            int Damage = int.Parse(EvaluationResult, CultureInfo.InvariantCulture);
            if (LocalContext.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                Damage = GetSpellDamage(Damage, Params.Map.GetGlobalCreatureAbilities().SpellDamageReduction);
            }

            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            int PreviousHP = Opponent.FinalHP;
            Opponent.ReceiveDamage(Damage);
            int HPLost = PreviousHP - Opponent.FinalHP;

            ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Params.Map);

            return "Lost " + HPLost + " HP";
        }

        protected override BaseEffect DoCopy()
        {
            DealDamageEffect NewEffect = new DealDamageEffect(Params);

            NewEffect.DamageToDeal = DamageToDeal;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DealDamageEffect NewEffect = (DealDamageEffect)Copy;

            DamageToDeal = NewEffect.DamageToDeal;
        }

        #region Properties

        [Category("Effects")]
        [Description("The formula for damage dealt to the opponent.")]
        [DefaultValue("")]
        public string DamageToDeal
        {
            get
            {
                return _DamageToDeal;
            }
            set
            {
                _DamageToDeal = value;
            }
        }

        #endregion
    }
}
