namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One way to cast a spell through the action that shapes it: the spell with its option, and the actions of the version it is cast in.
    public sealed class ShapedSpellChoice
    {
        public readonly CastableSpell ShapedSpell;
        public readonly int ActionsSpent;

        public ShapedSpellChoice(CastableSpell ShapedSpell, int ActionsSpent)
        {
            this.ShapedSpell = ShapedSpell;
            this.ActionsSpent = ActionsSpent;
        }

        // Fireball (rank 3), or Fireball (Fire, rank 3).
        public string GetText()
        {
            string Option = string.Empty;
            if (ShapedSpell.Choice.Length > 0)
            {
                Option = System.IO.Path.GetFileName(ShapedSpell.Choice) + ", ";
            }

            if (ShapedSpell.CastSpell.MinActions < ShapedSpell.CastSpell.MaxActions)
            {
                Option += ActionsSpent + "-action version, ";
            }

            return ShapedSpell.CastSpell.Name + " (" + Option + "rank " + ShapedSpell.GetCastRank() + ")";
        }
    }
}
