using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A FORM_SET of a menu script (CMenuPosDataForm): its parts at FORM_PUTXY and the moves of FORM_ACTDEF, each a place the form slides to
    /// (X, Y) and the share of the way left it covers a frame (1 / rate X, 1 / rate Y).
    /// </summary>
    public class MenuForm
    {
        public readonly string Name;
        public readonly Vector2 StartPosition;
        public readonly List<MenuFormPart> ListPart;
        public readonly Dictionary<string, MenuFormPart> DicPartByName;
        public readonly Dictionary<string, Vector4> DicActionByName;

        public MenuForm(string Name, Vector2 StartPosition)
        {
            this.Name = Name;
            this.StartPosition = StartPosition;
            ListPart = new List<MenuFormPart>();
            DicPartByName = new Dictionary<string, MenuFormPart>();
            DicActionByName = new Dictionary<string, Vector4>();
        }

        public void AddPart(MenuFormPart NewPart)
        {
            ListPart.Add(NewPart);
            if (!DicPartByName.ContainsKey(NewPart.Name))
            {
                DicPartByName.Add(NewPart.Name, NewPart);
            }
        }

        public MenuFormPart GetPart(string PartName)
        {
            MenuFormPart FoundPart;
            if (DicPartByName.TryGetValue(PartName, out FoundPart))
            {
                return FoundPart;
            }

            return null;
        }
    }
}
