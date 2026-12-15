using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;
using Mozdulj.Core;

namespace Mozdulj.Maui.Services;

/// <summary>Completely offline audio. The original background pad ships with the APK.</summary>
public sealed class WorkoutAudio : IDisposable
{
#if ANDROID
    private global::Android.Media.MediaPlayer? _music;
    private global::Android.Media.ToneGenerator? _beeper;
    private readonly List<string> _musicFiles = [];
    private int _musicIndex;
    private bool _musicRunning;
    private bool _singlePass;
    private int _audioGeneration;
#endif
    public void Countdown(int secondsRemaining)
    {
        if(secondsRemaining is < 0 or > 3) return;
#if ANDROID
        try
        {
            _beeper ??= new global::Android.Media.ToneGenerator(
                global::Android.Media.Stream.Music, 95);
            _beeper.StopTone();
            // 3, 2, 1: three short beeps. 0: a distinct, longer closing tone.
            _beeper.StartTone(secondsRemaining==0 ? global::Android.Media.Tone.PropAck
                : global::Android.Media.Tone.PropBeep, secondsRemaining==0 ? 230 : 130);
        }
        catch { /* Audio unavailable: never interrupt the exercise. */ }
#endif
    }
    /// <summary>Play the selected on-device files in order, repeating as needed
    /// until the relaxation timer finishes. Never copies or streams YouTube music.</summary>
    public async Task<bool> StartRelaxationAsync(
        IEnumerable<RelaxationTrack>? tracks = null, string? legacyFileName = null, bool useBuiltIn = false)
    {
#if ANDROID
        Stop();
        var generation=_audioGeneration;
        try
        {
            _singlePass=useBuiltIn;
            _musicFiles.Clear();
            if (!useBuiltIn)
            {
                foreach (var track in tracks ?? [])
                {
                    var fullPath = ResolveCustomAudio(track.FileName);
                    if (fullPath is not null) _musicFiles.Add(fullPath);
                }
            }

            // Existing installs retain their former one-file selection.
            if (!useBuiltIn && _musicFiles.Count == 0)
            {
                var oldFile = ResolveCustomAudio(legacyFileName);
                if (oldFile is not null) _musicFiles.Add(oldFile);
            }
            // Never silently replace a missing custom playlist with bundled audio.
            if (useBuiltIn)
            {
                var file=Path.Combine(FileSystem.Current.CacheDirectory,"relax-melinda-v5.m4a");
                if(!File.Exists(file) || new FileInfo(file).Length!=7961864)
                {
                    var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try
                    {
                        await using(var source=await FileSystem.Current.OpenAppPackageFileAsync(RecoveryRoutine.GuidedAsset))
                        await using(var dest=File.Create(temp))
                            await source.CopyToAsync(dest);
                        if(generation!=_audioGeneration)return false;
                        if(new FileInfo(temp).Length!=7961864)throw new InvalidDataException("Invalid guided audio asset");
                        File.Move(temp,file,true);
                    }
                    finally { if(File.Exists(temp))File.Delete(temp); }
                }
                if(generation!=_audioGeneration)return false;
                _musicFiles.Add(file);
            }

            if (generation!=_audioGeneration || _musicFiles.Count == 0) return false;
            _musicRunning = true;
            _musicIndex = 0;
            PlayNextTrack();
            return _music is not null;
        }
        catch { if(generation==_audioGeneration)Stop(); return false; }
#else
        await Task.CompletedTask;
        return false;
#endif
    }

#if ANDROID
    private static string? ResolveCustomAudio(string? fileName)
    {
        return RelaxationAudioReferences.IsAvailable(FileSystem.Current.AppDataDirectory, fileName)
            ? RelaxationAudioReferences.ResolvePath(FileSystem.Current.AppDataDirectory, fileName)
            : null;
    }

    private void PlayNextTrack()
    {
        if (!_musicRunning || _musicFiles.Count == 0) return;
        if(_singlePass && _musicIndex>=_musicFiles.Count){Stop();return;}
        try
        {
            _music?.Release();
            _music?.Dispose();
            _music = null;
            // Each file plays to completion, then the next track starts.
            // At the end of the list, playback cycles until the ten-minute timer stops.
            for (var attempt = 0; attempt < _musicFiles.Count; attempt++)
            {
                var file = _musicFiles[_musicIndex % _musicFiles.Count];
                _musicIndex++;
                if (!File.Exists(file)) continue;
                global::Android.Media.MediaPlayer? player = null;
                try
                {
                    player = new global::Android.Media.MediaPlayer();
                    player.SetDataSource(file);
                    player.Looping = false;
                    player.SetVolume(_singlePass?1f:.68f,_singlePass?1f:.68f);
                    var generation=_audioGeneration;
                    player.Completion += (_, _) => MainThread.BeginInvokeOnMainThread(()=>
                    {
                        if(generation==_audioGeneration)PlayNextTrack();
                    });
                    player.Prepare();
                    _music = player;
                    player.Start();
                    return;
                }
                catch
                {
                    player?.Release();
                    player?.Dispose();
                    _music = null;
                }
            }
        }
        catch { /* A silent track is better than a crashed workout. */ }
        Stop();
    }
#endif
    public void SetPaused(bool paused)
    {
#if ANDROID
        try {if(_music is not null){if(paused && _music.IsPlaying)_music.Pause();
            else if(!paused && !_music.IsPlaying)_music.Start();}}
        catch { Stop(); }
#endif
    }
    public void Stop()
    {
#if ANDROID
        _audioGeneration++;
        _musicRunning = false;
        try { _music?.Stop(); } catch { }
        var music=_music;
        _music=null;
        var beeper=_beeper;
        _beeper=null;
        _musicFiles.Clear();
        _musicIndex = 0;
        // Each native resource must be released even if another release fails.
        try { music?.Release(); } catch { }
        try { music?.Dispose(); } catch { }
        try { beeper?.StopTone(); } catch { }
        try { beeper?.Release(); } catch { }
        try { beeper?.Dispose(); } catch { }
#endif
    }
    public void Dispose() => Stop();
}
