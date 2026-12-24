using Overlayer.Tag.Core;
using System;
using UnityEngine;

namespace Overlayer.Module.ADOFAI.Tag.Gameplay;

public static class Spectrum {
    private const int MinSize = 64;

    // One reading per size: 64, 128 .. 2048. A visualizer asks for every band separately, so only the first
    // request of a frame goes to the game.
    private static readonly Reading[] readings = new Reading[6];

    private sealed class Reading(int size) {
        private readonly float[] bands = new float[size];
        private int frame = -1;
        private bool playing;

        /// <summary>This frame's bands, null while not playing. All zero without a song.</summary>
        public float[] Bands() {
            int now = UnityEngine.Time.frameCount;
            if(now != frame) {
                frame = now;
                playing = Core.IsPlaying;
                if(playing) Refresh();
            }
            return playing ? bands : null;
        }

        private void Refresh() {
            try {
                if(Song.Source is { } song) {
                    song.GetSpectrumData(bands, 0, FFTWindow.BlackmanHarris);
                    return;
                }
            } catch { }
            Array.Clear(bands, 0, bands.Length);
        }
    }

    private static float[] Read(int size) {
        int slot = 0;
        while(slot < readings.Length - 1 && MinSize << slot < size) slot++;
        return (readings[slot] ??= new Reading(MinSize << slot)).Bands();
    }

    [Tag(Desc = "Spectrum magnitude of a band (raw)")]
    public static double SpectrumBand(int band, int size = 256) {
        var bands = Read(size);
        if(bands == null) return double.NaN;
        return (uint)band < (uint)bands.Length ? bands[band] : 0;
    }

    [Tag(Desc = "Average spectrum magnitude (raw)")]
    public static double SpectrumAvg(int size = 256) {
        var bands = Read(size);
        if(bands == null) return double.NaN;
        double sum = 0;
        foreach(float band in bands) sum += band;
        return sum / bands.Length;
    }

    [Tag(Desc = "Max spectrum magnitude (raw)")]
    public static double SpectrumMax(int size = 256) {
        var bands = Read(size);
        if(bands == null) return double.NaN;
        float max = 0;
        foreach(float band in bands) {
            if(band > max) max = band;
        }
        return max;
    }
}
