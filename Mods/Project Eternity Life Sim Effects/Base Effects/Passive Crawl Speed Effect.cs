using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Crawls farther than 5 feet.
    public sealed class PassiveCrawlSpeedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Crawl Speed";

        private int _SpeedPercent = 50;

        public PassiveCrawlSpeedEffect()
            : base(Name, false)
        {
        }

        public PassiveCrawlSpeedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SpeedPercent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SpeedPercent);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.CrawlSpeedPercent = Math.Max(Combat.CrawlSpeedPercent, _SpeedPercent);
            return "Crawls at " + _SpeedPercent + "% of its Speed";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCrawlSpeedEffect NewEffect = new PassiveCrawlSpeedEffect(Params);
            NewEffect._SpeedPercent = _SpeedPercent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCrawlSpeedEffect CopyEffect = (PassiveCrawlSpeedEffect)Copy;
            _SpeedPercent = CopyEffect._SpeedPercent;
        }

        #region Properties

        [Category("Crawl")]
        [Description("How much of its Speed a Crawl goes, in percent. The best one counts.")]
        [DefaultValue(50)]
        public int SpeedPercent
        {
            get
            {
                return _SpeedPercent;
            }

            set
            {
                _SpeedPercent = value;
            }
        }

        #endregion
    }
}
