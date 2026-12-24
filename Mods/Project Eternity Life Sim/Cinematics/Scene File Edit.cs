namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One change to a scene of SceneCatalog: its file before and after, empty when there was none. Refuses to switch when the file no longer holds this edit's
    // result, such as after the Scene Workbench saved it.
    internal sealed class SceneFileEdit : WorldEdit
    {
        readonly string SceneName;
        byte[] ArrayBefore;
        byte[] ArrayAfter;

        internal SceneFileEdit(string Label, string SceneName, byte[] ArrayBefore, byte[] ArrayAfter)
            : base(Label)
        {
            this.SceneName = SceneName;
            this.ArrayBefore = ArrayBefore;
            this.ArrayAfter = ArrayAfter;
        }

        internal override bool Switch()
        {
            if (!SceneCatalog.HoldsFile(SceneName, ArrayAfter))
            {
                return false;
            }

            byte[] ArrayShown = ArrayBefore;
            ArrayBefore = ArrayAfter;
            ArrayAfter = ArrayShown;
            if (ArrayAfter.Length == 0)
            {
                SceneCatalog.DeleteFile(SceneName);
            }
            else
            {
                SceneCatalog.WriteFile(SceneName, ArrayAfter);
            }

            return true;
        }
    }
}
