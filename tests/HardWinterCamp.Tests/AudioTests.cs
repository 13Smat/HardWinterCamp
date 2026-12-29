using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class AudioTests
    {
        [Fact]
        public void AudioSettingsMuteZeroesEffectiveGains()
        {
            var s = new AudioSettingsState { MasterVolume = 0.8f, MusicVolume = 0.5f, SfxVolume = 0.7f, Muted = false };
            Assert.InRange(s.EffectiveMusicGain(), 0.39f, 0.41f);
            Assert.InRange(s.EffectiveSfxGain(), 0.55f, 0.57f);

            s.Muted = true;
            Assert.Equal(0f, s.EffectiveMusicGain());
            Assert.Equal(0f, s.EffectiveSfxGain());
        }

        [Fact]
        public void AudioSettingsClampKeepsVolumesInBounds()
        {
            var s = new AudioSettingsState { MasterVolume = 2.5f, MusicVolume = -0.4f, SfxVolume = float.NaN };
            s.Clamp();
            Assert.Equal(1f, s.MasterVolume);
            Assert.Equal(0f, s.MusicVolume);
            Assert.Equal(0f, s.SfxVolume);
        }

        [Fact]
        public void StormAndColdIncreaseWindAndLowWarmthDimsFire()
        {
            var calm = GameSim.NewRun(10, 1).State;
            calm.TodayStorm = false;
            calm.Warmth = 80;
            AmbientMixTarget calmMix = CampAudioModel.ComputeMix(calm, false, false);

            var storm = GameSim.NewRun(10, 1).State;
            storm.TodayStorm = true;
            storm.Warmth = 20;
            AmbientMixTarget stormMix = CampAudioModel.ComputeMix(storm, false, false);

            Assert.True(stormMix.WindGain > calmMix.WindGain + 0.25f);
            Assert.True(stormMix.WindPitch > calmMix.WindPitch);
            Assert.True(stormMix.FireGain < calmMix.FireGain);

            storm.Warmth = 0;
            Assert.Equal(0f, CampAudioModel.ComputeMix(storm, false, false).FireGain);
        }

        [Fact]
        public void ProceduralAudioBuffersAreFiniteNonSilentAndBounded()
        {
            float[][] clips =
            {
                AudioSynth.GenerateWindLoop(2f, 101),
                AudioSynth.GenerateFireLoop(2f, 202),
                AudioSynth.GenerateMusicLoop(4f),
                AudioSynth.GenerateUiClick(),
                AudioSynth.GenerateStoryChime()
            };

            for (int c = 0; c < clips.Length; c++)
            {
                float[] buf = clips[c];
                Assert.True(buf.Length > 100);
                float peak = 0f;
                for (int i = 0; i < buf.Length; i++)
                {
                    Assert.False(float.IsNaN(buf[i]) || float.IsInfinity(buf[i]));
                    float a = Math.Abs(buf[i]);
                    Assert.True(a <= 1f);
                    if (a > peak) peak = a;
                }
                Assert.True(peak > 0.1f, "Clip " + c + " was unexpectedly silent.");
            }
        }

        [Fact]
        public void EncodeWav16WritesValidRiffHeader()
        {
            float[] click = AudioSynth.GenerateUiClick();
            byte[] wav = AudioSynth.EncodeWav16(click);
            Assert.Equal(44 + click.Length * 2, wav.Length);
            Assert.Equal((byte)'R', wav[0]);
            Assert.Equal((byte)'I', wav[1]);
            Assert.Equal((byte)'F', wav[2]);
            Assert.Equal((byte)'F', wav[3]);
            Assert.Equal((byte)'W', wav[8]);
            Assert.Equal((byte)'A', wav[9]);
            Assert.Equal((byte)'V', wav[10]);
            Assert.Equal((byte)'E', wav[11]);
        }
    }
}
