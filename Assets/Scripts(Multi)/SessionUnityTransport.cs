using System.Reflection;
using Unity.Netcode.Transports.UTP;

namespace FacilityEscape
{
    public sealed class SessionUnityTransport : UnityTransport
    {
        // NGO 2.13.3 resets ServerClientId before clearing the client's send queues.
        // Keep the original key so Shutdown cannot retry a batch on a closed socket.
        static readonly MethodInfo ClearQueues = typeof(UnityTransport).GetMethod(
            "ClearSendQueuesForClientId", BindingFlags.NonPublic | BindingFlags.Instance,
            null, new[] { typeof(ulong) }, null);

        public override void DisconnectLocalClient()
        {
            ulong peer = ServerClientId;
            base.DisconnectLocalClient();
            if (peer != 0 && ServerClientId == 0)
                ClearQueues?.Invoke(this, new object[] { peer });
        }
    }
}
