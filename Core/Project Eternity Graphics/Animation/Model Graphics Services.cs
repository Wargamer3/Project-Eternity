using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    // Supplies the existing MonoGame content reader when a model is opened outside a Game host.
    public sealed class ModelGraphicsServices : IServiceProvider, IGraphicsDeviceService
    {
        public GraphicsDevice GraphicsDevice { get; }

        public ModelGraphicsServices(GraphicsDevice Device)
        {
            GraphicsDevice = Device;
        }

        public object GetService(Type ServiceType)
        {
            if (ServiceType == typeof(IGraphicsDeviceService))
            {
                return this;
            }
            return null;
        }

        public event EventHandler<EventArgs> DeviceCreated { add { } remove { } }
        public event EventHandler<EventArgs> DeviceDisposing { add { } remove { } }
        public event EventHandler<EventArgs> DeviceReset { add { } remove { } }
        public event EventHandler<EventArgs> DeviceResetting { add { } remove { } }
    }
}
