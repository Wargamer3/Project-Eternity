using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework.Content.Pipeline;
using Microsoft.Xna.Framework.Content.Pipeline.Graphics;
using Microsoft.Xna.Framework.Content.Pipeline.Processors;

namespace ProjectEternity.ContentProcessor
{
    [ContentProcessor(DisplayName = "Font Texture With Character Regions - Project Eternity")]
    public class CharacterRegionFontProcessor : FontTextureProcessor
    {
        private string _CharacterRegions;

        private List<char> ListCharacter;

        public CharacterRegionFontProcessor()
        {
            _CharacterRegions = "0020-007E";
            ListCharacter = new List<char>();
        }

        public override SpriteFontContent Process(Texture2DContent Input, ContentProcessorContext Context)
        {
            ListCharacter.Clear();

            foreach (string CharacterRegion in _CharacterRegions.Split(','))
            {
                string[] ArrayRegionBound = CharacterRegion.Split('-');
                int FirstCharacterCode = Convert.ToInt32(ArrayRegionBound[0], 16);
                int LastCharacterCode = Convert.ToInt32(ArrayRegionBound[ArrayRegionBound.Length - 1], 16);

                for (int C = FirstCharacterCode; C <= LastCharacterCode; C++)
                {
                    ListCharacter.Add(Convert.ToChar(C));
                }
            }

            return base.Process(Input, Context);
        }

        protected override char GetCharacterForIndex(int Index)
        {
            return ListCharacter[Index];
        }

        #region Properties

        [Category("Characters")]
        [Description("The characters of the bitmap's cells, in order, as ascending hexadecimal codes or ranges separated by commas. Replaces First Character.")]
        [DefaultValue("0020-007E")]
        public string CharacterRegions
        {
            get
            {
                return _CharacterRegions;
            }
            set
            {
                _CharacterRegions = value;
            }
        }

        #endregion
    }
}
