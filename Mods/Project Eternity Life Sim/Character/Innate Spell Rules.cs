using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a character casts an innate spell of a pool: what its uses are counted with, when they come back, on whom, and with which of its options.
    public sealed class InnateSpellRules
    {
        // WithSpellUser: its user is one of the creatures it affects, whoever the others are.
        public enum Aims : byte { Anyone, SpellUserOnly, OthersOnly, WithSpellUser }

        // The spells with the same pool name share their uses.
        public readonly string PoolName;
        // How long until the spell can be cast again. 0 for uses that come back with the daily preparations.
        public readonly int RestHours;
        public readonly Aims Aim;
        // The day decides which spell of the pool it is.
        public readonly bool IsDrawn;
        // The options it can be cast with, among those of the spell. Empty for all of them.
        private readonly List<string> ListCastChoice;

        // CastChoices: separated by |.
        public InnateSpellRules(string PoolName, int RestHours, Aims Aim, string CastChoices, bool IsDrawn)
        {
            this.PoolName = PoolName;
            this.RestHours = RestHours;
            this.Aim = Aim;
            this.IsDrawn = IsDrawn;
            ListCastChoice = new List<string>(CastChoices.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        public bool AllowsChoice(string CastChoice)
        {
            return ListCastChoice.Count == 0 || ListCastChoice.Contains(CastChoice);
        }

        public bool AllowsTarget(PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            switch (Aim)
            {
                case Aims.SpellUserOnly:
                    return Target == SpellUser;

                case Aims.OthersOnly:
                    return Target != SpellUser;

                default:
                    return true;
            }
        }
    }
}
