using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The other monsters around are hurt too, less and less with the distance. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class SpreadDamageEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Spread Damage";
        private const float DefaultNearPercent = 50f;
        private const float DefaultNearRange = 50f;
        private const float DefaultRange = 300f;

        private float _NearPercent;
        private float _NearRange;
        private float _Range;

        public SpreadDamageEffect()
            : this(null)
        {
        }

        public SpreadDamageEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _NearPercent = DefaultNearPercent;
            _NearRange = DefaultNearRange;
            _Range = DefaultRange;
        }

        protected override void Load(BinaryReader BR)
        {
            _NearPercent = BR.ReadSingle();
            _NearRange = BR.ReadSingle();
            _Range = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_NearPercent);
            BW.Write(_NearRange);
            BW.Write(_Range);
        }

        protected override string DoExecuteEffect()
        {
            WeaponPowerContext Context = Params.GlobalContext;
            foreach (DungeonMonster OtherMonster in new List<DungeonMonster>(Context.ListMonster))
            {
                float Distance = Vector3.Distance(OtherMonster.Position, Context.User.Position);
                if (OtherMonster == Context.Target || Distance >= _Range || !OtherMonster.CanBeHitByItem())
                {
                    continue;
                }

                float Percent = _NearPercent;
                if (Distance >= _NearRange)
                {
                    Percent = Math.Max(1f, _NearPercent * (_Range - Distance) / (_Range - _NearRange));
                }

                int Damage = (int)(Context.Damage * Percent / 100f);
                if (Damage > 0)
                {
                    OtherMonster.ReceiveShotHit(Damage, Context.User.Weapon.Element, Context.HitId, false);
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            SpreadDamageEffect NewEffect = new SpreadDamageEffect(Params);
            NewEffect._NearPercent = _NearPercent;
            NewEffect._NearRange = _NearRange;
            NewEffect._Range = _Range;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpreadDamageEffect CopiedEffect = (SpreadDamageEffect)Copy;
            _NearPercent = CopiedEffect._NearPercent;
            _NearRange = CopiedEffect._NearRange;
            _Range = CopiedEffect._Range;
        }

        #region Properties

        [Category("Damage"),
        Description("The share of the damage the nearest monsters take, in percent."),
        DefaultValue(DefaultNearPercent)]
        public float NearPercent
        {
            get
            {
                return _NearPercent;
            }
            set
            {
                _NearPercent = value;
            }
        }

        [Category("Damage"),
        Description("How near the player that share is whole."),
        DefaultValue(DefaultNearRange)]
        public float NearRange
        {
            get
            {
                return _NearRange;
            }
            set
            {
                _NearRange = value;
            }
        }

        [Category("Damage"),
        Description("How far from the player the monsters are hurt."),
        DefaultValue(DefaultRange)]
        public float Range
        {
            get
            {
                return _Range;
            }
            set
            {
                _Range = value;
            }
        }

        #endregion
    }
}
