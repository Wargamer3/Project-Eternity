using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last move along the ground the spell gives its user is a Crawl, or several made as one: it moves while prone, as far as it can Crawl, and stays prone. Runs at
    // the Spell Cast moment, after a Travel.
    public sealed class SpellMoveCrawlsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Move Crawls";

        private int _CrawlCount = 1;

        public SpellMoveCrawlsEffect()
            : base(Name, false)
        {
        }

        public SpellMoveCrawlsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CrawlCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CrawlCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<GrantedMoveRules> ListGrantedMove = Params.SpellCastContext.ListGrantedMove;
            if (ListGrantedMove.Count == 0)
            {
                return "No move";
            }

            GrantedMoveRules LastMoveRules = ListGrantedMove[ListGrantedMove.Count - 1];
            LastMoveRules.IsCrawl = true;
            LastMoveRules.Distance = GrantedMoveRules.Distances.Feet;
            LastMoveRules.DistanceFeet = _CrawlCount * Params.BattleContext.Self.Combat.GetCrawlFeet();
            return "Crawls " + LastMoveRules.DistanceFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMoveCrawlsEffect NewEffect = new SpellMoveCrawlsEffect(Params);
            NewEffect._CrawlCount = _CrawlCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMoveCrawlsEffect CopyEffect = (SpellMoveCrawlsEffect)Copy;
            _CrawlCount = CopyEffect._CrawlCount;
        }

        #region Properties

        [Category("Move")]
        [Description("How many Crawls the move is worth.")]
        [DefaultValue(1)]
        public int CrawlCount
        {
            get
            {
                return _CrawlCount;
            }

            set
            {
                _CrawlCount = value;
            }
        }

        #endregion
    }
}
