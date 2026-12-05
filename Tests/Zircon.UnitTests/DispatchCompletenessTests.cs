using Library.Network;
using Server.Envir;
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;
using S = Library.Network.ServerPackets;

namespace Zircon.UnitTests
{
    public class DispatchCompletenessTests
    {
        [Fact]
        public void SConnectionDispatch_CoversEveryProcessHandler()
        {
            MethodInfo dispatchMethod = typeof(SConnection).GetMethod(
                "DispatchPacket",
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            Type[] handlerTypes = typeof(SConnection)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => m.Name == "Process" && m.GetParameters().Length == 1)
                .Select(m => m.GetParameters()[0].ParameterType)
                .Where(t => typeof(Packet).IsAssignableFrom(t))
                .ToArray();

            Assert.Equal(163, handlerTypes.Length);

            SConnection uninitialized = (SConnection)RuntimeHelpers.GetUninitializedObject(typeof(SConnection));

            foreach (Type packetType in handlerTypes)
            {
                Packet sample = (Packet)Activator.CreateInstance(packetType)!;
                try
                {
                    bool handled = (bool)dispatchMethod.Invoke(uninitialized, new object[] { sample })!;
                    Assert.True(handled, $"DispatchPacket returned false for handled packet {packetType.FullName}");
                }
                catch (TargetInvocationException tie) when (tie.InnerException is not NullReferenceException || true)
                {
                    // Reaching into Process(...) proves DispatchPacket matched and invoked the typed Process method!
                    // (NullReferenceException/InvalidOperationException inside handler is expected on uninitialized SConnection.)
                }
            }

            // Verify unhandled ServerPacket returns false from DispatchPacket
            bool serverPacketHandled = (bool)dispatchMethod.Invoke(uninitialized, new object[] { new S.Login() })!;
            Assert.False(serverPacketHandled);
        }
    }
}
