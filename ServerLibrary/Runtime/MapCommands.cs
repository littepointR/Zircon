using Library.Network;
using Server.Envir;
using Server.Models;
using System;
using System.Drawing;
using System.Threading.Tasks;

namespace Server.Runtime
{
    public abstract record MapCommand(DateTime EnqueuedUtc);

    public sealed record MapTickCommand(DateTime EnqueuedUtc, DateTime SimulationNow, long TickNumber)
        : MapCommand(EnqueuedUtc);

    public sealed record MapActionCommand(
        DateTime EnqueuedUtc,
        Action<Map> Execute,
        TaskCompletionSource<bool> Completion = null)
        : MapCommand(EnqueuedUtc);

    public sealed record CrossMapTransferCommand(
        DateTime EnqueuedUtc,
        MapObject Actor,
        Map TargetMap,
        Point TargetLocation,
        bool LeaveEffect,
        bool EnterEffect,
        TaskCompletionSource<bool> Completion)
        : MapCommand(EnqueuedUtc);

    public sealed record MapBroadcastCommand(
        DateTime EnqueuedUtc,
        Point? Origin,
        Packet Packet)
        : MapCommand(EnqueuedUtc);

    public sealed record MapPacketCommand(
        DateTime EnqueuedUtc,
        SConnection Connection,
        Packet Packet)
        : MapCommand(EnqueuedUtc);
}
