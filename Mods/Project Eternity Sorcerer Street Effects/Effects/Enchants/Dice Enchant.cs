using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class DiceEnchantEffect : SorcererStreetEffect
    {
        private readonly string EnchantName;
        private readonly int MinimumRoll;
        private readonly int MaximumRoll;
        private readonly string LifetimeType;
        private readonly int Duration;

        protected DiceEnchantEffect(string EffectName, string EnchantName, SorcererStreetBattleParams Params, int MinimumRoll, int MaximumRoll, string LifetimeType, int Duration)
            : base(EffectName, false, Params)
        {
            this.EnchantName = EnchantName;
            this.MinimumRoll = MinimumRoll;
            this.MaximumRoll = MaximumRoll;
            this.LifetimeType = LifetimeType;
            this.Duration = Duration;
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            return CreateDiceModifier().PreviewForAI();
        }

        private SorcererStreetEffect CreateDiceModifier()
        {
            if (MinimumRoll == MaximumRoll)
            {
                return new SetDiceValueEffect(Params, MinimumRoll);
            }

            return new SetDiceMinMaxEffect(Params, MinimumRoll, MaximumRoll);
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetEffect DiceEffect = CreateDiceModifier();
            DiceEffect.Lifetime[0].LifetimeType = LifetimeType;
            DiceEffect.Lifetime[0].LifetimeTypeValue = Duration;

            Texture2D Icon = IconHolder.Icons.sprPlayerMovement;
            Player Target = Params.GlobalPlayerContext.ActivePlayer;
            Target.Enchant = EnchantHelper.CreatePassiveEnchant(EffectTypeName, DiceEffect, Icon);
            return EnchantName;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
