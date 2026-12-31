using System;
using System.IO;

namespace XrMusicViz.Core
{
    /// <summary>Versioned, fixed-size local save. Contains no audio samples, file or device data.</summary>
    public sealed class SynthPerformance
    {
        public int Groove, Scale;
        public bool Metronome, CountIn;
        public readonly BeatPattern[] Patterns = new BeatPattern[4];
        public readonly float[] Hits = new float[PerformanceLoop.Steps * PerformanceLoop.Pads];
        public readonly PerformanceLoop.HarpNote[] Harp = new PerformanceLoop.HarpNote[PerformanceLoop.Steps];

        const uint Version = 0x01505656;
        const int Size = 4 + 4 + 4 * 8 + PerformanceLoop.Steps * (4 * PerformanceLoop.Pads + 9);

        public string Encode()
        {
            using var stream = new MemoryStream(Size);
            using var writer = new BinaryWriter(stream);
            writer.Write(Version);
            writer.Write((byte)Groove);
            writer.Write((byte)Scale);
            writer.Write(Metronome);
            writer.Write(CountIn);
            foreach (BeatPattern pattern in Patterns) writer.Write(pattern.Bits);
            foreach (float hit in Hits) writer.Write(hit);
            foreach (var note in Harp)
            {
                writer.Write(note.Active);
                writer.Write(note.Pitch);
                writer.Write(note.Filter);
            }
            return Convert.ToBase64String(stream.GetBuffer(), 0, Size);
        }

        public static bool TryDecode(string encoded, out SynthPerformance result)
        {
            result = null;
            if (encoded == null || encoded.Length != (Size + 2) / 3 * 4) return false;
            byte[] data;
            try { data = Convert.FromBase64String(encoded); }
            catch (FormatException) { return false; }
            if (data.Length != Size) return false;
            using var reader = new BinaryReader(new MemoryStream(data, false));
            if (reader.ReadUInt32() != Version) return false;
            var value = new SynthPerformance { Groove = reader.ReadByte(), Scale = reader.ReadByte() };
            int click = reader.ReadByte(), count = reader.ReadByte();
            if (value.Groove >= 4 || value.Scale >= 4 || click > 1 || count > 1) return false;
            value.Metronome = click == 1;
            value.CountIn = count == 1;
            for (int i = 0; i < value.Patterns.Length; i++) value.Patterns[i] = BeatPattern.FromBits(reader.ReadUInt64());
            for (int i = 0; i < value.Hits.Length; i++)
            {
                float v = reader.ReadSingle();
                if (!(v >= 0f && v <= 1.15f)) return false;
                value.Hits[i] = v;
            }
            for (int i = 0; i < value.Harp.Length; i++)
            {
                int active = reader.ReadByte();
                float pitch = reader.ReadSingle(), filter = reader.ReadSingle();
                if (active > 1 || !(pitch >= 0f && pitch <= 1f && filter >= 0f && filter <= 1f)) return false;
                if (active == 1) value.Harp[i] = new PerformanceLoop.HarpNote(pitch, filter);
            }
            result = value;
            return true;
        }
    }
}
