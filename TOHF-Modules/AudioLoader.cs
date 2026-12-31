using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NAudio.Wave;
using TownOfHost.Modules.Extensions;
using UnityEngine;

namespace TownOfHost
{
    public class AudioLoader
    {
        private static readonly Dictionary<string, AudioClip> Cache = new();

        // CacheAllで1フレームに読む回数。1回で4096サンプルずつ読む
        private const int ReadsPerFrame = 64;

        /// <summary>
        /// 埋め込みリソースの.wavをすべてキャッシュします。
        /// 読み込みは少しずつ分けて行うので、コルーチンとして最後まで待って使います。
        /// </summary>
        public static IEnumerator CacheAll(string[] names)
        {
            foreach (var name in names)
            {
                if (!name.EndsWith(".wav")) continue;

#if DEBUG
                Logger.Info($"cache: {name}", "UtilsTexture");
#endif
                // 1つのファイルで失敗しても、残りは続くようにする
                yield return CacheOne(name).SafeWrap();
                yield return null;
            }
        }

        private static IEnumerator CacheOne(string name)
        {
            using var decoder = PcmDecoder.Open(name);
            if (decoder == null) yield break;

            // 一気に読まず、決めた量を読むたびに1フレーム譲る
            while (decoder.Read(ReadsPerFrame)) yield return null;

            // clipへの書き込みは分割できないので、読み込みとは別のフレームで行う
            yield return null;

            var clip = CreateClip(name, decoder);
            if (clip != null) Cache[name] = clip;
        }

        /// <summary>
        /// .wav形式の音声を埋め込みリソースから読み込みます。
        /// </summary>
        /// <param name="path">例: TownOfHost.Resources.Audios.</param>
        public static AudioClip LoadAudio(string path)
        {
            if (Cache.TryGetValue(path, out var cacheClip)) return cacheClip;

            using var decoder = PcmDecoder.Open(path);
            if (decoder == null) return null;

            decoder.ReadAll();

            var clip = CreateClip(path, decoder);
            if (clip == null) return null;

            Cache[path] = clip;
            return clip;
        }

        private static AudioClip CreateClip(string path, PcmDecoder decoder)
        {
            var samples = decoder.Samples;
            int frameCount = samples.Length / decoder.Channels;

            if (frameCount <= 0)
            {
                Logger.Warn($"{path}: No audio data.", "AudioLoader");
                return null;
            }

            var clip = AudioClip.Create(
                Path.GetFileNameWithoutExtension(path),
                frameCount,
                decoder.Channels,
                decoder.SampleRate,
                false);

            if (!clip.SetData(samples, 0))
            {
                UnityEngine.Object.Destroy(clip);

                Logger.Warn(
                    $"{path}: Failed to set audio data.",
                    "AudioLoader");

                return null;
            }

            return clip;
        }

        /// <summary>
        /// 1つの.wavをfloatの音声データへ読み込むもの。少しずつ読むことができる。
        /// </summary>
        private sealed class PcmDecoder : IDisposable
        {
            private const int preferredBufferSize = 4096;

            private readonly Stream stream;
            private readonly WaveFileReader reader;
            private readonly ISampleProvider provider;
            private readonly float[] buffer;
            private float[] samples;
            private int written;

            public float[] Samples => samples;
            public int Channels { get; }
            public int SampleRate { get; }

            private PcmDecoder(Stream stream, WaveFileReader reader)
            {
                this.stream = stream;
                this.reader = reader;
                provider = reader.ToSampleProvider();

                Channels = reader.WaveFormat.Channels;
                SampleRate = reader.WaveFormat.SampleRate;

                int bufferSize = preferredBufferSize - (preferredBufferSize % Channels);
                if (bufferSize == 0) bufferSize = Channels;
                buffer = new float[bufferSize];

                // reader.Lengthは音声データ部分のバイト数なので、そこからfloatの数を見積もって最初に確保しておく
                int totalSamples = (int)(reader.Length / (reader.WaveFormat.BitsPerSample / 8));
                if (totalSamples <= 0) totalSamples = bufferSize;
                samples = new float[totalSamples];
            }

            public static PcmDecoder Open(string path)
            {
                var stream = ModAssemblyInfo.ModAssembly.GetManifestResourceStream(path);

                if (stream == null)
                {
                    Logger.Warn($"{path}'s not found.", "AudioLoader");
                    return null;
                }

                var reader = new WaveFileReader(stream);
                int channels = reader.WaveFormat.Channels;

                if (channels <= 0)
                {
                    reader.Dispose();
                    stream.Dispose();

                    Logger.Warn(
                        $"{path}: Invalid channel count: {channels}",
                        "AudioLoader");

                    return null;
                }

                return new PcmDecoder(stream, reader);
            }

            /// <summary>
            /// 最大<paramref name="maxReads"/>回だけ読み進めます。まだ続きがある場合は true を返します。
            /// </summary>
            public bool Read(int maxReads)
            {
                for (int i = 0; i < maxReads; i++)
                {
                    if (!ReadStep()) return false;
                }
                return true;
            }

            public void ReadAll()
            {
                while (ReadStep()) { }
            }

            private bool ReadStep()
            {
                int read = provider.Read(buffer, 0, buffer.Length);
                if (read <= 0)
                {
                    // 見積もりより短かった分を切り落として、長さを実際のものに合わせる
                    if (written != samples.Length) Array.Resize(ref samples, written);
                    return false;
                }

                // 見積もりより長かった場合は広げる
                if (written + read > samples.Length)
                {
                    Array.Resize(ref samples, Math.Max(samples.Length * 2, written + read));
                }

                Array.Copy(buffer, 0, samples, written, read);
                written += read;
                return true;
            }

            public void Dispose()
            {
                reader.Dispose();
                stream.Dispose();
            }
        }

        public static void LoadAndPlayAudio(string path, bool loop = false, float volume = 1f)
        {
            var clip = LoadAudio(path);
            if (clip != null)
            {
                var obj = new GameObject("AudioPlayer");
                var src = obj.AddComponent<AudioSource>();
                // SFX音量設定が効くよう、SFXチャンネルへ流す
                if (SoundManager.Instance != null) src.outputAudioMixerGroup = SoundManager.Instance.SfxChannel;
                src.loop = loop;
                src.volume = volume;
                src.clip = clip;
                src.Play();
                UnityEngine.Object.Destroy(obj, clip.length + 0.1f);
            }
        }
    }
}