using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Notchwick.Core.Audio;
using Notchwick.Services;

namespace Notchwick.Notch.Tabs;

public partial class AudioViewModel : ObservableObject
{
    private readonly AudioDeviceService _audio;
    private bool _syncing;

    public ObservableCollection<AudioDevice> Outputs { get; } = [];
    public ObservableCollection<AudioDevice> Inputs { get; } = [];

    [ObservableProperty] private double _outputVolume;
    [ObservableProperty] private double _inputVolume;
    [ObservableProperty] private bool _outputMuted;
    [ObservableProperty] private bool _micMuted;
    [ObservableProperty] private bool _hasOutput;
    [ObservableProperty] private bool _hasInput;

    public string OutputGlyph => OutputMuted ? "" : "";   // Mute / Volume
    public string MicGlyph => MicMuted ? "" : "";          // MicOff / Microphone

    public AudioViewModel(AudioDeviceService audio)
    {
        _audio = audio;
        audio.Changed += Sync;
        Sync();
    }

    private void Sync()
    {
        _syncing = true;
        try
        {
            Replace(Outputs, _audio.Devices.Outputs);
            Replace(Inputs, _audio.Devices.Inputs);
            HasOutput = _audio.HasOutput;
            HasInput = _audio.HasInput;
            OutputVolume = Math.Round(_audio.OutputVolume * 100);
            InputVolume = Math.Round(_audio.InputVolume * 100);
            OutputMuted = _audio.OutputMuted;
            MicMuted = _audio.MicMuted;
        }
        finally { _syncing = false; }
    }

    private static void Replace(ObservableCollection<AudioDevice> target, IReadOnlyList<AudioDevice> source)
    {
        // Row by row: only rows that differ are built anew.
        for (var i = 0; i < source.Count; i++)
        {
            if (i == target.Count) target.Add(source[i]);
            else if (target[i] != source[i]) target[i] = source[i];
        }
        while (target.Count > source.Count) target.RemoveAt(target.Count - 1);
    }

    partial void OnOutputVolumeChanged(double value) { if (!_syncing) _audio.OutputVolume = (float)(value / 100); }
    partial void OnInputVolumeChanged(double value) { if (!_syncing) _audio.InputVolume = (float)(value / 100); }
    partial void OnOutputMutedChanged(bool value) => OnPropertyChanged(nameof(OutputGlyph));
    partial void OnMicMutedChanged(bool value) => OnPropertyChanged(nameof(MicGlyph));

    [RelayCommand] private void Select(AudioDevice device) { if (!device.IsDefault) _audio.SetDefault(device.Id); }
    [RelayCommand] private void ToggleOutputMute() => _audio.OutputMuted = !_audio.OutputMuted;
    [RelayCommand] private void ToggleMic() => _audio.ToggleMic();
}
