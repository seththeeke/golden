using System;
using System.Collections.Generic;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>Plays cues from the bank on a fixed pool of voices and pauses all sound with the game (docs/specs/12-audio-feedback.md rule 3.2).</summary>
    public sealed class AudioCuePlayer : MonoBehaviour, IGameRootConsumer
    {
        private const float MinPitch = 0.01f;
        private const int HistoryLimit = 256;

        [SerializeField] private AudioCueBank? bank;

        private readonly Dictionary<AudioCueId, AudioClip> _placeholders = new Dictionary<AudioCueId, AudioClip>();
        private readonly Dictionary<AudioCueId, float> _lastPlaySeconds = new Dictionary<AudioCueId, float>();
        private readonly Dictionary<AudioCueId, int> _lastClipIndex = new Dictionary<AudioCueId, int>();
        private readonly List<AudioCueId> _history = new List<AudioCueId>();
        private readonly System.Random _random = new System.Random();
        private AudioSource[] _sources = Array.Empty<AudioSource>();
        private float[] _startSeconds = Array.Empty<float>();
        private float[] _endSeconds = Array.Empty<float>();
        private int[] _loopHandles = Array.Empty<int>();
        private AudioCueId[] _loopCues = Array.Empty<AudioCueId>();
        private int _nextHandle = 1;
        private GameSession? _session;
        private AudioCueId? _lastPlayed;
        private AudioClip? _lastClip;

        /// <summary>Voices playing a one-shot or holding a loop.</summary>
        public int BusyVoices
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _sources.Length; i++)
                {
                    if (IsBusy(i))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>The cue of the most recent play or loop start; null before the first.</summary>
        public AudioCueId? LastPlayed => _lastPlayed;

        /// <summary>The bank this player reads; for tests.</summary>
        internal AudioCueBank? Bank => bank;

        /// <summary>The clip of the most recent play or loop start; for tests.</summary>
        internal AudioClip? LastClip => _lastClip;

        /// <summary>The last cues played or looped since <see cref="ClearHistory"/>, oldest first, at most 256; for tests.</summary>
        internal IReadOnlyList<AudioCueId> History => _history;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _session = session;
        }

        /// <summary>Plays <paramref name="cue"/> once; false when skipped by the minimum interval or when no voice is available.</summary>
        public bool Play(AudioCueId cue, float pitchScale = 1f, AudioClip[]? clipsOverride = null)
        {
            EnsureBuilt();
            if (bank == null || _sources.Length == 0)
            {
                return false;
            }

            var entry = bank.Entry(cue);
            var now = Time.time;
            if (_lastPlaySeconds.TryGetValue(cue, out var last) && now - last < entry.MinIntervalSeconds)
            {
                return false;
            }

            var voice = OneShotVoice();
            if (voice < 0)
            {
                return false;
            }

            var clip = PickClip(cue, clipsOverride ?? entry.Clips);
            var pitch = RandomPitch(entry) * pitchScale;
            StartVoice(voice, clip, entry.Volume, pitch, false);
            _endSeconds[voice] = now + (clip.length / Mathf.Max(Mathf.Abs(pitch), MinPitch));
            _lastPlaySeconds[cue] = now;
            Record(cue, clip);
            return true;
        }

        /// <summary>Starts <paramref name="cue"/> looping and returns its handle; the existing handle when the cue already loops, 0 when no voice is available.</summary>
        public int StartLoop(AudioCueId cue, AudioClip[]? clipsOverride = null)
        {
            EnsureBuilt();
            if (bank == null || _sources.Length == 0)
            {
                return 0;
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                if (_loopHandles[i] != 0 && _loopCues[i] == cue)
                {
                    return _loopHandles[i];
                }
            }

            var entry = bank.Entry(cue);
            var voice = OneShotVoice();
            if (voice < 0)
            {
                return 0;
            }

            var clip = PickClip(cue, clipsOverride ?? entry.Clips);
            StartVoice(voice, clip, entry.Volume, RandomPitch(entry), true);
            _endSeconds[voice] = 0f;
            _loopHandles[voice] = _nextHandle++;
            _loopCues[voice] = cue;
            Record(cue, clip);
            return _loopHandles[voice];
        }

        /// <summary>Stops the loop started with <paramref name="handle"/> and frees its voice; an unknown handle does nothing.</summary>
        public void StopLoop(int handle)
        {
            if (handle == 0)
            {
                return;
            }

            for (var i = 0; i < _sources.Length; i++)
            {
                if (_loopHandles[i] == handle)
                {
                    _sources[i].Stop();
                    _sources[i].loop = false;
                    _loopHandles[i] = 0;
                    _endSeconds[i] = 0f;
                    return;
                }
            }
        }

        /// <summary>Sets the bank and builds the voices; for tests and Editor tooling.</summary>
        internal void Configure(AudioCueBank? bank)
        {
            this.bank = bank;
            EnsureBuilt();
        }

        /// <summary>Empties <see cref="History"/>; for tests.</summary>
        internal void ClearHistory() => _history.Clear();

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_sources.Length > 0 || bank == null)
            {
                return;
            }

            var count = Mathf.Max(1, bank.VoiceCount);
            _sources = new AudioSource[count];
            _startSeconds = new float[count];
            _endSeconds = new float[count];
            _loopHandles = new int[count];
            _loopCues = new AudioCueId[count];
            for (var i = 0; i < count; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                _sources[i] = source;
            }
        }

        /// <summary>Stops and disables every voice while presentation is hidden (docs/specs/10-hud-and-devtools.md rule 3.4.5); loops are released.</summary>
        private void OnDisable()
        {
            for (var i = 0; i < _sources.Length; i++)
            {
                _sources[i].Stop();
                _sources[i].enabled = false;
                _loopHandles[i] = 0;
                _endSeconds[i] = 0f;
            }
        }

        /// <summary>Re-enables the voices.</summary>
        private void OnEnable()
        {
            foreach (var source in _sources)
            {
                source.enabled = true;
            }
        }

        private bool IsBusy(int voice) => _loopHandles[voice] != 0 || Time.time < _endSeconds[voice];

        /// <summary>A free voice, else the one-shot voice that started earliest; -1 when every voice holds a loop.</summary>
        private int OneShotVoice()
        {
            var earliest = -1;
            for (var i = 0; i < _sources.Length; i++)
            {
                if (!IsBusy(i))
                {
                    return i;
                }

                if (_loopHandles[i] == 0 && (earliest < 0 || _startSeconds[i] < _startSeconds[earliest]))
                {
                    earliest = i;
                }
            }

            return earliest;
        }

        private void StartVoice(int voice, AudioClip clip, float volume, float pitch, bool loop)
        {
            var source = _sources[voice];
            source.Stop();
            source.loop = loop;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.spatialBlend = 0f;
            source.Play();
            _startSeconds[voice] = Time.time;
        }

        private AudioClip PickClip(AudioCueId cue, AudioClip[] clips)
        {
            if (clips.Length == 0)
            {
                return Placeholder(cue);
            }

            var index = 0;
            if (clips.Length > 1)
            {
                var hasLast = _lastClipIndex.TryGetValue(cue, out var last) && last >= 0 && last < clips.Length;
                index = _random.Next(hasLast ? clips.Length - 1 : clips.Length);
                if (hasLast && index >= last)
                {
                    index++;
                }
            }

            _lastClipIndex[cue] = index;
            var clip = clips[index];
            return clip != null ? clip : Placeholder(cue);
        }

        private AudioClip Placeholder(AudioCueId cue)
        {
            if (!_placeholders.TryGetValue(cue, out var clip) || clip == null)
            {
                clip = PlaceholderClipFactory.Create(cue);
                _placeholders[cue] = clip;
            }

            return clip;
        }

        private float RandomPitch(AudioCueEntry entry) =>
            entry.PitchMin + ((float)_random.NextDouble() * (entry.PitchMax - entry.PitchMin));

        private void Record(AudioCueId cue, AudioClip clip)
        {
            _lastPlayed = cue;
            _lastClip = clip;
            if (_history.Count == HistoryLimit)
            {
                _history.RemoveAt(0);
            }

            _history.Add(cue);
        }

        private void Update()
        {
            if (_session != null)
            {
                AudioListener.pause = _session.Paused;
            }
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                AudioListener.pause = false;
            }

            foreach (var clip in _placeholders.Values)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }

            _placeholders.Clear();
        }
    }
}
