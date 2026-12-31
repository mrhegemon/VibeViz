using System;

namespace XrMusicViz.Core
{
    /// <summary>
    /// A four-bar performance on the synth's sixteenth-note clock. Inputs sound live and are
    /// stored on the next grid line. Only the committed mix plays while a pass is in progress.
    /// The synth serializes all edits and clock advances under its DSP lock.
    /// </summary>
    public sealed class PerformanceLoop
    {
        public const int Steps = 4 * 16;
        public const int Pads = 8;

        public readonly struct HarpNote
        {
            public readonly bool Active;
            public readonly float Pitch, Filter;

            public HarpNote(float pitch, float filter)
            {
                Active = true;
                Pitch = pitch;
                Filter = filter;
            }
        }

        // Preallocate the mix, work space and one level of undo. No audio samples are stored.
        sealed class Pattern
        {
            public readonly float[] Hits = new float[Steps * Pads];
            public readonly HarpNote[] Harp = new HarpNote[Steps];
            public bool HasNotes;

            public void CopyFrom(Pattern source)
            {
                source.Hits.CopyTo(Hits, 0);
                source.Harp.CopyTo(Harp, 0);
                HasNotes = source.HasNotes;
            }
        }

        Pattern _mix = new Pattern();
        Pattern _take = new Pattern();
        Pattern _previous = new Pattern();
        bool _canUndo, _changed, _deferStep;
        int _remaining;

        public bool Recording => _remaining > 0;
        public bool HasLoop => _mix.HasNotes;
        public bool CanUndo => Recording || _canUndo;
        public bool UndoClear => !Recording && _canUndo && !HasLoop;
        public int Revision { get; private set; }
        public int Step { get; private set; }

        public void Begin()
        {
            if (Recording) return;
            _take.CopyFrom(_mix);
            _changed = false;
            _remaining = Steps;
        }

        public void RecordPad(int pad, float velocity)
        {
            if (!Recording || (uint)pad >= Pads || velocity <= 0f) return;
            _take.Hits[Step * Pads + pad] = velocity;
            _changed = true;
        }

        public void RecordHarp(float pitch, float filter)
        {
            if (!Recording) return;
            _take.Harp[Step] = new HarpNote(pitch, filter);
            _changed = true;
        }

        public void Finish()
        {
            if (!Recording) return;
            _remaining = 0;
            if (!_changed)
            {
                if (!HasLoop) Step = 0;
                return;
            }
            // An early finish must not echo a live hit at the very next boundary.
            Commit(deferStep: true);
        }

        void Commit(bool deferStep)
        {
            Pattern spare = _previous;
            _previous = _mix;
            _mix = _take;
            _take = spare;
            _mix.HasNotes = true;
            Revision++;
            _canUndo = true;
            _deferStep = deferStep;
        }

        public void Undo()
        {
            if (Recording) _remaining = 0;
            else if (_canUndo)
            {
                Pattern spare = _mix;
                _mix = _previous;
                _previous = spare;
                _canUndo = _deferStep = false;
                Revision++;
            }
            if (!HasLoop) Step = 0;
        }

        public void Clear()
        {
            // Preserve a partial take too. Repeating Clear must not erase the recovery copy.
            Finish();
            if (!HasLoop) return;
            Pattern spare = _previous;
            _previous = _mix;
            _mix = spare;
            _canUndo = true;
            Revision++;
            ResetMix();
        }

        void ResetMix()
        {
            _remaining = Step = 0;
            _deferStep = _mix.HasNotes = false;
            Array.Clear(_mix.Hits, 0, _mix.Hits.Length);
            Array.Clear(_mix.Harp, 0, _mix.Harp.Length);
        }

        public void CopyTo(SynthPerformance snapshot)
        {
            _mix.Hits.CopyTo(snapshot.Hits, 0);
            _mix.Harp.CopyTo(snapshot.Harp, 0);
        }

        public void Restore(SynthPerformance snapshot)
        {
            ResetMix();
            _canUndo = false;
            snapshot.Hits.CopyTo(_mix.Hits, 0);
            snapshot.Harp.CopyTo(_mix.Harp, 0);
            foreach (float velocity in _mix.Hits) _mix.HasNotes |= velocity > 0f;
            foreach (HarpNote note in _mix.Harp) _mix.HasNotes |= note.Active;
            Revision++;
        }

        /// <summary>Consume the returned pad velocities before the next edit.</summary>
        public ReadOnlySpan<float> Advance(out HarpNote harp)
        {
            harp = default;
            if (!Recording && !HasLoop) return default;
            Pattern source = _deferStep ? _previous : _mix;
            _deferStep = false;
            int step = Step;
            Step = (step + 1) % Steps;
            if (Recording && --_remaining == 0 && _changed) Commit(deferStep: false);

            if (!source.HasNotes) return default;
            harp = source.Harp[step];
            return new ReadOnlySpan<float>(source.Hits, step * Pads, Pads);
        }
    }
}
