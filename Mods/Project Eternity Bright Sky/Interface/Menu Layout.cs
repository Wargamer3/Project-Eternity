using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the game's menu scripts (menu0.cfg, item.cfg...) say about drawing: the picture rectangles of TEXNAME and TD (or TEXDATA) and the forms of
    /// FORM_SET with their parts. Later scripts add to what earlier ones named, as MenuPosData does when a menu loads its own script.
    /// </summary>
    public class MenuLayout
    {
        /// <summary>
        /// _MENU_PART_DTYPE's keyword for a new part that switches the palette the next parts are drawn with.
        /// </summary>
        private const string ClutReloadType = "clut_reload";

        public readonly Dictionary<string, Rectangle> DicRectangleByName;
        public readonly Dictionary<string, string> DicSheetByName;
        public readonly Dictionary<string, MenuForm> DicFormByName;

        /// <summary>
        /// ETCINFO's named pairs (GetEtcTblValue), such as the cursor's offset for each panel (cur_off0...).
        /// </summary>
        public readonly Dictionary<string, Point> DicEtcByName;

        public MenuLayout()
        {
            DicEtcByName = new Dictionary<string, Point>();
            DicRectangleByName = new Dictionary<string, Rectangle>();
            DicSheetByName = new Dictionary<string, string>();
            DicFormByName = new Dictionary<string, MenuForm>();
        }

        /// <summary>
        /// Adds every TD and FORM_SET of a script.
        /// </summary>
        public void AddScript(string Text)
        {
            string ActiveSheet = string.Empty;
            MenuForm ActiveForm = null;
            MenuFormPart ActivePart = null;

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Text))
            {
                switch (ActiveStatement.Tag)
                {
                    case "TEXNAME":
                        ActiveSheet = ActiveStatement.GetText(0);
                        break;

                    case "TD":
                    case "TEXDATA":
                        DicRectangleByName[ActiveStatement.GetText(0)] = new Rectangle(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                            ActiveStatement.GetInteger(3), ActiveStatement.GetInteger(4));
                        DicSheetByName[ActiveStatement.GetText(0)] = ActiveSheet;
                        break;

                    case "FORM_SET":
                        ActiveForm = new MenuForm(ActiveStatement.GetText(0), Vector2.Zero);
                        DicFormByName[ActiveForm.Name] = ActiveForm;
                        ActivePart = null;
                        break;

                    case "FORM_PUTXY":
                        if (ActiveForm != null)
                        {
                            ActiveForm = CopyFormAt(ActiveForm, new Vector2(ActiveStatement.GetNumber(0), ActiveStatement.GetNumber(1)));
                            DicFormByName[ActiveForm.Name] = ActiveForm;
                        }
                        break;

                    case "FORM_ACTDEF":
                        if (ActiveForm != null)
                        {
                            ActiveForm.DicActionByName[ActiveStatement.GetText(0)] = new Vector4(ActiveStatement.GetNumber(2), ActiveStatement.GetNumber(3),
                                ActiveStatement.GetNumber(4), ActiveStatement.GetNumber(5));
                        }
                        break;

                    case "FORM_SETEND":
                        ActiveForm = null;
                        ActivePart = null;
                        break;

                    case "ETCINFO":
                        DicEtcByName[ActiveStatement.GetText(0)] = new Point(ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2));
                        break;

                    case "NRL":
                    case "NORMAL2":
                        ActivePart = AddPicturePart(ActiveForm, ActiveStatement);
                        break;

                    case "NUMBER1":
                    case "NUMBER2":
                        ActivePart = AddNumberPart(ActiveForm, ActiveStatement);
                        break;

                    case "ITEM":
                        ActivePart = AddPart(ActiveForm, new MenuFormPart(MenuFormPart.PartKinds.Item, ActiveStatement.GetText(0), ActiveStatement.GetText(1),
                            ActiveStatement.GetInteger(2), ActiveStatement.GetInteger(3), ActiveStatement.GetInteger(4), ActiveStatement.GetInteger(5), 0));
                        break;

                    case "FILLBOX":
                        ActivePart = AddPart(ActiveForm, new MenuFormPart(MenuFormPart.PartKinds.FillBox, ActiveStatement.GetText(0), ActiveStatement.GetText(1),
                            ActiveStatement.GetInteger(2), ActiveStatement.GetInteger(3), ActiveStatement.GetInteger(4), ActiveStatement.GetInteger(5), 0));
                        break;

                    case "FUNCINFO":
                        ActivePart = AddPart(ActiveForm, new MenuFormPart(MenuFormPart.PartKinds.FuncInfo, string.Empty, ActiveStatement.GetText(0),
                            ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), -1, -1, 0));
                        break;

                    case "CURSOR":
                        ActivePart = AddPart(ActiveForm, new MenuFormPart(MenuFormPart.PartKinds.Cursor, string.Empty, ActiveStatement.GetText(0),
                            ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2), -1, -1, 0));
                        break;

                    case "PART_DTYPE":
                        if (ActiveStatement.GetText(0) == ClutReloadType)
                        {
                            int Palette = 0;
                            if (ActiveStatement.ListArgument.Count > 2)
                            {
                                Palette = ActiveStatement.GetInteger(2);
                            }

                            ActivePart = AddPart(ActiveForm, new MenuFormPart(MenuFormPart.PartKinds.ClutReload, string.Empty, ActiveStatement.GetText(1), 0, 0,
                                -1, -1, Palette));
                        }
                        break;

                    case "PARTVIBER":
                        if (ActivePart != null)
                        {
                            ActivePart.SwayX = ActiveStatement.GetInteger(0);
                            ActivePart.SwayY = ActiveStatement.GetInteger(1);
                        }
                        break;

                    case "PARTVIBECNT":
                        if (ActivePart != null)
                        {
                            ActivePart.SwayFramesX = ActiveStatement.GetInteger(0);
                            ActivePart.SwayFramesY = ActiveStatement.GetInteger(1);
                        }
                        break;

                    case "SHADOW":
                        if (ActivePart != null)
                        {
                            ActivePart.HasShadow = true;
                            ActivePart.ShadowOffset = 4;
                            if (ActiveStatement.ListArgument.Count > 0)
                            {
                                ActivePart.HasShadow = ActiveStatement.GetInteger(0) != 0;
                            }

                            if (ActiveStatement.ListArgument.Count == 2)
                            {
                                ActivePart.ShadowOffset = ActiveStatement.GetInteger(1);
                            }
                        }
                        break;

                    case "PARTRGBA":
                    case "FILLBOXINFO":
                        if (ActivePart != null)
                        {
                            ActivePart.PartColor = new Color(ActiveStatement.GetInteger(0), ActiveStatement.GetInteger(1), ActiveStatement.GetInteger(2),
                                ActiveStatement.GetInteger(3));
                        }
                        break;

                    case "PART_ETCINFO":
                        if (ActivePart != null && ActivePart.Kind == MenuFormPart.PartKinds.Normal2)
                        {
                            ActivePart.Info = ActiveStatement.GetInteger(1);
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// The form as FORM_PUTXY placed it, with the parts and moves it already has.
        /// </summary>
        private static MenuForm CopyFormAt(MenuForm Source, Vector2 Position)
        {
            MenuForm PlacedForm = new MenuForm(Source.Name, Position);
            foreach (MenuFormPart ActivePart in Source.ListPart)
            {
                PlacedForm.AddPart(ActivePart);
            }

            foreach (KeyValuePair<string, Vector4> ActiveAction in Source.DicActionByName)
            {
                PlacedForm.DicActionByName.Add(ActiveAction.Key, ActiveAction.Value);
            }

            return PlacedForm;
        }

        private static MenuFormPart AddPart(MenuForm ActiveForm, MenuFormPart NewPart)
        {
            if (ActiveForm != null)
            {
                ActiveForm.AddPart(NewPart);
            }

            return NewPart;
        }

        /// <summary>
        /// _MENU_NORMAL and _MENU_NORMAL2: picture, name, X, Y and, when given, the size drawn.
        /// </summary>
        private static MenuFormPart AddPicturePart(MenuForm ActiveForm, GridMapStatement ActiveStatement)
        {
            MenuFormPart.PartKinds Kind = MenuFormPart.PartKinds.Normal;
            if (ActiveStatement.Tag == "NORMAL2")
            {
                Kind = MenuFormPart.PartKinds.Normal2;
            }

            int Width = -1;
            int Height = -1;
            if (ActiveStatement.ListArgument.Count > 4)
            {
                Width = ActiveStatement.GetInteger(4);
                Height = ActiveStatement.GetInteger(5);
            }

            return AddPart(ActiveForm, new MenuFormPart(Kind, ActiveStatement.GetText(0), ActiveStatement.GetText(1), ActiveStatement.GetInteger(2),
                ActiveStatement.GetInteger(3), Width, Height, 0));
        }

        /// <summary>
        /// _MENU_NUMBER1 and _MENU_NUMBER2: digits, name, alignment or digit count, X, Y and, when given, the steps.
        /// </summary>
        private static MenuFormPart AddNumberPart(MenuForm ActiveForm, GridMapStatement ActiveStatement)
        {
            MenuFormPart.PartKinds Kind = MenuFormPart.PartKinds.Number1;
            if (ActiveStatement.Tag == "NUMBER2")
            {
                Kind = MenuFormPart.PartKinds.Number2;
            }

            int Width = 0;
            int Height = 0;
            if (ActiveStatement.ListArgument.Count > 5)
            {
                Width = ActiveStatement.GetInteger(5);
                Height = ActiveStatement.GetInteger(6);
            }

            return AddPart(ActiveForm, new MenuFormPart(Kind, ActiveStatement.GetText(0), ActiveStatement.GetText(1), ActiveStatement.GetInteger(3),
                ActiveStatement.GetInteger(4), Width, Height, ActiveStatement.GetInteger(2)));
        }

        public MenuForm GetForm(string FormName)
        {
            MenuForm FoundForm;
            if (DicFormByName.TryGetValue(FormName, out FoundForm))
            {
                return FoundForm;
            }

            return null;
        }
    }
}
