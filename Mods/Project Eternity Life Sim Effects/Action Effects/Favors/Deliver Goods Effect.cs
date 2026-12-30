using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user gives a resident what they asked for, from the goods of the household.
    /// </summary>
    public sealed class DeliverGoodsEffect : ActionEffect
    {
        public const string DeliverGoodsEffectName = "Deliver Goods";
        // What bringing it does to the friendship.
        private const float Gratitude = 16f;

        private string _ThankfulLines = string.Empty;

        public DeliverGoodsEffect()
            : base(DeliverGoodsEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ThankfulLines);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            DeliverGoodsEffect LoadedEffect = new DeliverGoodsEffect();
            LoadedEffect._ThankfulLines = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Params.ActivationContext.Target);
            if (Resident == null || !TownFavors.HasRequest(Resident))
            {
                return false;
            }

            TownRequest Request = TownFavors.GetRequest(Resident);
            int Owned;
            return TownLife.Game.Home.Pantry.TryGetValue(Request.Item, out Owned) && Owned >= Request.Count;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Receiver = Params.ActivationContext.Target;
            TownPerson Resident = WorkSchedule.GetPerson(Receiver);
            TownRequest Request = TownFavors.GetRequest(Resident);
            TownRecord Town = TownLife.Book.Towns[Resident.Town];
            TownLife.Game.Home.Pantry[Request.Item] -= Request.Count;
            Work.Add(Town.Stock, Request.Item, Request.Count);
            TownLife.Book.ListRequest.Remove(Request);
            Social.Talk(Receiver.RelationshipWith(Params.ActivationContext.User), Gratitude);
            SpokenLines.Say(Receiver, _ThankfulLines);
            TownLife.TellPlayers(Resident.Name + " takes the " + Request.Count + " " + Request.Item + " for " + Town.Name + ".");
            TownFavors.Thank(Town, Request.Favor);
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Answers")]
        [Description("What the resident says, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string ThankfulLines
        {
            get
            {
                return _ThankfulLines;
            }

            set
            {
                _ThankfulLines = value;
            }
        }

        #endregion
    }
}
