using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature never becomes fatigued while the enchantment lasts.
    /// </summary>
    public sealed class EnchantVigorousEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Vigorous";
        private const int AICommandCount = 3;

        private int _Turns = 5;

        public EnchantVigorousEffect()
            : this(null)
        {
        }

        public EnchantVigorousEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Turns = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Turns);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            long CommandValue = 0;
            if (Params.Map.HasFatigueRule)
            {
                CommandValue = FatigueCreatureEffect.GetCommandValueAI(ExpectedCreatureState.Territory) * AICommandCount;
            }

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, CommandValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            VigorousEffect Vigor = new VigorousEffect(Params);
            Vigor.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Vigor.Lifetime[0].LifetimeTypeValue = _Turns;
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Vigor, IconHolder.Icons.sprCreatureHustle);
            return "Vigorous";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantVigorousEffect NewEffect = new EnchantVigorousEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantVigorousEffect Source = (EnchantVigorousEffect)Copy;
            _Turns = Source._Turns;
        }

        #region Properties

        [Category("Enchant")]
        [Description("The number of rounds the enchantment lasts.")]
        [DefaultValue(5)]
        public int Turns
        {
            get
            {
                return _Turns;
            }
            set
            {
                _Turns = value;
            }
        }

        #endregion
    }
}
