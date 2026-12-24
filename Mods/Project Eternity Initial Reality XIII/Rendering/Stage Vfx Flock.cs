using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A drawing shown many times in a frame that the graphics card places itself, for the one that has too many points to be placed here: the ice.
    /// </summary>
    public sealed class StageVfxFlock
    {
        private readonly VertexBuffer DrawingVertexBuffer;
        private readonly IndexBuffer DrawingIndexBuffer;
        private readonly DynamicVertexBuffer MemberBuffer;
        private readonly VertexBufferBinding[] ArrayBinding;
        private readonly StageVfxMember[] ArrayMember;
        private readonly int TriangleCount;

        public int MemberCount { get; private set; }

        public StageVfxFlock(GraphicsDevice Device, StageVfxVertex[] ArrayVertex, uint[] ArrayIndex, int MostMembers)
        {
            DrawingVertexBuffer = new VertexBuffer(Device, StageVfxVertex.Declaration, ArrayVertex.Length, BufferUsage.WriteOnly);
            DrawingVertexBuffer.SetData(ArrayVertex);
            DrawingIndexBuffer = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, ArrayIndex.Length, BufferUsage.WriteOnly);
            DrawingIndexBuffer.SetData(ArrayIndex);
            TriangleCount = ArrayIndex.Length / 3;
            ArrayMember = new StageVfxMember[MostMembers];
            MemberBuffer = new DynamicVertexBuffer(Device, StageVfxMember.Declaration, MostMembers, BufferUsage.WriteOnly);
            ArrayBinding = new VertexBufferBinding[]
            {
                new VertexBufferBinding(DrawingVertexBuffer),
                new VertexBufferBinding(MemberBuffer, 0, 1),
            };
        }

        public void Clear()
        {
            MemberCount = 0;
        }

        public void Add(StageVfxMember Member)
        {
            ArrayMember[MemberCount] = Member;
            MemberCount++;
        }

        /// <summary>
        /// Draws the copies that were added, in their order, with the shader that was just applied.
        /// </summary>
        public void Draw(GraphicsDevice Device)
        {
            MemberBuffer.SetData(ArrayMember, 0, MemberCount, SetDataOptions.Discard);
            Device.SetVertexBuffers(ArrayBinding);
            Device.Indices = DrawingIndexBuffer;
            Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, TriangleCount, MemberCount);
        }

        public void Dispose()
        {
            DrawingVertexBuffer.Dispose();
            DrawingIndexBuffer.Dispose();
            MemberBuffer.Dispose();
        }
    }
}
