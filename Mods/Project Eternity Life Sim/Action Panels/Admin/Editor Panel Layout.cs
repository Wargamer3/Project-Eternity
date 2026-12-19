namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the editor's side panels are sized and folded for one input device, kept for the session. A width of 0 lets the page choose.
    sealed class EditorPanelLayout
    {
        public enum Edges { None, Sidebar, Inspector }

        public int SidebarWidth;
        public int InspectorWidth;
        public bool SidebarFolded;
        public bool InspectorFolded;
    }
}
