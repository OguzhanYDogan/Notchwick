using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GlassNotch.Core.Power;
using GlassNotch.Services;

namespace GlassNotch.Notch.Tabs;

public partial class ControlsViewModel : ObservableObject
{
    private readonly BrightnessService _brightnessSvc;
    private readonly RadioService _radios;
    private readonly PowerModeService _power;
    private readonly NightLightService _nightLight;
    private readonly BatteryService _battery;
    private readonly AudioDeviceService? _audio;
    private bool _syncing;
    private int? _pendingBrightness;
    private bool _brightnessBusy;

    [ObservableProperty] private double _brightness;
    [ObservableProperty] private bool _brightnessSupported;
    [ObservableProperty] private double _volume;
    [ObservableProperty] private bool _hasVolume;
    [ObservableProperty] private bool _muted;
    [ObservableProperty] private bool? _wifiOn;
    [ObservableProperty] private bool? _bluetoothOn;
    [ObservableProperty] private bool? _nightLightOn;
    [ObservableProperty] private string _batteryText = "";
    [ObservableProperty] private string _batterySub = "";
    [ObservableProperty] private PowerMode _powerMode;

    public ControlsViewModel(BrightnessService brightness, RadioService radios, PowerModeService power,
        NightLightService nightLight, BatteryService battery, AudioDeviceService? audio)
    {
        (_brightnessSvc, _radios, _power, _nightLight, _battery, _audio) = (brightness, radios, power, nightLight, battery, audio);
        BrightnessSupported = brightness.IsSupported;
        _battery.Changed += ApplyBattery;
        if (_audio != null) _audio.Changed += () => App.Current.Dispatcher.BeginInvoke(SyncAudio);
    }

    public string WifiSub => State(WifiOn);
    public string BluetoothSub => State(BluetoothOn);
    public string NightLightSub => NightLightOn == null ? "Kullanılamıyor" : State(NightLightOn);
    public string MuteSub => Muted ? "Açık" : "Kapalı";
    public string VolumeGlyph => Muted ? "\uE74F" : "\uE767";

    /// <summary>Re-reads every control while the tab is visible; battery polling only runs then.</summary>
    public async void SetActive(bool active)
    {
        if (!active) { _battery.Stop(); return; }
        _syncing = true;
        try
        {
            if (BrightnessSupported) Brightness = await Task.Run(_brightnessSvc.Get);
            PowerMode = _power.Get();
            NightLightOn = _nightLight.Get();
            SyncAudio();
        }
        finally { _syncing = false; }
        _battery.Start();
        WifiOn = await _radios.GetAsync(RadioKind.WiFi);
        BluetoothOn = await _radios.GetAsync(RadioKind.Bluetooth);
    }

    private void SyncAudio()
    {
        var was = _syncing;
        _syncing = true;
        HasVolume = _audio?.HasOutput == true;
        if (HasVolume)
        {
            Volume = Math.Round(_audio!.OutputVolume * 100);
            Muted = _audio.OutputMuted;
        }
        _syncing = was;
    }

    private void ApplyBattery(BatteryState s)
    {
        BatteryText = s.HasBattery ? $"%{s.Percent}" : "Pil";
        BatterySub = !s.HasBattery ? "Şebeke" : s.Charging ? "Şarj oluyor" : "Pilde";
    }

    partial void OnBrightnessChanged(double value)
    {
        if (_syncing) return;
        _pendingBrightness = (int)Math.Round(value);
        if (_brightnessBusy) return;
        _brightnessBusy = true;
        // WMI calls are slow: apply only the latest value while dragging.
        Task.Run(() =>
        {
            while (_pendingBrightness is { } level)
            {
                _pendingBrightness = null;
                _brightnessSvc.Set(level);
            }
            _brightnessBusy = false;
        });
    }

    partial void OnVolumeChanged(double value) { if (!_syncing && _audio != null) _audio.OutputVolume = (float)(value / 100); }
    partial void OnMutedChanged(bool value) { OnPropertyChanged(nameof(MuteSub)); OnPropertyChanged(nameof(VolumeGlyph)); }
    partial void OnWifiOnChanged(bool? value) => OnPropertyChanged(nameof(WifiSub));
    partial void OnBluetoothOnChanged(bool? value) => OnPropertyChanged(nameof(BluetoothSub));
    partial void OnNightLightOnChanged(bool? value) => OnPropertyChanged(nameof(NightLightSub));

    public bool IsEfficiency => PowerMode == PowerMode.BestEfficiency;
    public bool IsBalanced => PowerMode == PowerMode.Balanced;
    public bool IsPerformance => PowerMode == PowerMode.BestPerformance;

    partial void OnPowerModeChanged(PowerMode value)
    {
        OnPropertyChanged(nameof(IsEfficiency));
        OnPropertyChanged(nameof(IsBalanced));
        OnPropertyChanged(nameof(IsPerformance));
    }

    [RelayCommand]
    private async Task ToggleWifi()
    {
        if (WifiOn is not { } on) { Open("ms-settings:network-wifi"); return; }
        await _radios.SetAsync(RadioKind.WiFi, !on);
        WifiOn = await _radios.GetAsync(RadioKind.WiFi);
    }

    [RelayCommand]
    private async Task ToggleBluetooth()
    {
        if (BluetoothOn is not { } on) { Open("ms-settings:bluetooth"); return; }
        await _radios.SetAsync(RadioKind.Bluetooth, !on);
        BluetoothOn = await _radios.GetAsync(RadioKind.Bluetooth);
    }

    [RelayCommand]
    private async Task ToggleNightLight()
    {
        // Toggle in place, like Quick Settings; never opens the Settings app.
        var current = _nightLight.Get();
        if (current is not { } on) { NightLightOn = null; return; }
        if (!_nightLight.TrySet(!on)) return;
        NightLightOn = !on;
        // Windows may rewrite the value when it applies it; show what it settled on.
        await Task.Delay(400);
        NightLightOn = _nightLight.Get();
    }

    [RelayCommand] private void OpenFocus() => Open("ms-settings:quiethours");
    [RelayCommand] private void OpenBattery() => Open("ms-settings:batterysaver");

    [RelayCommand]
    private void ToggleMute()
    {
        if (_audio is not { HasOutput: true }) return;
        _audio.OutputMuted = !_audio.OutputMuted;
        SyncAudio();
    }

    [RelayCommand]
    private void SetPower(PowerMode mode)
    {
        _power.Set(mode);
        PowerMode = _power.Get();
    }

    private static string State(bool? on) => on switch { true => "Açık", false => "Kapalı", null => "Yok" };

    private static void Open(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception e) { Log.Error("open " + uri, e); }
    }
}
