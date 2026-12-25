namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A dialogue page a model said.
    /// </summary>
    public sealed class SceneSaidPage
    {
        public readonly SceneDialogue Dialogue;
        public readonly int PageIndex;
        public readonly SceneDialoguePage.Expressions Expression;

        public SceneSaidPage(SceneDialogue Dialogue, int PageIndex)
        {
            this.Dialogue = Dialogue;
            this.PageIndex = PageIndex;
            Expression = Dialogue.ListPage[PageIndex].Expression;
        }
    }
}
