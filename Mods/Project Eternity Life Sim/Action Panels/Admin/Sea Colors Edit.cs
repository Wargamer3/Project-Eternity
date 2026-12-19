namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to the world's sea colors: the colors before and after. Refuses when the sea no longer shows this edit's result, such
    // as after a reload of a different world.bin.
    internal sealed class SeaColorsEdit : WorldEdit
    {
        SeaColors Before;
        SeaColors After;

        internal SeaColorsEdit(string Label, SeaColors Before, SeaColors After)
            : base(Label)
        {
            this.Before = Before;
            this.After = After;
        }

        internal override bool Switch()
        {
            SeaColors Sea = WorldStream.Slot.Sea;
            if (!Sea.IsSame(After))
            {
                return false;
            }
            Sea.CopyFrom(Before);
            SeaColors Shown = Before;
            Before = After;
            After = Shown;
            WorldStream.Slot.LooksNeedSave = true;
            return true;
        }
    }
}
