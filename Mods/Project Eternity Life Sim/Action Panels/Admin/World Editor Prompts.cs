namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The controls line under the world editor's status line: the current mode, what the mouse and keyboard, or the gamepad, do in it
    // with the keys currently bound, and what Escape or B does next.
    internal static class WorldEditorPrompts
    {
        internal enum Modes { Browse, Selection, Placement, Move, BoxSelect, PickThrough, Dialog }

        internal static string GetModeName(Modes Mode)
        {
            switch (Mode)
            {
                case Modes.Selection:
                    return "Selection";

                case Modes.Placement:
                    return "Placing";

                case Modes.Move:
                    return "Moving";

                case Modes.BoxSelect:
                    return "Box select";

                case Modes.PickThrough:
                    return "Pick through";

                case Modes.Dialog:
                    return "Dialog";

                default:
                    return "Browse";
            }
        }

        internal static string GetControls(Modes Mode, bool Pad, bool Grid, bool CanPlaceOverhead, bool CanRepeat, EditorShortcuts Shortcuts, string EscapeLabel)
        {
            if (Mode == Modes.Dialog)
            {
                // Dialogs lay out their own buttons over a single-line footer and say how to close in their status line.
                return "";
            }
            string Escape = "   Esc: " + EscapeLabel;
            if (Pad)
            {
                Escape = "   B: " + EscapeLabel;
            }
            return GetModeName(Mode) + "  |  " + GetModeControls(Mode, Pad, Grid, CanPlaceOverhead, CanRepeat, Shortcuts) + Escape;
        }

        static string GetModeControls(Modes Mode, bool Pad, bool Grid, bool CanPlaceOverhead, bool CanRepeat, EditorShortcuts Shortcuts)
        {
            switch (Mode)
            {
                case Modes.Selection:
                    if (Pad)
                    {
                        return "Hold A to drag" + PadPart(Shortcuts, EditorShortcuts.Actions.Rotate, "rotate") + PadPart(Shortcuts, EditorShortcuts.Actions.Frame, "frame")
                            + PadPart(Shortcuts, EditorShortcuts.Actions.Undo, "undo") + PadPart(Shortcuts, EditorShortcuts.Actions.Redo, "redo") + "   View focus";
                    }
                    return "Drag to move" + KeyPart(Shortcuts, EditorShortcuts.Actions.Rotate, "rotate") + KeyPart(Shortcuts, EditorShortcuts.Actions.Frame, "frame")
                        + KeyPart(Shortcuts, EditorShortcuts.Actions.Delete, "delete") + KeyPart(Shortcuts, EditorShortcuts.Actions.Duplicate, "duplicate")
                        + KeyPart(Shortcuts, EditorShortcuts.Actions.Undo, "undo") + KeyPart(Shortcuts, EditorShortcuts.Actions.Redo, "redo")
                        + KeyPart(Shortcuts, EditorShortcuts.Actions.ShortcutList, "shortcuts");

                case Modes.Placement:
                    return GetPlacementControls(Pad, Grid, CanPlaceOverhead, CanRepeat, Shortcuts);

                case Modes.Move:
                    if (Pad)
                    {
                        return "Move the cursor   Release A to apply";
                    }
                    return "Move the mouse   Release to apply";

                case Modes.BoxSelect:
                    if (Pad)
                    {
                        return "Hold A and move the cursor   Multi-select adds";
                    }
                    return "Drag to select   Shift or Multi-select adds";

                case Modes.PickThrough:
                    if (Pad)
                    {
                        return "A on the scene lists or cycles pieces   A on a row selects";
                    }
                    return "Click the scene to list or cycle pieces   Click a row to select";
            }

            if (Pad)
            {
                return "A select / hold to drag   RS pan   D-pad zoom   LB/RB tabs" + PadPart(Shortcuts, EditorShortcuts.Actions.FloorDown, "floor down")
                    + PadPart(Shortcuts, EditorShortcuts.Actions.FloorUp, "floor up") + PadPart(Shortcuts, EditorShortcuts.Actions.Undo, "undo")
                    + PadPart(Shortcuts, EditorShortcuts.Actions.ShortcutList, "shortcuts") + "   View focus";
            }
            return "Click to use the tool   Right drag orbit   WASD pan   Wheel zoom" + KeyPart(Shortcuts, EditorShortcuts.Actions.FloorUp, "floor up")
                + KeyPart(Shortcuts, EditorShortcuts.Actions.FloorDown, "floor down") + KeyPart(Shortcuts, EditorShortcuts.Actions.Undo, "undo")
                + KeyPart(Shortcuts, EditorShortcuts.Actions.Redo, "redo") + KeyPart(Shortcuts, EditorShortcuts.Actions.ShortcutList, "shortcuts");
        }

        static string KeyPart(EditorShortcuts Shortcuts, EditorShortcuts.Actions Action, string Text)
        {
            return "   " + Shortcuts.GetKeyLabel(Action) + " " + Text;
        }

        // Left out when the command has no gamepad button.
        static string PadPart(EditorShortcuts Shortcuts, EditorShortcuts.Actions Action, string Text)
        {
            string Button = Shortcuts.GetPadLabel(Action);
            if (Button.Length == 0)
            {
                return "";
            }
            return "   " + Button + " " + Text;
        }

        static string GetPlacementControls(bool Pad, bool Grid, bool CanPlaceOverhead, bool CanRepeat, EditorShortcuts Shortcuts)
        {
            string GridState = "off";
            if (Grid)
            {
                GridState = "on";
            }

            if (Pad)
            {
                return "Release A on a surface to place" + PadPart(Shortcuts, EditorShortcuts.Actions.Rotate, "rotate") + PadPart(Shortcuts, EditorShortcuts.Actions.ToggleGrid, "grid " + GridState);
            }

            string Controls = "Release on a surface to place" + KeyPart(Shortcuts, EditorShortcuts.Actions.Rotate, "rotate");
            Controls += KeyPart(Shortcuts, EditorShortcuts.Actions.ToggleGrid, "grid " + GridState);
            if (CanPlaceOverhead)
            {
                Controls += KeyPart(Shortcuts, EditorShortcuts.Actions.Overhead, "overhead");
            }
            if (CanRepeat)
            {
                Controls += KeyPart(Shortcuts, EditorShortcuts.Actions.RepeatAlongEdge, "repeat along edge");
            }
            return Controls;
        }
    }
}
