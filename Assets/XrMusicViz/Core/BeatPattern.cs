using System;

namespace XrMusicViz.Core
{
    /// <summary>One bar of sixteenth notes. Each lane starts with step zero in its low bit.</summary>
    public readonly struct BeatPattern : IEquatable<BeatPattern>
    {
        public const int Lanes = 4;
        public const int Steps = 16;
        public const int Kick = 0, Snare = 1, Hat = 2, Bass = 3;

        readonly ulong _bits;

        public BeatPattern(ushort kick, ushort snare, ushort hat, ushort bass)
            : this(kick | ((ulong)snare << 16) | ((ulong)hat << 32) | ((ulong)bass << 48)) { }

        BeatPattern(ulong bits) => _bits = bits;
        internal ulong Bits => _bits;
        internal static BeatPattern FromBits(ulong bits) => new BeatPattern(bits);

        // Validate both coordinates before shifting. A shift by 64 would wrap to step zero.
        static ulong Mask(int lane, int step) => (uint)lane < Lanes && (uint)step < Steps
            ? 1UL << (lane * Steps + step) : 0UL;

        public bool IsEmpty => _bits == 0;
        public bool IsOn(int lane, int step) => (_bits & Mask(lane, step)) != 0;
        public BeatPattern Toggle(int lane, int step) => new BeatPattern(_bits ^ Mask(lane, step));

        public bool Equals(BeatPattern other) => _bits == other._bits;
        public override bool Equals(object obj) => obj is BeatPattern other && Equals(other);
        public override int GetHashCode() => _bits.GetHashCode();
        public static bool operator ==(BeatPattern left, BeatPattern right) => left.Equals(right);
        public static bool operator !=(BeatPattern left, BeatPattern right) => !left.Equals(right);
    }
}
