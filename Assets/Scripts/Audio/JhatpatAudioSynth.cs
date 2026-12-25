using System;
using UnityEngine;

namespace Jhatpat
{
    /// <summary>
    /// Exact procedural audio synthesizer matching the WebAudio engine, 16-step music sequencer,
    /// and all SFX tones/noise bursts from the original HTML game.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class JhatpatAudioSynth : MonoBehaviour
    {
        private enum WaveType { Sine, Square, Saw, Triangle, Noise }
        private enum FilterMode { None, LowPass, HighPass, BandPass }

        private struct Voice
        {
            public bool Active;
            public WaveType Wave;
            public FilterMode Filter;
            public float Freq0, Freq1;
            public float Vol;
            public float Dur;
            public float Elapsed;
            public float Delay;
            public float Phase;
            public float Cutoff;
            public float LpState;
            public float HpState;
            public float PrevIn;
        }

        private const int MAX_VOICES = 48;
        private readonly Voice[] _voices = new Voice[MAX_VOICES];
        private readonly object _lock = new object();

        private int _sampleRate = 48000;
        private volatile bool _soundEnabled = true;
        private volatile bool _musicEnabled = true;
        private volatile bool _musicActive = false;
        private volatile bool _musicSuppressed = false;

        // Engine DSP state
        private float _engTargetGain;
        private float _engGain;
        private float _engTargetFreq = 48f;
        private float _engFreq = 48f;
        private float _engTargetCutoff = 350f;
        private float _engCutoff = 350f;
        private float _engPhase0, _engPhase1, _engPhase2;
        private float _engLp;

        // 16-step sequencer state
        private int _mStep;
        private double _mAccum;
        private uint _noiseState = 0x12345678u;

        private static readonly float[] BarRoots = { 55f, 55f, 65.4f, 49f };
        private static readonly float[] ArpMults = { 4f, 6f, 4.76f, 8f, 7.13f, 6f };

        private void Awake()
        {
            _sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;
            var src = GetComponent<AudioSource>();
            src.playOnAwake = true;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 1f;
            // Provide a silent 1-second clip so OnAudioFilterRead is guaranteed to run on all platforms
            src.clip = AudioClip.Create("JhatpatSynthCarrier", _sampleRate, 1, _sampleRate, false);
            src.Play();
        }

        public void SetSound(bool on) => _soundEnabled = on;
        public void SetMusic(bool enabled, bool playingNow)
        {
            _musicEnabled = enabled;
            _musicActive = playingNow;
        }
        public void SetMusicSuppressed(bool suppressed) => _musicSuppressed = suppressed;

        public void SetEngine(float targetGain, float speedMetersPerSec)
        {
            _engTargetGain = targetGain;
            _engTargetFreq = 48f + speedMetersPerSec * 3.4f + (speedMetersPerSec % 9f) * 4f;
            _engTargetCutoff = 350f + speedMetersPerSec * 42f;
        }

        public void PlayTone(float f0, float dur, string type = "square", float vol = 0.12f, float f1 = -1f, float delay = 0f)
        {
            if (f1 <= 0f) f1 = f0;
            WaveType wt = type switch
            {
                "sine" => WaveType.Sine,
                "sawtooth" => WaveType.Saw,
                "triangle" => WaveType.Triangle,
                _ => WaveType.Square
            };
            SpawnVoice(new Voice
            {
                Active = true, Wave = wt, Filter = FilterMode.None,
                Freq0 = f0, Freq1 = f1, Vol = vol, Dur = Mathf.Max(0.01f, dur), Delay = delay
            });
        }

        public void PlayNoise(float dur, float cutoff, float vol, float delay = 0f, string filterType = "lowpass")
        {
            FilterMode fm = filterType switch
            {
                "highpass" => FilterMode.HighPass,
                "bandpass" => FilterMode.BandPass,
                _ => FilterMode.LowPass
            };
            SpawnVoice(new Voice
            {
                Active = true, Wave = WaveType.Noise, Filter = fm,
                Cutoff = cutoff, Vol = vol, Dur = Mathf.Max(0.01f, dur), Delay = delay
            });
        }

        public void PlayHorn()
        {
            PlayTone(420f, 0.28f, "square", 0.05f);
            PlayTone(520f, 0.28f, "square", 0.05f);
        }

        private void SpawnVoice(Voice v)
        {
            lock (_lock)
            {
                for (int i = 0; i < MAX_VOICES; i++)
                {
                    if (!_voices[i].Active) { _voices[i] = v; return; }
                }
                _voices[0] = v;
            }
        }

        private float NextWhiteNoise()
        {
            unchecked
            {
                _noiseState ^= _noiseState << 13;
                _noiseState ^= _noiseState >> 17;
                _noiseState ^= _noiseState << 5;
                return (_noiseState / 2147483648f) - 1f;
            }
        }

        private void TriggerMusicStep()
        {
            int i = _mStep % 16;
            int bar = (_mStep >> 4) % 4;
            float root = BarRoots[bar];
            if (i % 4 == 0) PlayTone(120f, 0.14f, "sine", 0.26f, 42f);
            if (i % 8 == 4) PlayNoise(0.12f, 1800f, 0.09f, 0f, "highpass");
            if ((i & 1) != 0) PlayNoise(0.03f, 7000f, 0.035f, 0f, "highpass");
            if (i == 0 || i == 3 || i == 6 || i == 8 || i == 11 || i == 14) PlayTone(root, 0.16f, "sawtooth", 0.055f, root);
            if (i == 0 || i == 3 || i == 5 || i == 8 || i == 10 || i == 13)
                PlayTone(root * ArpMults[(i * 3 + bar) % 6], 0.13f, "triangle", 0.05f);
            _mStep++;
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            float sr = _sampleRate;
            float dt = 1f / sr;
            float masterGain = _soundEnabled ? 0.5f : 0f;

            for (int n = 0; n < data.Length; n += channels)
            {
                if (_musicEnabled && _musicActive && !_musicSuppressed)
                {
                    _mAccum += dt;
                    if (_mAccum >= 0.122)
                    {
                        _mAccum -= 0.122;
                        TriggerMusicStep();
                    }
                }

                // Engine 3-oscillator lowpass synth
                _engGain   += (_engTargetGain - _engGain) * (dt / 0.08f);
                _engFreq   += (_engTargetFreq - _engFreq) * (dt / 0.05f);
                _engCutoff += (_engTargetCutoff - _engCutoff) * (dt / 0.08f);

                float engSample = 0f;
                if (_engGain > 0.0005f)
                {
                    _engPhase0 = (_engPhase0 + _engFreq * 1.0f * dt) % 1f;
                    _engPhase1 = (_engPhase1 + _engFreq * 2.02f * dt) % 1f;
                    _engPhase2 = (_engPhase2 + _engFreq * 0.5f * dt) % 1f;

                    float o0 = (_engPhase0 * 2f - 1f) * 0.50f;
                    float o1 = (_engPhase1 < 0.5f ? 1f : -1f) * 0.14f;
                    float o2 = (_engPhase2 * 2f - 1f) * 0.40f;
                    float raw = o0 + o1 + o2;
                    float alpha = Math.Min(0.95f, (2f * 3.1415926f * _engCutoff * dt) / (1f + 2f * 3.1415926f * _engCutoff * dt));
                    _engLp += alpha * (raw - _engLp);
                    engSample = _engLp * _engGain;
                }

                float mix = engSample;

                lock (_lock)
                {
                    for (int i = 0; i < MAX_VOICES; i++)
                    {
                        if (!_voices[i].Active) continue;
                        if (_voices[i].Delay > 0f)
                        {
                            _voices[i].Delay -= dt;
                            continue;
                        }

                        float t = _voices[i].Elapsed / _voices[i].Dur;
                        if (t >= 1f) { _voices[i].Active = false; continue; }
                        _voices[i].Elapsed += dt;

                        // Exponential decay matching exponentialRampToValueAtTime(0.0008, n + dur)
                        float env = _voices[i].Vol * (float)Math.Pow(0.0008 / Math.Max(0.001, _voices[i].Vol), t);
                        float sample;

                        if (_voices[i].Wave == WaveType.Noise)
                        {
                            float w = NextWhiteNoise();
                            float rc = 1f / (2f * 3.1415926f * Math.Max(40f, _voices[i].Cutoff));
                            if (_voices[i].Filter == FilterMode.LowPass)
                            {
                                float a = dt / (rc + dt);
                                _voices[i].LpState += a * (w - _voices[i].LpState);
                                sample = _voices[i].LpState;
                            }
                            else if (_voices[i].Filter == FilterMode.HighPass)
                            {
                                float a = rc / (rc + dt);
                                _voices[i].HpState = a * (_voices[i].HpState + w - _voices[i].PrevIn);
                                _voices[i].PrevIn = w;
                                sample = _voices[i].HpState;
                            }
                            else // BandPass
                            {
                                float aL = dt / (rc * 0.6f + dt);
                                _voices[i].LpState += aL * (w - _voices[i].LpState);
                                float aH = (rc * 1.4f) / (rc * 1.4f + dt);
                                _voices[i].HpState = aH * (_voices[i].HpState + _voices[i].LpState - _voices[i].PrevIn);
                                _voices[i].PrevIn = _voices[i].LpState;
                                sample = _voices[i].HpState;
                            }
                        }
                        else
                        {
                            float freq = _voices[i].Freq0 * (float)Math.Pow(_voices[i].Freq1 / Math.Max(1f, _voices[i].Freq0), t);
                            _voices[i].Phase = (_voices[i].Phase + freq * dt) % 1f;
                            float ph = _voices[i].Phase;
                            sample = _voices[i].Wave switch
                            {
                                WaveType.Sine => (float)Math.Sin(ph * 6.2831853f),
                                WaveType.Square => ph < 0.5f ? 1f : -1f,
                                WaveType.Saw => ph * 2f - 1f,
                                _ => 1f - 4f * Math.Abs(ph - 0.5f)
                            };
                        }

                        mix += sample * env;
                    }
                }

                float finalOut = Math.Max(-0.95f, Math.Min(0.95f, mix * masterGain));
                for (int c = 0; c < channels; c++)
                    data[n + c] = finalOut;
            }
        }
    }
}
