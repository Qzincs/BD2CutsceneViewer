using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BD2CutsceneViewer
{
    internal partial class CutsceneMenu
    {
        private bool waitingForViewer;
        // A new request ID prevents callbacks from a cancelled recording from starting the next one.
        private int recordingRequest;
        private VideoRecording recording;
        private RecordingPlayback recordedPlayback;
        private Texture2D captureTexture;
        private string recordingError;
        private string recordingNotice;
        private static string RecordingDirectory => Path.Combine(BepInEx.Paths.GameRootPath, "Recordings", "BD2CutsceneViewer");

        private void RequestRecording(int id)
        {
            isMenuVisible = false;
            waitingForViewer = true;
            recordingError = null;
            StartCoroutine(StartRecording(id, ++recordingRequest));
        }

        private bool HandleRecordingUpdate()
        {
            if (recording != null)
            {
                UpdateRecording();
                return true;
            }
            if (waitingForViewer)
            {
                if (Input.GetKeyDown(hotkey.Value))
                {
                    waitingForViewer = false;
                    isMenuVisible = true;
                    UpdateInputBlocker();
                }
                return true;
            }
            return false;
        }

        private void UpdateRecording()
        {
            if (recording.Completion.IsCompleted)
            {
                var finished = recording;
                recording = null;
                recordedPlayback?.Dispose();
                recordedPlayback = null;
                Destroy(captureTexture);
                captureTexture = null;
                try
                {
                    finished.Completion.GetAwaiter().GetResult();
                    if (recordingError == null)
                        logger.LogInfo($"Recording saved: {finished.OutputPath} ({finished.AudioSummary})");
                    recordingNotice = recordingError ?? $"Recording saved to:\n{finished.OutputPath}";
                }
                catch (Exception ex)
                {
                    logger.LogError(ex);
                    recordingNotice = recordingError ?? WithLogPath(ex.Message);
                }
                isMenuVisible = true;
                UpdateInputBlocker();
            }
            else if (Input.GetKeyDown(hotkey.Value))
                recording.Stop();
        }

        private IEnumerator StartRecording(int id, int request)
        {
            // Keep the raycast blocker through the button release. Start playback and capture
            // together after the game's click effect has had time to fade.
            yield return new WaitForSecondsRealtime(1f);
            if (!waitingForViewer || request != recordingRequest) yield break;
            UpdateInputBlocker();
            Component previous;
            try
            {
                previous = bridge.CloseActiveViewerForRecording();
            }
            catch (Exception ex)
            {
                RecordingFailed(ex);
                yield break;
            }
            if (previous)
            {
                // A cached viewer can keep the previous costume's completed Spine track until the new asset loads.
                logger.LogInfo($"Closing the previous viewer before recording costume {id}.");
                float deadline = Time.realtimeSinceStartup + 5f;
                while (previous && previous.gameObject.activeInHierarchy)
                {
                    if (Time.realtimeSinceStartup >= deadline)
                    {
                        RecordingFailed(new TimeoutException("The previous cutscene did not close."));
                        yield break;
                    }
                    yield return null;
                    if (!waitingForViewer || request != recordingRequest) yield break;
                }
                yield return null;
                if (!waitingForViewer || request != recordingRequest) yield break;
            }
            try
            {
                bridge.WithViewer(viewer =>
                {
                    if (!waitingForViewer || request != recordingRequest) return;
                    waitingForViewer = false;
                    try
                    {
                        if (!viewer) throw new InvalidOperationException("The game returned no cutscene viewer.");
                        captureTexture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                        recording = new VideoRecording(RecordingDirectory, id, Screen.width, Screen.height);
                        recordedPlayback = new RecordingPlayback(viewer, logger);
                        bridge.Show(viewer, id);
                        logger.LogInfo($"Recording costume {id} to {recording.OutputPath}.");
                        StartCoroutine(CaptureFrames(recording));
                    }
                    catch (Exception ex)
                    {
                        RecordingFailed(ex);
                    }
                });
            }
            catch (Exception ex)
            {
                RecordingFailed(ex);
            }
        }

        private IEnumerator CaptureFrames(VideoRecording session)
        {
            var endOfFrame = new WaitForEndOfFrame();
            var area = new Rect(0, 0, session.Width, session.Height);
            while (recording == session && !session.Stopping && !session.Completion.IsCompleted)
            {
                yield return endOfFrame;
                if (recording != session || session.Stopping || session.Completion.IsCompleted) yield break;
                try
                {
                    string end = recordedPlayback.EndReason();
                    if (end != null)
                    {
                        logger.LogInfo($"Stopping recording: {end}.");
                        session.Stop();
                        continue;
                    }
                    if (Screen.width != session.Width || Screen.height != session.Height)
                    {
                        session.Stop();
                        continue;
                    }
                    if (!session.TryGetBuffer(out int index, out byte[] pixels)) continue;
                    var previous = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = null;
                        captureTexture.ReadPixels(area, 0, 0, false);
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                    }
                    captureTexture.GetRawTextureData<byte>().CopyTo(pixels);
                    session.Submit(index, pixels);
                }
                catch (Exception ex)
                {
                    RecordingFailed(ex);
                }
            }
        }

        private void RecordingFailed(Exception ex)
        {
            logger.LogError($"Recording failed: {ex}");
            waitingForViewer = false;
            recordingError = WithLogPath($"Recording failed: {ex.GetBaseException().Message}");
            if (recording != null)
                recording.Stop(true);
            else
            {
                if (captureTexture != null) Destroy(captureTexture);
                captureTexture = null;
                recordingNotice = recordingError;
                isMenuVisible = true;
                UpdateInputBlocker();
            }
        }

        private void DisposeRecording()
        {
            waitingForViewer = false;
            recordedPlayback?.Dispose();
            if (recording != null)
            {
                recording.Stop();
                try { recording.Completion.Wait(TimeSpan.FromSeconds(3)); }
                catch (AggregateException ex) { logger.LogError(ex.GetBaseException()); }
            }
            if (captureTexture != null) Destroy(captureTexture);
        }
    }
}
