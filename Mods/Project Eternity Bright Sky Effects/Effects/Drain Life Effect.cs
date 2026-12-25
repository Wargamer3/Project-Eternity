using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The hit can give life back to who dealt it. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class DrainLifeEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Drain Life";
        private const int DefaultChance = 25;
        private const float DefaultPercent = 2f;

        private int _Chance;
        private float _Percent;

        public DrainLifeEffect()
            : this(null)
        {
        }

        public DrainLifeEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _Chance = DefaultChance;
            _Percent = DefaultPercent;
        }

        protected override void Load(BinaryReader BR)
        {
            _Chance = BR.ReadInt32();
            _Percent = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Chance);
            BW.Write(_Percent);
        }

        protected override string DoExecuteEffect()
        {
            WeaponEffectContext Context = Params.GlobalContext;
            if (Context.Hit.Attacker == Context.User.Character.Number && Context.Monsters.MonsterRandom.Next(100) <= HitChance.Share(_Chance, Context.Hit))
            {
                Context.User.AddHP(_Percent / 100f * Context.Damage);
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            DrainLifeEffect NewEffect = new DrainLifeEffect(Params);
            NewEffect._Chance = _Chance;
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DrainLifeEffect CopiedEffect = (DrainLifeEffect)Copy;
            _Chance = CopiedEffect._Chance;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Chance"),
        Description("Chance in percent, shared between the hits of a same blow."),
        DefaultValue(DefaultChance)]
        public int Chance
        {
            get
            {
                return _Chance;
            }
            set
            {
                _Chance = value;
            }
        }

        [Category("Life"),
        Description("The life given back, in percent of the damage."),
        DefaultValue(DefaultPercent)]
        public float Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
