using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A place light or darkness comes from in an encounter: a creature a lasting spell affects, a zone of a spell, or a lit item its carrier holds.
    // Bright light around a creature sheds dim light beyond it, and the light of a zone dims out to twice its size. A light can shine in a cone toward where its carrier faces.
    public class EncounterLightSource
    {
        public readonly SpellLight.LightChanges LightChange;
        // The rank of the spell or of the magical item. 0 for a light that is not magical, which any magical darkness keeps out.
        public readonly int Rank;
        public readonly bool ConcealsFromDarkvision;
        // The creature the light surrounds. Null for the light of a zone.
        private readonly PlayerCharacter LitCreature;
        private readonly SpellZone LitZone;
        private readonly int BrightRadiusFeet;
        private readonly int DimRadiusFeet;
        private readonly bool IsCone;

        public EncounterLightSource(ActiveSpell SourceSpell, PlayerCharacter LitCreature)
        {
            LightChange = SourceSpell.Light.LightChange;
            Rank = SourceSpell.CastRank + Convert.ToInt32(SourceSpell.Light.OvercomesOwnRank);
            ConcealsFromDarkvision = SourceSpell.Light.ConcealsFromDarkvision;
            this.LitCreature = LitCreature;
            BrightRadiusFeet = SourceSpell.Light.RadiusFeet;
            DimRadiusFeet = SourceSpell.Light.RadiusFeet;
        }

        public EncounterLightSource(ActiveSpell SourceSpell, SpellZone LitZone)
        {
            LightChange = SourceSpell.Light.LightChange;
            Rank = SourceSpell.CastRank + Convert.ToInt32(SourceSpell.Light.OvercomesOwnRank);
            ConcealsFromDarkvision = SourceSpell.Light.ConcealsFromDarkvision;
            this.LitZone = LitZone;
        }

        public EncounterLightSource(ItemLight CarriedLight, PlayerCharacter Carrier)
        {
            LightChange = SpellLight.LightChanges.ShedsBrightLight;
            Rank = CarriedLight.Rank;
            LitCreature = Carrier;
            BrightRadiusFeet = CarriedLight.BrightRadiusFeet;
            DimRadiusFeet = CarriedLight.DimRadiusFeet;
            IsCone = CarriedLight.IsCone;
        }

        // True when the point, in the frame of the map given, stands in the light's area: its bright light for a light that sheds one.
        public bool Contains(Vector3 Position, MapInfo Frame)
        {
            if (LitZone != null)
            {
                return LitZone.GetArea(Frame).Contains(Position);
            }

            return BrightRadiusFeet > 0 && GetCreatureArea(Frame, BrightRadiusFeet).Contains(Position);
        }

        // True when the point stands where the light sheds dim light: beyond its bright light, out to twice the size of a zone.
        public bool ContainsInDimLight(Vector3 Position, MapInfo Frame)
        {
            if (LitZone != null)
            {
                SpellDamageArea ZoneArea = LitZone.GetArea(Frame).GetPieceAt(Position);
                return new SpellDamageArea(Frame, ZoneArea.Shape, ZoneArea.Origin, ZoneArea.Direction, ZoneArea.Size * 2f, ZoneArea.HalfWidth * 2f).Contains(Position);
            }

            return GetCreatureArea(Frame, BrightRadiusFeet + DimRadiusFeet).Contains(Position);
        }

        // The area around the lit creature, in the frame of the map given: a sphere, or a cone toward where it faces.
        private SpellDamageArea GetCreatureArea(MapInfo Frame, int RadiusFeet)
        {
            Vector3 LitCreaturePosition = CombatFrame.PositionIn(LitCreature, Frame);
            if (IsCone)
            {
                float Yaw = ThirdPersonRig.YawOf(LitCreature.RotationMatrix);
                Vector3 FacingDirection = new Vector3(System.MathF.Sin(Yaw), System.MathF.Cos(Yaw), 0f);
                return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cone, LitCreaturePosition, FacingDirection, PracticeMath.ToUnits(RadiusFeet), 0f);
            }

            return new SpellDamageArea(Frame, LitCreaturePosition, PracticeMath.ToUnits(RadiusFeet));
        }
    }
}
