using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives an item or a weapon to the character who set off the event. Continues through Refused when nobody did or when they can't carry it. A test run
    // in the world editor continues through Given without giving it.
    public class GiveItemTrigger : WorldTrigger
    {
        private string _Item;
        private int _Quantity;

        public GiveItemTrigger(WorldLogic Logic)
            : base(Logic, "Give item", new string[] { "Run" }, new string[] { "Given", "Refused" })
        {
            _Item = string.Empty;
            _Quantity = 1;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Item);
            BW.Write(_Quantity);
        }

        public override void Load(BinaryReader BR)
        {
            _Item = BR.ReadString();
            _Quantity = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            GearCatalog.GearKinds GearKind;
            string GearPath;
            if (Logic.EventCharacter == null)
            {
                Logic.ExecuteRefusedScripts(this, 1, "Nobody set this off.");
                return;
            }
            if (!GearCatalog.ReadRow(_Item, out GearKind, out GearPath))
            {
                Logic.ExecuteRefusedScripts(this, 1, "No item is set.");
                return;
            }

            string Result;
            if (!Logic.IsTesting() && !InventoryEditing.AddGear(Logic.EventCharacter, GearKind, GearPath, _Quantity, string.Empty, out Result))
            {
                Logic.ExecuteRefusedScripts(this, 1, Result);
                return;
            }

            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            GiveItemTrigger NewTrigger = new GiveItemTrigger(Logic);
            NewTrigger._Item = _Item;
            NewTrigger._Quantity = _Quantity;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Item"),
        DescriptionAttribute("The item or the weapon to give, among those of Content/Life Sim.")]
        public LogicListedName Item
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.Gear, _Item);
            }
            set
            {
                _Item = value.Name;
            }
        }

        [CategoryAttribute("Item"),
        DescriptionAttribute("How many the character gets. Weapons are given one at a time."),
        DefaultValueAttribute(1)]
        public int Quantity
        {
            get
            {
                return _Quantity;
            }
            set
            {
                _Quantity = value;
            }
        }

        #endregion
    }
}
