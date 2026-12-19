using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The searchable list of the editor's shortcuts and fixed controls. Picking a shortcut's key or gamepad column waits for the next
    // key or button and binds it; Escape or B stops waiting.
    sealed class ShortcutList
    {
        public enum Captures { None, Key, PadButton }

        public bool Open;
        public string Search;
        public bool Typing;
        public int FirstRow;
        public Captures Capture;
        public EditorShortcut CapturedShortcut;
        public readonly List<EditorShortcut> ListShownShortcuts;
        public readonly List<EditorControlNote> ListShownControls;

        public ShortcutList()
        {
            Search = string.Empty;
            ListShownShortcuts = new List<EditorShortcut>();
            ListShownControls = new List<EditorControlNote>();
        }

        public string Toggle()
        {
            Open = !Open;
            Typing = false;
            Capture = Captures.None;
            FirstRow = 0;
            if (Open)
            {
                return "Pick a key or gamepad column to remap it. Escape, B, A and the camera controls stay fixed.";
            }
            return "";
        }

        public void Refresh(EditorShortcuts Shortcuts)
        {
            ListShownShortcuts.Clear();
            ListShownControls.Clear();
            foreach (EditorShortcut ActiveShortcut in Shortcuts.ListShortcuts)
            {
                if (IsShown(ActiveShortcut.Name, ActiveShortcut.Context, EditorShortcuts.GetKeyLabel(ActiveShortcut), EditorShortcuts.GetPadLabel(ActiveShortcut)))
                {
                    ListShownShortcuts.Add(ActiveShortcut);
                }
            }
            foreach (EditorControlNote FixedControl in Shortcuts.ListFixedControls)
            {
                if (IsShown(FixedControl.Name, FixedControl.Context, FixedControl.KeyboardText, FixedControl.PadText))
                {
                    ListShownControls.Add(FixedControl);
                }
            }
        }

        bool IsShown(string Name, string Context, string KeyText, string PadText)
        {
            if (Search.Length == 0)
            {
                return true;
            }
            return Name.Contains(Search, StringComparison.OrdinalIgnoreCase) || Context.Contains(Search, StringComparison.OrdinalIgnoreCase)
                || KeyText.Contains(Search, StringComparison.OrdinalIgnoreCase) || PadText.Contains(Search, StringComparison.OrdinalIgnoreCase);
        }

        public int GetRowCount()
        {
            return ListShownShortcuts.Count + ListShownControls.Count;
        }

        public void Scroll(int Step, int Rows)
        {
            FirstRow = Math.Clamp(FirstRow + Step * Rows, 0, Math.Max(0, GetRowCount() - Rows));
        }

        public string BeginCapture(EditorShortcut Shortcut, Captures Kind)
        {
            CapturedShortcut = Shortcut;
            Capture = Kind;
            Typing = false;
            if (Kind == Captures.Key)
            {
                return "Press the new key for " + Shortcut.Name + ", with Ctrl if it should need it. Escape keeps the old one.";
            }
            return "Press the new gamepad button for " + Shortcut.Name + ". B keeps the old one, Back clears it.";
        }

        // Binds the first key pressed this frame that is not a modifier. Returns what happened, or an empty message while waiting.
        public string CaptureKey(KeyboardState KeysDown, WorldEditorInput Input, EditorShortcuts Shortcuts)
        {
            bool Control = KeysDown.IsKeyDown(Keys.LeftControl) || KeysDown.IsKeyDown(Keys.RightControl);
            foreach (Keys Key in KeysDown.GetPressedKeys())
            {
                if (!Input.Pressed(KeysDown, Key) || Key == Keys.LeftControl || Key == Keys.RightControl || Key == Keys.LeftShift || Key == Keys.RightShift)
                {
                    continue;
                }
                Capture = Captures.None;
                if (Key == Keys.Escape)
                {
                    return "Kept " + EditorShortcuts.GetKeyLabel(CapturedShortcut) + ".";
                }
                return Shortcuts.BindKey(CapturedShortcut, Key, Control);
            }
            return "";
        }

        // Binds the first gamepad button pressed this frame. B keeps the old binding and Back clears it.
        public string CapturePadButton(ControllerHelper Pad, EditorShortcuts Shortcuts)
        {
            if (Pad.IsButtonPressed(Buttons.B))
            {
                Capture = Captures.None;
                return "Kept the old gamepad button.";
            }
            if (Pad.IsButtonPressed(Buttons.Back))
            {
                Capture = Captures.None;
                return Shortcuts.ClearPadButton(CapturedShortcut);
            }
            foreach (Buttons Button in Shortcuts.ListBindableButtons)
            {
                if (Pad.IsButtonPressed(Button))
                {
                    Capture = Captures.None;
                    return Shortcuts.BindPadButton(CapturedShortcut, Button);
                }
            }
            return "";
        }

        public string GetSearchLabel()
        {
            if (Typing)
            {
                return "Find: " + Search + "_";
            }
            if (Search.Length == 0)
            {
                return "Find a shortcut";
            }
            return "Find: " + Search;
        }
    }
}
