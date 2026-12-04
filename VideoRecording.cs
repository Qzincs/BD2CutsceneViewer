using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace BD2CutsceneViewer
{
    internal sealed class VideoRecording
    {
        private const int FrameRate = 30;
        private readonly Stopwatch clock = new Stopwatch();
        private readonly BlockingCollection<Frame> frames = new BlockingCollection<Frame>();
        private readonly ConcurrentQueue<byte[]> buffers = new ConcurrentQueue<byte[]>();
        private readonly Process encoder;
        private readonly GameAudioCapture audio;
        private readonly string audioPath;
        private int nextFrame;
        private int durationFrames;
        private bool discard;

        internal readonly string OutputPath;
        internal readonly int Width;
        internal readonly int Height;
        internal Task Completion { get; }
        internal string AudioSummary => audio.Summary;
        internal bool Stopping { get; private set; }

        internal VideoRecording(string directory, int costumeId, int width, int height)
        {
            Width = width;
            Height = height;
            int size = checked(width * height * 3);
            for (int i = 0; i < 3; i++)
                buffers.Enqueue(new byte[size]);

            Directory.CreateDirectory(directory);
            OutputPath = Path.Combine(directory, $"{costumeId}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.mp4");
            string temporary = Path.ChangeExtension(OutputPath, ".video.partial.mp4");
            audioPath = Path.ChangeExtension(OutputPath, ".audio.f32");
            encoder = Process.Start(new ProcessStartInfo
            {
                FileName = "ffmpeg.exe",
                Arguments = $"-hide_banner -loglevel error -n -f rawvideo -pixel_format rgb24 " +
                    $"-video_size {width}x{height} -framerate {FrameRate} -i pipe:0 -an " +
                    $"-vf vflip,pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:v libx264 -preset ultrafast " +
                    $"-crf 18 -pix_fmt yuv420p -movflags +faststart \"{temporary}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardError = true
            });
            try
            {
                audio = new GameAudioCapture(audioPath);
            }
            catch
            {
                encoder.StandardInput.Close();
                encoder.WaitForExit();
                encoder.Dispose();
                if (File.Exists(temporary)) File.Delete(temporary);
                if (File.Exists(audioPath)) File.Delete(audioPath);
                throw;
            }
            clock.Start();
            Completion = Task.Run(() => Encode(temporary));
        }

        internal bool TryGetBuffer(out int index, out byte[] buffer)
        {
            index = (int)(clock.Elapsed.TotalSeconds * FrameRate);
            buffer = null;
            return !Stopping && !Completion.IsCompleted && index >= nextFrame && buffers.TryDequeue(out buffer);
        }

        internal void Submit(int index, byte[] pixels)
        {
            nextFrame = index + 1;
            frames.Add(new Frame(index, pixels));
        }

        internal void Stop(bool cancel = false)
        {
            if (Stopping) return;
            Stopping = true;
            discard = cancel;
            clock.Stop();
            durationFrames = Math.Max(nextFrame, (int)Math.Ceiling(clock.Elapsed.TotalSeconds * FrameRate));
            try { audio.Stop(); }
            finally { frames.CompleteAdding(); }
        }

        private void Encode(string temporary)
        {
            bool videoReady = false;
            try
            {
                var errors = encoder.StandardError.ReadToEndAsync();
                byte[] previous = null;
                int written = 0;
                using (var input = encoder.StandardInput.BaseStream)
                {
                    foreach (Frame frame in frames.GetConsumingEnumerable())
                    {
                        // Repeat the last image across missed capture slots to preserve playback speed.
                        while (written < frame.Index)
                        {
                            byte[] image = previous ?? frame.Pixels;
                            input.Write(image, 0, image.Length);
                            written++;
                        }
                        input.Write(frame.Pixels, 0, frame.Pixels.Length);
                        written++;
                        // Keep the current frame for skipped capture slots and return the previous buffer to the pool.
                        if (previous != null) buffers.Enqueue(previous);
                        previous = frame.Pixels;
                    }
                    while (!discard && previous != null && written < durationFrames)
                    {
                        input.Write(previous, 0, previous.Length);
                        written++;
                    }
                }
                encoder.WaitForExit();
                string message = errors.GetAwaiter().GetResult();
                if (discard) return;
                if (encoder.ExitCode != 0)
                    throw new IOException($"FFmpeg exited with code {encoder.ExitCode}. {message}");
                if (written == 0) throw new IOException("No frames were captured.");
                videoReady = true;
                audio.Finish();
                if (!audio.HasAudio) throw new IOException("FMOD supplied no samples.");
                string combined = Path.ChangeExtension(OutputPath, ".partial.mp4");
                try
                {
                    using (var mux = Process.Start(new ProcessStartInfo
                    {
                        FileName = "ffmpeg.exe",
                        Arguments = $"-hide_banner -loglevel error -nostdin -n -i \"{temporary}\" " +
                            $"-f f32le -ar {audio.SampleRate} -ac 2 -i \"{audioPath}\" " +
                            $"-map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 192k -af apad " +
                            $"-shortest -movflags +faststart \"{combined}\"",
                        UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true
                    }))
                    {
                        string error = mux.StandardError.ReadToEnd();
                        mux.WaitForExit();
                        if (mux.ExitCode != 0) throw new IOException("Could not add game audio: " + error);
                    }
                    File.Move(combined, OutputPath);
                }
                finally
                {
                    if (File.Exists(combined)) File.Delete(combined);
                }
            }
            catch (Exception ex) when (videoReady && File.Exists(temporary))
            {
                string fallback = Path.ChangeExtension(OutputPath, ".video-only.mp4");
                File.Move(temporary, fallback);
                throw new IOException($"Audio export failed. Video saved to {fallback}. {ex.Message}", ex);
            }
            finally
            {
                encoder.Dispose();
                try { audio.Finish(); }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                    if (File.Exists(audioPath)) File.Delete(audioPath);
                }
            }
        }

        private sealed class Frame
        {
            internal readonly int Index;
            internal readonly byte[] Pixels;

            internal Frame(int index, byte[] pixels)
            {
                Index = index;
                Pixels = pixels;
            }
        }
    }
}
