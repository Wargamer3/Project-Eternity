using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Opens a shop for the sorcerer who set off the event, as when they come to the counter. The world waits under it. Continues through Refused when nobody can shop, such as
    // in a fight. A test run in the world editor opens nothing.
    public class OpenShopTrigger : WorldTrigger
    {
        private const int RefusedOutput = 0;

        private string _Shop;

        public OpenShopTrigger(WorldLogic Logic)
            : base(Logic, "Open shop", new string[] { "Run" }, new string[] { "Refused" })
        {
            _Shop = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Shop);
        }

        public override void Load(BinaryReader BR)
        {
            _Shop = BR.ReadString();
        }

        public override void Update(int Index)
        {
            Sorcerer Customer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            PlayerOverseer ShoppingPlayer = EventPlayer.GetFreePlayer(Logic);
            if (Customer == null || ShoppingPlayer == null || _Shop == string.Empty)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No sorcerer can shop now, or no shop is set.");
                return;
            }

            if (!Logic.IsTesting())
            {
                Logic.Manager.PushScreen(new MerchantScreen(new Shop(_Shop, Customer.PlayedHours, Customer.GetRank()), Customer, ShoppingPlayer));
            }
        }

        public override MapScript CopyScript()
        {
            OpenShopTrigger NewTrigger = new OpenShopTrigger(Logic);
            NewTrigger._Shop = _Shop;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Shop"),
        DescriptionAttribute("The shop, a file of Content/Sorcerer Sim/Shops without its extension, such as Alcyon."),
        DefaultValueAttribute("")]
        public string Shop
        {
            get
            {
                return _Shop;
            }
            set
            {
                _Shop = value;
            }
        }

        #endregion
    }
}
