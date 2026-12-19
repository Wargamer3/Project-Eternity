using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public class WorldBillboardTimeline : WorldSpriteTimeline
    {
        private const string TimelineType = "World Billboard";

        public WorldBillboardTimeline()
            : this(TimelineType, "New World Billboard")
        {
        }

        private WorldBillboardTimeline(BinaryReader BR, ContentManager Content)
            : this(BR, Content, TimelineType)
        {
        }

        protected WorldBillboardTimeline(string TimelineType, string Name)
            : base(TimelineType, Name)
        {
        }

        protected WorldBillboardTimeline(BinaryReader BR, ContentManager Content, string TimelineType)
            : base(BR, Content, TimelineType)
        {
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new WorldBillboardTimeline(BR, Content);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            WorldBillboardTimeline CopiedBillboard = new WorldBillboardTimeline();
            CopiedBillboard.CopyWorldSprite(this, ActiveLayer);
            return CopiedBillboard;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            return CreateWorldSprite(new WorldBillboardTimeline(), ActiveAnimation, KeyFrame, MousePosition, 30);
        }
#endif

        private protected override void AddSprites(WorldSpriteBatch SpriteBatch, Vector2 Origin, int Frame)
        {
            SpriteBatch.Add(GetPositionFromOrigin(Origin), 1);
        }
    }
}
