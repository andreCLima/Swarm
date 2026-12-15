using System.Buffers.Binary;
using System.Security.Cryptography;
using ArtificialAnts.Core;

namespace ArtificialAnts.Simulation;

public sealed class SeededRandom(ulong seed) : IRandomSource
{
    public ulong Draw(RandomStream stream, long tick, long entityId, uint purpose, uint drawIndex)
    {
        Span<byte> input = stackalloc byte[36];
        BinaryPrimitives.WriteUInt64LittleEndian(input, seed);
        BinaryPrimitives.WriteInt32LittleEndian(input[8..], (int)stream);
        BinaryPrimitives.WriteInt64LittleEndian(input[12..], tick);
        BinaryPrimitives.WriteInt64LittleEndian(input[20..], entityId);
        BinaryPrimitives.WriteUInt32LittleEndian(input[28..], purpose);
        BinaryPrimitives.WriteUInt32LittleEndian(input[32..], drawIndex);
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(input, digest);
        return BinaryPrimitives.ReadUInt64LittleEndian(digest);
    }
}
