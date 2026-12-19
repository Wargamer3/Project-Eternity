namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One step of a logic run: the node, the output it continued through and, for a refused action, why.
    public sealed class LogicTraceEntry
    {
        public readonly int NodeIndex;
        public readonly string Text;

        public LogicTraceEntry(int NodeIndex, string Text)
        {
            this.NodeIndex = NodeIndex;
            this.Text = Text;
        }
    }
}
