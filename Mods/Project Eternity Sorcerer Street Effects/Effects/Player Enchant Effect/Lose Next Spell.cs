using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The next spell the player uses has no effect and ends the enchantment.
    /// </summary>
    public sealed class LoseNextSpellEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Lose Next Spell";

        public LoseNextSpellEffect()
            : this(null)
        {
        }

        public LoseNextSpellEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).LosesNextSpell = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new LoseNextSpellEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
