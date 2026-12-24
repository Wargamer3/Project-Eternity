namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// An edited object whose fields depend on what kind it is: a section shows it with the panel of that kind.
    /// </summary>
    public interface IKindObject
    {
        string KindName { get; }
    }
}
