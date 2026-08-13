using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;

namespace WilliAIEditorPro.Services;

public static class WaveformGenerator
{
    private static readonly ConcurrentDictionary<string, float[]> _cache = new();
    private const int MaxCacheEntries = 100;

    public static float[] GeneratePeaks(string filePath, int peakCount)
    {
        if (!_cache.TryGetValue($"{filePath}:{peakCount}", out var cached))
        {
            if (!File.Exists(filePath))
            {
                cached = new float[peakCount];
            }
            else
            {
                cached = ComputePeaks(filePath, peakCount);
            }

            if (_cache.Count >= MaxCacheEntries)
            {
                var firstKey = _cache.Keys.FirstOrDefault();
                if (firstKey != null) _cache.TryRemove(firstKey, out _);
            }
            _cache[$"{filePath}:{peakCount}"] = cached;
        }

        return cached;
    }

    public static async Task<float[]> GeneratePeaksAsync(string filePath, int peakCount)
    {
        return await Task.Run(() => GeneratePeaks(filePath, peakCount));
    }

    public static void ClearCache()
    {
        _cache.Clear();
    }

    private static float[] ComputePeaks(string filePath, int peakCount)
    {
        var peaks = new float[peakCount];

        try
        {
            var bytes = File.ReadAllBytes(filePath);
            if (bytes.Length < 44) return peaks;

            // Parse WAV header
            int dataOffset = FindDataChunk(bytes);
            if (dataOffset < 0) return peaks;

            int sampleRate = BitConverter.ToInt32(bytes, 24);
            short bitsPerSample = BitConverter.ToInt16(bytes, 34);
            short channels = BitConverter.ToInt16(bytes, 22);
            int bytesPerSample = bitsPerSample / 8;
            int blockAlign = channels * bytesPerSample;
            int sampleCount = (bytes.Length - dataOffset) / blockAlign;

            if (sampleCount <= 0) return peaks;

            int samplesPerPeak = Math.Max(1, sampleCount / peakCount);
            float maxAmplitude = (1 << (bitsPerSample - 1)) - 1;

            for (int i = 0; i < peakCount; i++)
            {
                int start = dataOffset + i * samplesPerPeak * blockAlign;
                int end = Math.Min(start + samplesPerPeak * blockAlign, bytes.Length);
                
                float maxSample = 0f;
                
                for (int s = start; s + blockAlign <= end; s += blockAlign)
                {
                    float sample = 0f;
                    
                    if (bitsPerSample == 16)
                    {
                        short value = BitConverter.ToInt16(bytes, s);
                        sample = Math.Abs(value) / (float)maxAmplitude;
                    }
                    else if (bitsPerSample == 32)
                    {
                        float value = BitConverter.ToSingle(bytes, s);
                        sample = Math.Abs(value);
                    }
                    
                    if (sample > maxSample) maxSample = sample;
                }
                
                peaks[i] = Math.Clamp(maxSample, 0f, 1f);
            }
        }
        catch
        {
            // Return zeros on any error
        }

        return peaks;
    }

    private static int FindDataChunk(byte[] bytes)
    {
        for (int i = 12; i < bytes.Length - 8; i++)
        {
            if (bytes[i] == 'd' && bytes[i+1] == 'a' && bytes[i+2] == 't' && bytes[i+3] == 'a')
            {
                return i + 8;
            }
        }
        return -1;
    }
}