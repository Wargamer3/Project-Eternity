using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where the ground is already difficult terrain, the last zone added to the spell makes it greater difficult terrain. Added after the Spell Zone effect.
    public sealed class SpellZoneWorsensTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Worsens Terrain";

        public SpellZoneWorsensTerrainEffect()
            : base(Name, false)
        {
        }

        public SpellZoneWorsensTerrainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].WorsensTerrain = true;
            }

            return "Worsens the terrain";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneWorsensTerrainEffect NewEffect = new SpellZoneWorsensTerrainEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
