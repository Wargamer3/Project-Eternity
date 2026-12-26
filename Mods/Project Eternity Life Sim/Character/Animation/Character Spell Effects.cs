using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells a character casts, until nothing of them shows.
    public sealed class CharacterSpellEffects
    {
        private readonly PlayerCharacter SpellUser;
        private readonly List<SpellEffect> ListEffect;

        public CharacterSpellEffects(PlayerCharacter SpellUser)
        {
            this.SpellUser = SpellUser;
            ListEffect = new List<SpellEffect>();
        }

        public void Add(SpellEffect StartedEffect)
        {
            ListEffect.Add(StartedEffect);
        }

        public void Advance(float Seconds)
        {
            for (int E = ListEffect.Count - 1; E >= 0; E--)
            {
                SpellEffect ActiveEffect = ListEffect[E];
                ActiveEffect.Advance(Seconds);
                if (ActiveEffect.HasEnded())
                {
                    ListEffect.RemoveAt(E);
                }
                else if (SpellUser.Combat.CombatEncounter == null && ActiveEffect.IsReleased)
                {
                    // Nobody is left to say where a spell lands once the fight is over.
                    ActiveEffect.Finish();
                }
            }
        }
    }
}
