using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world editor's remappable shortcuts with their keys and gamepad buttons, kept in the Life Sim profile folder, and the fixed
    // controls listed beside them. Escape, B, A, the camera keys and the list keys stay fixed so there is always a way out.
    public sealed class EditorShortcuts
    {
        public enum Actions { Undo, Redo, Rotate, ToggleGrid, Frame, FloorUp, FloorDown, Delete, Duplicate, Overhead, RepeatAlongEdge, NarrowerGap, WiderGap, Play, ShortcutList }

        const int Format = 1;
        const string ProfileFolder = "User data/Profiles/Life Sim";
        const string ProfileFile = "Editor Input.bin";

        public readonly List<EditorShortcut> ListShortcuts;
        public readonly List<EditorControlNote> ListFixedControls;
        readonly List<Keys> ListReservedKeys;
        readonly List<Buttons> ListReservedButtons;
        // The buttons a gamepad binding can use.
        public readonly List<Buttons> ListBindableButtons;

        public EditorShortcuts()
        {
            ListShortcuts = new List<EditorShortcut>();
            ListShortcuts.Add(new EditorShortcut(Actions.Undo, "Undo", "All pages", Keys.Z, true, true, Buttons.LeftTrigger));
            ListShortcuts.Add(new EditorShortcut(Actions.Redo, "Redo", "All pages", Keys.Y, true, true, Buttons.RightTrigger));
            ListShortcuts.Add(new EditorShortcut(Actions.Rotate, "Rotate (Shift reverses)", "Scene selection, placement, model blocks", Keys.R, false, true, Buttons.Y));
            ListShortcuts.Add(new EditorShortcut(Actions.ToggleGrid, "Toggle grid", "All pages", Keys.G, false, true, Buttons.X));
            ListShortcuts.Add(new EditorShortcut(Actions.Frame, "Frame selection", "Scene", Keys.F, false, true, Buttons.RightStick));
            ListShortcuts.Add(new EditorShortcut(Actions.FloorUp, "Floor up / water up", "All pages, terrain water", Keys.PageUp, false, true, Buttons.DPadRight));
            ListShortcuts.Add(new EditorShortcut(Actions.FloorDown, "Floor down / water down", "All pages, terrain water", Keys.PageDown, false, true, Buttons.DPadLeft));
            ListShortcuts.Add(new EditorShortcut(Actions.Delete, "Delete", "Scene, model blocks, weather", Keys.Delete, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.Duplicate, "Duplicate", "Scene, model blocks", Keys.D, true, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.Overhead, "Place overhead", "Placement", Keys.T, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.RepeatAlongEdge, "Repeat along edge", "Placement", Keys.E, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.NarrowerGap, "Narrower repeat gap", "Repeating placement", Keys.OemOpenBrackets, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.WiderGap, "Wider repeat gap", "Repeating placement", Keys.OemCloseBrackets, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.Play, "Play from the editor", "All pages", Keys.F1, false, false, Buttons.A));
            ListShortcuts.Add(new EditorShortcut(Actions.ShortcutList, "Shortcut list", "All pages", Keys.F2, false, true, Buttons.Start));

            ListFixedControls = new List<EditorControlNote>();
            ListFixedControls.Add(new EditorControlNote("Leave, cancel or close", "All pages", "Esc", "B"));
            ListFixedControls.Add(new EditorControlNote("Select, drag, press a button", "All pages", "Left mouse", "A"));
            ListFixedControls.Add(new EditorControlNote("Move the cursor", "All pages", "Mouse", "Left stick"));
            ListFixedControls.Add(new EditorControlNote("Pan the camera", "All pages", "W A S D", "Right stick"));
            ListFixedControls.Add(new EditorControlNote("Orbit the camera", "All pages", "Right drag", ""));
            ListFixedControls.Add(new EditorControlNote("Zoom or scroll", "All pages", "Wheel", "D-pad up/down"));
            ListFixedControls.Add(new EditorControlNote("Previous or next tab", "All pages", "", "LB / RB"));
            ListFixedControls.Add(new EditorControlNote("Focus buttons, move with the d-pad", "All pages", "", "View"));
            ListFixedControls.Add(new EditorControlNote("Take a character slot", "Characters", "1 to 9", ""));
            ListFixedControls.Add(new EditorControlNote("Resize block on X, Y, Z (Shift shrinks)", "Model blocks", "1 2 3", ""));
            ListFixedControls.Add(new EditorControlNote("Brush size", "Terrain", "[ ]", ""));
            ListFixedControls.Add(new EditorControlNote("Finish or undo a road point", "Terrain roads", "Enter / Backspace", ""));
            ListFixedControls.Add(new EditorControlNote("Next text field", "Transform inspector", "Tab", ""));

            ListReservedKeys = new List<Keys>();
            Keys[] ArrayReserved = new Keys[] { Keys.Escape, Keys.W, Keys.A, Keys.S, Keys.D, Keys.Enter, Keys.Back, Keys.Tab, Keys.LeftShift, Keys.RightShift, Keys.LeftControl,
                Keys.RightControl, Keys.LeftAlt, Keys.RightAlt, Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9 };
            ListReservedKeys.AddRange(ArrayReserved);
            ListReservedButtons = new List<Buttons>();
            Buttons[] ArrayReservedButtons = new Buttons[] { Buttons.A, Buttons.B, Buttons.Back, Buttons.LeftShoulder, Buttons.RightShoulder, Buttons.DPadUp, Buttons.DPadDown };
            ListReservedButtons.AddRange(ArrayReservedButtons);
            ListBindableButtons = new List<Buttons>();
            Buttons[] ArrayBindable = new Buttons[] { Buttons.X, Buttons.Y, Buttons.Start, Buttons.LeftStick, Buttons.RightStick, Buttons.LeftTrigger, Buttons.RightTrigger,
                Buttons.DPadLeft, Buttons.DPadRight };
            ListBindableButtons.AddRange(ArrayBindable);
            Load();
        }

        public EditorShortcut Get(Actions Action)
        {
            foreach (EditorShortcut ActiveShortcut in ListShortcuts)
            {
                if (ActiveShortcut.Action == Action)
                {
                    return ActiveShortcut;
                }
            }
            return null;
        }

        // Whether the command's key went down this frame with Ctrl held exactly when the binding asks for it.
        public bool IsPressed(KeyboardState KeysDown, WorldEditorInput Input, Actions Action)
        {
            EditorShortcut Shortcut = Get(Action);
            bool ControlHeld = KeysDown.IsKeyDown(Keys.LeftControl) || KeysDown.IsKeyDown(Keys.RightControl);
            return ControlHeld == Shortcut.Control && Input.Pressed(KeysDown, Shortcut.Key);
        }

        // Holds the key of each shortcut whose gamepad button is held, so the shortcut reads its press once.
        public void AddPadKeys(ControllerHelper Pad, List<Keys> ListHeldKeys)
        {
            foreach (EditorShortcut ActiveShortcut in ListShortcuts)
            {
                if (!ActiveShortcut.HasPadButton || !Pad.IsButtonDown(ActiveShortcut.PadButton))
                {
                    continue;
                }
                if (ActiveShortcut.Control)
                {
                    ListHeldKeys.Add(Keys.LeftControl);
                }
                ListHeldKeys.Add(ActiveShortcut.Key);
            }
        }

        public string GetKeyLabel(Actions Action)
        {
            return GetKeyLabel(Get(Action));
        }

        public static string GetKeyLabel(EditorShortcut Shortcut)
        {
            if (Shortcut.Control)
            {
                return "Ctrl+" + GetKeyName(Shortcut.Key);
            }
            return GetKeyName(Shortcut.Key);
        }

        public string GetPadLabel(Actions Action)
        {
            return GetPadLabel(Get(Action));
        }

        public static string GetPadLabel(EditorShortcut Shortcut)
        {
            if (!Shortcut.HasPadButton)
            {
                return "";
            }
            return GetButtonName(Shortcut.PadButton);
        }

        public static string GetKeyName(Keys Key)
        {
            switch (Key)
            {
                case Keys.PageUp:
                    return "PgUp";

                case Keys.PageDown:
                    return "PgDn";

                case Keys.Delete:
                    return "Del";

                case Keys.OemOpenBrackets:
                    return "[";

                case Keys.OemCloseBrackets:
                    return "]";

                case Keys.OemMinus:
                    return "-";

                case Keys.OemPlus:
                    return "=";

                case Keys.OemComma:
                    return ",";

                case Keys.OemPeriod:
                    return ".";

                case Keys.OemQuestion:
                    return "/";

                case Keys.OemSemicolon:
                    return ";";

                case Keys.OemQuotes:
                    return "'";

                case Keys.OemTilde:
                    return "`";

                case Keys.Space:
                    return "Space";

                default:
                    return Key.ToString();
            }
        }

        public static string GetButtonName(Buttons Button)
        {
            switch (Button)
            {
                case Buttons.LeftTrigger:
                    return "LT";

                case Buttons.RightTrigger:
                    return "RT";

                case Buttons.LeftStick:
                    return "LS click";

                case Buttons.RightStick:
                    return "RS click";

                case Buttons.DPadLeft:
                    return "D-pad left";

                case Buttons.DPadRight:
                    return "D-pad right";

                case Buttons.Start:
                    return "Menu";

                default:
                    return Button.ToString();
            }
        }

        // Binds the key to the shortcut. A shortcut that already used it takes this one's previous key. Returns what happened.
        public string BindKey(EditorShortcut Shortcut, Keys Key, bool Control)
        {
            if (!Control && ListReservedKeys.Contains(Key))
            {
                return GetKeyName(Key) + " is a fixed control. Choose another key.";
            }
            string Message = Shortcut.Name + " is now " + GetKeyName(Key) + ".";
            if (Control)
            {
                Message = Shortcut.Name + " is now Ctrl+" + GetKeyName(Key) + ".";
            }
            foreach (EditorShortcut OtherShortcut in ListShortcuts)
            {
                if (OtherShortcut != Shortcut && OtherShortcut.Key == Key && OtherShortcut.Control == Control)
                {
                    OtherShortcut.Key = Shortcut.Key;
                    OtherShortcut.Control = Shortcut.Control;
                    Message += " " + OtherShortcut.Name + " moved to " + GetKeyLabel(OtherShortcut) + ".";
                }
            }
            Shortcut.Key = Key;
            Shortcut.Control = Control;
            Save();
            return Message;
        }

        // Binds the gamepad button to the shortcut. A shortcut that already used it takes this one's previous button, or none.
        public string BindPadButton(EditorShortcut Shortcut, Buttons Button)
        {
            if (ListReservedButtons.Contains(Button) || !ListBindableButtons.Contains(Button))
            {
                return GetButtonName(Button) + " is a fixed control. Choose another button.";
            }
            string Message = Shortcut.Name + " is now " + GetButtonName(Button) + " on the gamepad.";
            foreach (EditorShortcut OtherShortcut in ListShortcuts)
            {
                if (OtherShortcut != Shortcut && OtherShortcut.HasPadButton && OtherShortcut.PadButton == Button)
                {
                    OtherShortcut.HasPadButton = Shortcut.HasPadButton;
                    OtherShortcut.PadButton = Shortcut.PadButton;
                    if (OtherShortcut.HasPadButton)
                    {
                        Message += " " + OtherShortcut.Name + " moved to " + GetButtonName(OtherShortcut.PadButton) + ".";
                    }
                    else
                    {
                        Message += " " + OtherShortcut.Name + " has no button now.";
                    }
                }
            }
            Shortcut.HasPadButton = true;
            Shortcut.PadButton = Button;
            Save();
            return Message;
        }

        public string ClearPadButton(EditorShortcut Shortcut)
        {
            Shortcut.HasPadButton = false;
            Save();
            return Shortcut.Name + " has no gamepad button now.";
        }

        public string ResetAll()
        {
            foreach (EditorShortcut ActiveShortcut in ListShortcuts)
            {
                ActiveShortcut.Reset();
            }
            Save();
            return "Shortcuts reset to their defaults.";
        }

        static string GetProfilePath()
        {
            return ContentPaths.GetUserPath(ProfileFolder + "/" + ProfileFile);
        }

        // Reads the bindings saved in the profile. Shortcuts the file does not name keep their defaults.
        void Load()
        {
            string PathName = GetProfilePath();
            if (!File.Exists(PathName))
            {
                return;
            }
            using (FileStream Stream = new FileStream(PathName, FileMode.Open, FileAccess.Read))
            {
                using (BinaryReader BR = new BinaryReader(Stream, Encoding.UTF8))
                {
                    int FileFormat = BR.ReadInt32();
                    if (FileFormat != Format)
                    {
                        return;
                    }
                    int Count = BR.ReadInt32();
                    for (int S = 0; S < Count; S++)
                    {
                        string ActionName = BR.ReadString();
                        Keys Key = Enum.Parse<Keys>(BR.ReadString());
                        bool Control = BR.ReadBoolean();
                        bool HasPadButton = BR.ReadBoolean();
                        Buttons PadButton = Enum.Parse<Buttons>(BR.ReadString());
                        EditorShortcut Shortcut = Get(Enum.Parse<Actions>(ActionName));
                        Shortcut.Key = Key;
                        Shortcut.Control = Control;
                        Shortcut.HasPadButton = HasPadButton;
                        Shortcut.PadButton = PadButton;
                    }
                }
            }
        }

        void Save()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(ProfileFolder));
            using (FileStream Stream = new FileStream(GetProfilePath(), FileMode.Create, FileAccess.Write))
            {
                using (BinaryWriter BW = new BinaryWriter(Stream, Encoding.UTF8))
                {
                    BW.Write(Format);
                    BW.Write(ListShortcuts.Count);
                    foreach (EditorShortcut SavedShortcut in ListShortcuts)
                    {
                        BW.Write(SavedShortcut.Action.ToString());
                        BW.Write(SavedShortcut.Key.ToString());
                        BW.Write(SavedShortcut.Control);
                        BW.Write(SavedShortcut.HasPadButton);
                        BW.Write(SavedShortcut.PadButton.ToString());
                    }
                }
            }
        }
    }
}
