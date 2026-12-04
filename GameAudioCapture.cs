using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using FMOD;
using FMODUnity;

namespace BD2CutsceneViewer
{
    internal sealed class GameAudioCapture
    {
        private readonly ChannelGroup master;
        private DSP dsp;
        private readonly DSP_READ_CALLBACK read;
        private readonly ConcurrentQueue<Packet> pool = new ConcurrentQueue<Packet>();
        private readonly BlockingCollection<Packet> packets = new BlockingCollection<Packet>();
        private readonly Stopwatch clock = new Stopwatch();
        private float[] scratch;
        private readonly Task writer;
        private bool detached;
        private int skipped;
        private long capturedFrames;
        internal readonly int SampleRate;
        internal string Summary => $"{capturedFrames} stereo sample frames at {SampleRate} Hz, {skipped} skipped blocks";

        internal GameAudioCapture(string path)
        {
            var system = RuntimeManager.CoreSystem;
            Check(system.getSoftwareFormat(out SampleRate, out _, out _));
            Check(system.getDSPBufferSize(out uint blockSize, out _));
            Check(system.getMasterChannelGroup(out master));
            scratch = new float[blockSize * 8];
            for (int i = 0; i < 64; i++) pool.Enqueue(new Packet((int)blockSize));
            read = CopyMix;
            var desc = new DSP_DESCRIPTION
            {
                name = new byte[32], numinputbuffers = 1, numoutputbuffers = 1, read = read
            };
            Check(system.createDSP(ref desc, out dsp));
            try
            {
                var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                writer = Task.Factory.StartNew(() => WritePackets(output), CancellationToken.None,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default);
                clock.Start();
                Check(master.addDSP((int)CHANNELCONTROL_DSP_INDEX.HEAD, dsp));
            }
            catch
            {
                dsp.release();
                packets.CompleteAdding();
                writer?.GetAwaiter().GetResult();
                throw;
            }
        }

        private RESULT CopyMix(ref DSP_STATE state, IntPtr input, IntPtr output, uint length,
            int channels, ref int outputChannels)
        {
            outputChannels = channels;
            int samples = (int)length * channels;
            if (samples == 0) return RESULT.OK;
            if (scratch.Length < samples) scratch = new float[samples];
            Marshal.Copy(input, scratch, 0, samples);
            // Pass the mix through even when no recording buffer is available.
            Marshal.Copy(scratch, 0, output, samples);

            if (!pool.TryDequeue(out var packet))
            {
                skipped++;
                return RESULT.OK;
            }
            packet.Frames = (int)length;
            if (packet.Stereo.Length < length * 2) packet.Stereo = new float[length * 2];
            packet.EndFrame = (long)(clock.Elapsed.TotalSeconds * SampleRate);
            for (int i = 0, src = 0; i < packet.Frames; i++, src += channels)
            {
                // FMOD can change the bus width between silence, dialogue and music.
                float left = scratch[src];
                float right = channels == 1 ? left : scratch[src + 1];
                if (channels >= 3)
                {
                    left += 0.7071f * scratch[src + 2];
                    right += 0.7071f * scratch[src + 2];
                    for (int ch = 4; ch < channels; ch++)
                    {
                        if ((ch & 1) == 0) left += 0.5f * scratch[src + ch];
                        else right += 0.5f * scratch[src + ch];
                    }
                }
                packet.Stereo[2 * i] = left;
                packet.Stereo[2 * i + 1] = right;
            }
            packets.Add(packet);
            return RESULT.OK;
        }

        private void WritePackets(Stream output)
        {
            using (output)
            {
                byte[] bytes = new byte[8192];
                byte[] silence = new byte[8192];
                long written = 0;
                foreach (var packet in packets.GetConsumingEnumerable())
                {
                    // Preserve silent gaps if the mixer slept or a block could not be queued.
                    long gap = packet.EndFrame - packet.Frames - written;
                    if (gap > SampleRate / 10)
                    {
                        for (long remaining = gap * 8; remaining > 0; remaining -= silence.Length)
                            output.Write(silence, 0, (int)Math.Min(remaining, silence.Length));
                        written += gap;
                    }
                    int count = packet.Frames * 8;
                    if (bytes.Length < count) bytes = new byte[count];
                    Buffer.BlockCopy(packet.Stereo, 0, bytes, 0, count);
                    output.Write(bytes, 0, count);
                    written += packet.Frames;
                    capturedFrames += packet.Frames;
                    pool.Enqueue(packet);
                }
            }
        }

        internal void Stop()
        {
            lock (packets)
            {
                if (detached) return;
                Check(master.removeDSP(dsp));
                Check(dsp.release());
                packets.CompleteAdding();
                detached = true;
            }
        }

        internal void Finish()
        {
            Stop();
            writer.GetAwaiter().GetResult();
        }

        internal bool HasAudio => capturedFrames > 0;

        private static void Check(RESULT result)
        {
            if (result != RESULT.OK) throw new IOException("FMOD capture: " + result);
        }

        private sealed class Packet
        {
            internal int Frames;
            internal long EndFrame;
            internal float[] Stereo;
            internal Packet(int frames) { Stereo = new float[frames * 2]; }
        }
    }
}
