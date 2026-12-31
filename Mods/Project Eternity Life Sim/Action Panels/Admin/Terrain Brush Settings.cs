using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the Terrain tab's held brushes weigh each ground sample: the falloff from the center, the strength, the masks that protect
    // lots, doorways and ground above or below the level, the flatten level, and the materials of Paint mix. They last for the session.
    sealed class TerrainBrushSettings
    {
        // Linear fades evenly, Smooth eases in and out, Sharp keeps the effect near the center, and Flat stays full almost to the edge.
        public enum Falloffs { Linear, Smooth, Sharp, Flat }

        // OtherLots protects every lot except the one the stroke starts in. AllLots protects every lot.
        public enum LotMasks { Off, OtherLots, AllLots }

        // AboveLevel only changes ground above the level, so it cuts. BelowLevel only changes ground below it, so it fills.
        public enum HeightMasks { Off, AboveLevel, BelowLevel }

        public const int MaterialCount = 4;
        const int MaximumMixWeight = 4;

        public Falloffs Falloff;
        // From .1 to 1.
        public float Strength = 1f;
        public LotMasks LotMask;
        public bool KeepDoorways;
        public HeightMasks HeightMask;
        // Flatten and the height masks use the sampled level when there is one, otherwise the height where the stroke starts.
        public bool HasSampledLevel;
        public float SampledLevel;
        // The next click on the ground samples the level instead of brushing.
        public bool Sampling;
        // The grass, dirt, rock and snow parts of Paint mix, from 0 to 4 each.
        public readonly List<int> ListMixWeights;
        // What the ground brush paints.
        public readonly GroundBrushSettings Ground;

        public TerrainBrushSettings()
        {
            Ground = new GroundBrushSettings();
            ListMixWeights = new List<int>();
            ListMixWeights.Add(2);
            ListMixWeights.Add(2);
            ListMixWeights.Add(0);
            ListMixWeights.Add(0);
        }

        public void CycleFalloff()
        {
            switch (Falloff)
            {
                case Falloffs.Linear:
                    Falloff = Falloffs.Smooth;
                    break;

                case Falloffs.Smooth:
                    Falloff = Falloffs.Sharp;
                    break;

                case Falloffs.Sharp:
                    Falloff = Falloffs.Flat;
                    break;

                default:
                    Falloff = Falloffs.Linear;
                    break;
            }
        }

        // Changes the strength by tenths.
        public void ChangeStrength(int Step)
        {
            Strength = Math.Clamp(MathF.Round(Strength * 10f + Step) / 10f, .1f, 1f);
        }

        public void CycleLotMask()
        {
            switch (LotMask)
            {
                case LotMasks.Off:
                    LotMask = LotMasks.OtherLots;
                    break;

                case LotMasks.OtherLots:
                    LotMask = LotMasks.AllLots;
                    break;

                default:
                    LotMask = LotMasks.Off;
                    break;
            }
        }

        public void CycleHeightMask()
        {
            switch (HeightMask)
            {
                case HeightMasks.Off:
                    HeightMask = HeightMasks.AboveLevel;
                    break;

                case HeightMasks.AboveLevel:
                    HeightMask = HeightMasks.BelowLevel;
                    break;

                default:
                    HeightMask = HeightMasks.Off;
                    break;
            }
        }

        public void SetSampledLevel(float Level)
        {
            HasSampledLevel = true;
            SampledLevel = Level;
            Sampling = false;
        }

        public void ClearSampledLevel()
        {
            HasSampledLevel = false;
            Sampling = false;
        }

        // Changes one material's part of Paint mix. The mix keeps at least one material.
        public void ChangeMixWeight(int Material, int Step)
        {
            int Weight = Math.Clamp(ListMixWeights[Material] + Step, 0, MaximumMixWeight);
            int Total = GetMixTotal() - ListMixWeights[Material] + Weight;
            if (Total > 0)
            {
                ListMixWeights[Material] = Weight;
            }
        }

        int GetMixTotal()
        {
            int Total = 0;
            foreach (int MixWeight in ListMixWeights)
            {
                Total += MixWeight;
            }
            return Total;
        }

        // The blend Paint mix paints toward, with its parts adding up to 1.
        public Vector4 GetMix()
        {
            float Total = GetMixTotal();
            return new Vector4(ListMixWeights[0], ListMixWeights[1], ListMixWeights[2], ListMixWeights[3]) / Total;
        }

        public static string GetMaterialName(int Material)
        {
            switch (Material)
            {
                case 0:
                    return "Grass";

                case 1:
                    return "Dirt";

                case 2:
                    return "Rock";

                default:
                    return "Snow";
            }
        }

        public string GetMixLabel(int Material)
        {
            int Percent = Convert.ToInt32(100f * ListMixWeights[Material] / GetMixTotal());
            return GetMaterialName(Material) + " " + Percent + "%";
        }

        public string GetFalloffLabel()
        {
            return "Falloff: " + Falloff;
        }

        public string GetStrengthLabel()
        {
            return "Strength " + Convert.ToInt32(Strength * 100f) + "%";
        }

        public string GetLotMaskLabel()
        {
            switch (LotMask)
            {
                case LotMasks.OtherLots:
                    return "Protect other lots";

                case LotMasks.AllLots:
                    return "Protect all lots";

                default:
                    return "Lots not protected";
            }
        }

        public string GetHeightMaskLabel()
        {
            switch (HeightMask)
            {
                case HeightMasks.AboveLevel:
                    return "Only above level (cut)";

                case HeightMasks.BelowLevel:
                    return "Only below level (fill)";

                default:
                    return "Any height";
            }
        }

        public string GetLevelLabel()
        {
            if (Sampling)
            {
                return "Click the ground to sample";
            }
            if (HasSampledLevel)
            {
                return "Level " + SampledLevel.ToString("0.#");
            }
            return "Level: stroke start";
        }
    }
}
