#if ANDROID
using Android.Media;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Android.Audio;

public sealed class AndroidAudioPlaybackService : IAudioPlaybackService, IDisposable
{
    private readonly ILogger<AndroidAudioPlaybackService> _log;
    private readonly object _sync = new();

    private MediaPlayer? _player;
    private bool _disposed;

    public AndroidAudioPlaybackService(ILogger<AndroidAudioPlaybackService> log)
    {
        _log = log;
    }

    public Task PlayFileAsync(string filePath, CancellationToken ct = default)
    {
        ThrowIfDisposed();

        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Playback path cannot be null or empty.", nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Playback file was not found.", filePath);

        ct.ThrowIfCancellationRequested();

        lock (_sync)
        {
            StopAndReleasePlayer_NoLock();

            _log.LogInformation("Preparing Android playback for file: {FilePath}", filePath);

            var player = new MediaPlayer();

            try
            {
                player.SetDataSource(filePath);

#pragma warning disable CA1422
                player.Prepared += OnPrepared;
                player.Completion += OnCompletion;
                player.Error += OnError;
#pragma warning restore CA1422

                player.Prepare();
                _player = player;

                _log.LogInformation("Android playback started for file: {FilePath}", filePath);
            }
            catch
            {
                try
                {
#pragma warning disable CA1422
                    player.Prepared -= OnPrepared;
                    player.Completion -= OnCompletion;
                    player.Error -= OnError;
#pragma warning restore CA1422
                    player.Release();
                    player.Dispose();
                }
                catch
                {
                    // ignore cleanup failures
                }

                throw;
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        ThrowIfDisposed();

        lock (_sync)
        {
            _log.LogInformation("Stopping Android playback.");
            StopAndReleasePlayer_NoLock();
        }

        return Task.CompletedTask;
    }

    private void OnPrepared(object? sender, EventArgs e)
    {
        lock (_sync)
        {
            if (_disposed || _player is null)
                return;

            try
            {
                _player.Start();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Failed to start playback after prepare.");
                StopAndReleasePlayer_NoLock();
            }
        }
    }

    private void OnCompletion(object? sender, EventArgs e)
    {
        lock (_sync)
        {
            _log.LogInformation("Android playback completed.");
            StopAndReleasePlayer_NoLock();
        }
    }

    private void OnError(object? sender, MediaPlayer.ErrorEventArgs e)
    {
        lock (_sync)
        {
            _log.LogError(
                "Android playback error. What={What}, Extra={Extra}",
                e.What,
                e.Extra);

            StopAndReleasePlayer_NoLock();
        }
    }

    private void StopAndReleasePlayer_NoLock()
    {
        if (_player is null)
            return;

        try
        {
            if (_player.IsPlaying)
                _player.Stop();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "MediaPlayer.Stop failed during cleanup.");
        }

        try
        {
#pragma warning disable CA1422
            _player.Prepared -= OnPrepared;
            _player.Completion -= OnCompletion;
            _player.Error -= OnError;
#pragma warning restore CA1422
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "MediaPlayer event detachment failed during cleanup.");
        }

        try
        {
            _player.Reset();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "MediaPlayer.Reset failed during cleanup.");
        }

        try
        {
            _player.Release();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "MediaPlayer.Release failed during cleanup.");
        }

        try
        {
            _player.Dispose();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "MediaPlayer.Dispose failed during cleanup.");
        }

        _player = null;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(AndroidAudioPlaybackService));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        lock (_sync)
        {
            if (_disposed)
                return;

            StopAndReleasePlayer_NoLock();
            _disposed = true;
        }
    }
}
#endif