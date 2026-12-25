using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class DungeonDrawingButton
    {
        public enum Commands { Tool, Shape, Width, Theme, Kind, Floor, AddFloor, RemoveFloor, ClearFloor, Undo, Redo, Issue, Visit, Done, None }

        public readonly Rectangle Bounds;
        public readonly Commands Command;
        // What it chooses, or which way it steps.
        public readonly int Value;
        public readonly string Label;
        public readonly bool IsActive;
        public readonly bool IsEnabled;

        public DungeonDrawingButton(Rectangle Bounds, Commands Command, int Value, string Label, bool IsActive, bool IsEnabled)
        {
            this.Bounds = Bounds;
            this.Command = Command;
            this.Value = Value;
            this.Label = Label;
            this.IsActive = IsActive;
            this.IsEnabled = IsEnabled;
        }
    }
}
