using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A resident whose town lacks something asks a character of the household who comes by to bring some.
    /// </summary>
    public sealed class RequestGoodsBehavior : ReactionBehavior
    {
        private const string RequestGoodsGoalName = "Ask";
        private const string RequestGoodsBehaviorName = "Request Goods";
        // What a town still has enough of.
        private const int EnoughStock = 5;

        private string _Goods = "Meat|Herb|Fish";
        private int _LeastCount = 3;
        private int _MostCount = 6;
        private double _HoursToBring = 72d;

        public RequestGoodsBehavior()
            : base(RequestGoodsGoalName, RequestGoodsBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            RequestGoodsBehavior Clone = new RequestGoodsBehavior();
            CopyReaction(Clone);
            Clone._Goods = _Goods;
            Clone._LeastCount = _LeastCount;
            Clone._MostCount = _MostCount;
            Clone._HoursToBring = _HoursToBring;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Goods);
            BW.Write(_LeastCount);
            BW.Write(_MostCount);
            BW.Write(_HoursToBring);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Goods = BR.ReadString();
            _LeastCount = BR.ReadInt32();
            _MostCount = BR.ReadInt32();
            _HoursToBring = BR.ReadDouble();
        }

        // A town asks for one thing at a time.
        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            TownPerson Resident = WorkSchedule.GetPerson(Params.Owner);
            if (Resident != null && Resident.Town > 0 && TownFavors.GetRequests(Resident.Town).Count == 0 && GetMissingGoods(Resident.Town).Count > 0)
            {
                base.UpdatePrecondition(Event, Map);
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            PlayerCharacter SeenPerson = GetSeenPerson();
            TownPerson Resident = WorkSchedule.GetPerson(Params.Owner);
            List<string> ListMissing = GetMissingGoods(Resident.Town);
            if (SeenPerson == null || ListMissing.Count == 0)
            {
                return ListStep;
            }

            string Item = ListMissing[RandomHelper.Next(ListMissing.Count)];
            int Count = _LeastCount + RandomHelper.Next(_MostCount - _LeastCount + 1);
            ReputationDeeds Favor = ReputationDeeds.MinorFavor;
            if (Count * 2 > _LeastCount + _MostCount)
            {
                Favor = ReputationDeeds.ModerateFavor;
            }

            TownLife.Book.ListRequest.Add(new TownRequest(Resident.Id, Item, Count, Favor, _HoursToBring));
            TownLife.TellPlayers(Resident.Name + " asks for " + Count + " " + Item + " for " + TownLife.Book.Towns[Resident.Town].Name + ".");
            ListStep.Add(CreateReaction(SeenPerson));
            return ListStep;
        }

        protected override bool ReactsTo(Attitudes Attitude)
        {
            return Attitude >= Attitudes.Indifferent;
        }

        private List<string> GetMissingGoods(int Town)
        {
            List<string> ListMissing = new List<string>();
            foreach (string Item in _Goods.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (TownLife.Book.CountOf(Town, Item, null) < EnoughStock)
                {
                    ListMissing.Add(Item);
                }
            }

            return ListMissing;
        }

        #region Properties

        [Category("Request")]
        [Description("What the resident can ask for, separated by |.")]
        [DefaultValue("Meat|Herb|Fish")]
        public string Goods
        {
            get
            {
                return _Goods;
            }

            set
            {
                _Goods = value;
            }
        }

        [Category("Request")]
        [Description("The fewest of it a resident asks for.")]
        [DefaultValue(3)]
        public int LeastCount
        {
            get
            {
                return _LeastCount;
            }

            set
            {
                _LeastCount = value;
            }
        }

        [Category("Request")]
        [Description("The most of it a resident asks for. The larger requests are moderate favors, the others minor ones.")]
        [DefaultValue(6)]
        public int MostCount
        {
            get
            {
                return _MostCount;
            }

            set
            {
                _MostCount = value;
            }
        }

        [Category("Request")]
        [Description("How many hours the household has to bring it.")]
        [DefaultValue(72d)]
        public double HoursToBring
        {
            get
            {
                return _HoursToBring;
            }

            set
            {
                _HoursToBring = value;
            }
        }

        #endregion
    }
}
