using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Serilog;
using XIVLauncher.Core;
using XIVLauncher.Settings;
using XIVLauncher.Themes;

namespace XIVLauncher.Windows.ViewModel.Main;

internal sealed partial class AppearancePanelViewModel : ObservableObject
{
    private const string INVALID_COLOR_CODE_MESSAGE   = "请输入 6 位色值，如 #FF9800";
    private const string LOW_CONTRAST_WARNING_MESSAGE = "主题色与界面底色接近";

    private readonly ISettingsStore settingsStore;
    private readonly AppPaths       appPaths;
    private          bool           isSyncing;
    private          bool           hasCustomDraft;
    private          string?        parsedCustomHex;
    private          string?        draftBackgroundImagePath;

    public AppearancePanelViewModel(ISettingsStore settingsStore, AppPaths appPaths)
    {
        this.settingsStore = settingsStore;
        this.appPaths      = appPaths;

        SyncFromSettings();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAppearanceSystem), nameof(IsAppearanceLight), nameof(IsAppearanceDark), nameof(HasLowContrastWarning), nameof(LowContrastWarningMessage), nameof(HasChanges), nameof(CanSave))]
    public partial AppearanceMode SelectedAppearanceMode { get; set; } = AppearanceMode.Dark;

    partial void OnSelectedAppearanceModeChanged(AppearanceMode value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        PreviewDraft();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAccentOrange), nameof(IsAccentBlue), nameof(IsAccentGreen), nameof(IsAccentCustom), nameof(HasColorCodeError), nameof(ColorCodeErrorMessage), nameof(HasLowContrastWarning), nameof(LowContrastWarningMessage), nameof(HasChanges), nameof(CanSave))]
    public partial ThemeAccent SelectedThemeAccent { get; set; } = ThemeAccent.Orange;

    partial void OnSelectedThemeAccentChanged(ThemeAccent value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        PreviewDraft();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLowContrastWarning), nameof(LowContrastWarningMessage), nameof(HasChanges), nameof(CanSave))]
    public partial Color CustomAccentColorValue { get; set; } = ThemeManager.DefaultCustomAccentColor;

    partial void OnCustomAccentColorValueChanged(Color value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        hasCustomDraft   = true;

        var hex = ThemeManager.FormatColorCode(value);
        parsedCustomHex = hex;
        PreviewCustomColor(value, hex, syncColor: false, syncText: true);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasColorCodeError), nameof(ColorCodeErrorMessage), nameof(HasLowContrastWarning), nameof(LowContrastWarningMessage), nameof(HasChanges), nameof(CanSave))]
    public partial string CustomAccentHexText { get; set; } = ThemeManager.DefaultCustomAccentHex;

    partial void OnCustomAccentHexTextChanged(string value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        hasCustomDraft   = true;

        if (ThemeManager.TryParseColor(value, out var normalized, out var parsed, allowShort: true))
        {
            parsedCustomHex = normalized;
            PreviewCustomColor(parsed, normalized, syncColor: true, syncText: false);
            return;
        }

        parsedCustomHex = null;
        NotifyValidationAndSaveState();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSaveError))]
    public partial string SaveErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBackgroundThumbnail))]
    public partial ImageSource? BackgroundPreviewThumbnail { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackgroundOpacityPercentText), nameof(HasChanges), nameof(CanSave))]
    public partial int BackgroundOpacityPercent { get; set; } = ToPercent(UISettings.DEFAULT_BACKGROUND_OPACITY);

    partial void OnBackgroundOpacityPercentChanged(int value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        PreviewDraft();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CardOpacityPercentText), nameof(HasChanges), nameof(CanSave))]
    public partial int CardOpacityPercent { get; set; } = ToPercent(UISettings.DEFAULT_CARD_OPACITY);

    partial void OnCardOpacityPercentChanged(int value)
    {
        if (isSyncing)
            return;

        SaveErrorMessage = string.Empty;
        PreviewDraft();
    }

    public bool HasBackgroundImage => !string.IsNullOrWhiteSpace(draftBackgroundImagePath);

    public bool HasBackgroundThumbnail => BackgroundPreviewThumbnail != null;

    public string BackgroundDisplayName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(draftBackgroundImagePath))
                return "未设置背景图";

            var resolved = ThemeBackgroundImageHelper.ResolveImagePath(draftBackgroundImagePath, appPaths.RoamingPath);
            if (resolved == null || !File.Exists(resolved))
                return "背景图片已失效";

            return Path.GetFileName(resolved);
        }
    }

    public string BackgroundOpacityPercentText => $"{BackgroundOpacityPercent}%";

    public string CardOpacityPercentText => $"{CardOpacityPercent}%";

    public bool HasColorCodeError => SelectedThemeAccent == ThemeAccent.Custom && parsedCustomHex == null;

    public string ColorCodeErrorMessage => HasColorCodeError ? INVALID_COLOR_CODE_MESSAGE : string.Empty;

    public bool HasLowContrastWarning =>
        SelectedThemeAccent == ThemeAccent.Custom &&
        !HasColorCodeError &&
        ThemeManager.IsLowContrast(CustomAccentColorValue, SelectedAppearanceMode);

    public string LowContrastWarningMessage => HasLowContrastWarning ? LOW_CONTRAST_WARNING_MESSAGE : string.Empty;

    public bool HasSaveError => !string.IsNullOrEmpty(SaveErrorMessage);

    public bool HasChanges
    {
        get
        {
            var saved = settingsStore.Settings.UI;
            if (SelectedAppearanceMode != saved.AppearanceMode || SelectedThemeAccent != saved.Accent)
                return true;

            if (SelectedThemeAccent == ThemeAccent.Custom &&
                (parsedCustomHex == null || !string.Equals(parsedCustomHex, saved.CustomAccentColor, StringComparison.Ordinal)))
                return true;

            var savedBgPath = string.IsNullOrWhiteSpace(saved.BackgroundImagePath) ? null : saved.BackgroundImagePath.Trim();
            if (!string.Equals(draftBackgroundImagePath, savedBgPath, StringComparison.Ordinal))
                return true;

            var savedBgPercent   = ToPercent(UISettings.ClampBackgroundOpacity(saved.BackgroundOpacity));
            var savedCardPercent = ToPercent(UISettings.ClampCardOpacity(saved.CardOpacity));
            return BackgroundOpacityPercent != savedBgPercent ||
                   CardOpacityPercent       != savedCardPercent;
        }
    }

    public bool CanSave => HasChanges && !HasColorCodeError;

    public bool IsAppearanceSystem
    {
        get => SelectedAppearanceMode == AppearanceMode.System;
        set
        {
            if (value)
                SelectedAppearanceMode = AppearanceMode.System;
        }
    }

    public bool IsAppearanceLight
    {
        get => SelectedAppearanceMode == AppearanceMode.Light;
        set
        {
            if (value)
                SelectedAppearanceMode = AppearanceMode.Light;
        }
    }

    public bool IsAppearanceDark
    {
        get => SelectedAppearanceMode == AppearanceMode.Dark;
        set
        {
            if (value)
                SelectedAppearanceMode = AppearanceMode.Dark;
        }
    }

    public bool IsAccentOrange
    {
        get => SelectedThemeAccent == ThemeAccent.Orange;
        set
        {
            if (value)
                SelectedThemeAccent = ThemeAccent.Orange;
        }
    }

    public bool IsAccentBlue
    {
        get => SelectedThemeAccent == ThemeAccent.Blue;
        set
        {
            if (value)
                SelectedThemeAccent = ThemeAccent.Blue;
        }
    }

    public bool IsAccentGreen
    {
        get => SelectedThemeAccent == ThemeAccent.Green;
        set
        {
            if (value)
                SelectedThemeAccent = ThemeAccent.Green;
        }
    }

    public bool IsAccentCustom
    {
        get => SelectedThemeAccent == ThemeAccent.Custom;
        set
        {
            if (value)
                SelectCustomAccent();
        }
    }

    public void BeginEdit()
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;
        SyncFromSettings();
    }

    public bool TrySave()
    {
        SaveErrorMessage = string.Empty;

        if (SelectedThemeAccent == ThemeAccent.Custom)
        {
            if (parsedCustomHex == null)
            {
                NotifyValidationAndSaveState();
                return false;
            }

            if (!string.Equals(CustomAccentHexText, parsedCustomHex, StringComparison.Ordinal))
            {
                isSyncing = true;
                try
                {
                    CustomAccentHexText = parsedCustomHex;
                }
                finally
                {
                    isSyncing = false;
                }
            }
        }

        var targetMode        = SelectedAppearanceMode;
        var targetAccent      = SelectedThemeAccent;
        var targetCustomHex   = targetAccent == ThemeAccent.Custom ? parsedCustomHex : settingsStore.Settings.UI.CustomAccentColor;
        var targetBgOpacity   = UISettings.ClampBackgroundOpacity(BackgroundOpacityPercent / 100.0);
        var targetCardOpacity = UISettings.ClampCardOpacity(CardOpacityPercent / 100.0);

        string? persistedBgPath;

        try
        {
            var savedBgPath = string.IsNullOrWhiteSpace(settingsStore.Settings.UI.BackgroundImagePath)
                ? null
                : settingsStore.Settings.UI.BackgroundImagePath.Trim();

            if (string.IsNullOrWhiteSpace(draftBackgroundImagePath))
                persistedBgPath = null;
            else if (string.Equals(draftBackgroundImagePath, savedBgPath, StringComparison.Ordinal))
                persistedBgPath = savedBgPath;
            else
                persistedBgPath = ThemeBackgroundImageHelper.SaveManagedCopy(draftBackgroundImagePath, appPaths.RoamingPath, cleanupOldFiles: false);

            settingsStore.Update(settings =>
            {
                settings.UI.AppearanceMode = targetMode;
                settings.UI.Accent         = targetAccent;

                if (targetAccent == ThemeAccent.Custom && targetCustomHex != null)
                    settings.UI.CustomAccentColor = targetCustomHex;

                settings.UI.BackgroundImagePath = persistedBgPath;
                settings.UI.BackgroundOpacity   = targetBgOpacity;
                settings.UI.CardOpacity         = targetCardOpacity;
            });
        }
        catch (Exception ex)
        {
            Log.Error(ex, "保存外观配置失败");
            SaveErrorMessage = $"保存失败：{ex.Message}";
            return false;
        }

        ThemeBackgroundImageHelper.CleanupManagedImages(appPaths.RoamingPath, persistedBgPath);
        draftBackgroundImagePath = persistedBgPath;
        RefreshBackgroundState();

        var updated = settingsStore.Settings.UI;
        ThemeManager.Apply(
            targetMode,
            targetAccent,
            updated.CustomAccentColor,
            updated.BackgroundImagePath,
            updated.BackgroundOpacity,
            updated.CardOpacity);
        NotifyValidationAndSaveState();
        return true;
    }

    public void DiscardAndRestore()
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        SyncFromSettings();

        var saved = settingsStore.Settings.UI;
        ThemeManager.Apply(
            saved.AppearanceMode,
            saved.Accent,
            saved.CustomAccentColor,
            saved.BackgroundImagePath,
            saved.BackgroundOpacity,
            saved.CardOpacity);
    }

    public void SelectBackgroundImage(string filePath)
    {
        SaveErrorMessage = string.Empty;

        try
        {
            var preview = ThemeBackgroundImageHelper.LoadBitmap(filePath);
            draftBackgroundImagePath   = filePath;
            BackgroundPreviewThumbnail = preview;
            RefreshBackgroundState();
            PreviewDraft();
            NotifyValidationAndSaveState();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "预览背景图片失败: {Path}", filePath);
            SaveErrorMessage = "无法加载所选图片，请确认文件未损坏且为常见图片格式。";
        }
    }

    public void ClearBackgroundImage()
    {
        SaveErrorMessage           = string.Empty;
        draftBackgroundImagePath   = null;
        BackgroundPreviewThumbnail = null;
        RefreshBackgroundState();
        PreviewDraft();
        NotifyValidationAndSaveState();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (SelectedAppearanceMode != AppearanceMode.System || SelectedThemeAccent != ThemeAccent.Custom)
            return;

        OnPropertyChanged(nameof(HasLowContrastWarning));
        OnPropertyChanged(nameof(LowContrastWarningMessage));
    }

    private void SyncFromSettings()
    {
        var ui = settingsStore.Settings.UI;

        isSyncing = true;
        try
        {
            SelectedAppearanceMode = ui.AppearanceMode;
            SelectedThemeAccent    = ui.Accent;

            if (ThemeManager.TryParseColor(ui.CustomAccentColor, out var normalized, out var savedCustom))
            {
                CustomAccentColorValue = savedCustom;
                CustomAccentHexText    = normalized;
                parsedCustomHex        = normalized;
                hasCustomDraft         = true;
            }
            else
            {
                CustomAccentColorValue = ThemeManager.DefaultCustomAccentColor;
                CustomAccentHexText    = ThemeManager.DefaultCustomAccentHex;
                parsedCustomHex        = ThemeManager.DefaultCustomAccentHex;
                hasCustomDraft         = false;
            }

            draftBackgroundImagePath = string.IsNullOrWhiteSpace(ui.BackgroundImagePath)
                ? null
                : ui.BackgroundImagePath.Trim();
            BackgroundOpacityPercent   = ToPercent(UISettings.ClampBackgroundOpacity(ui.BackgroundOpacity));
            CardOpacityPercent         = ToPercent(UISettings.ClampCardOpacity(ui.CardOpacity));
            BackgroundPreviewThumbnail = LoadPreviewThumbnail(draftBackgroundImagePath);

            SaveErrorMessage = string.Empty;
        }
        finally
        {
            isSyncing = false;
        }

        RefreshBackgroundState();
        NotifyValidationAndSaveState();
    }

    private void SelectCustomAccent()
    {
        if (!hasCustomDraft)
        {
            var initialColor = ThemeManager.CurrentAccentColor;
            var initialHex   = ThemeManager.FormatColorCode(initialColor);

            isSyncing = true;
            try
            {
                CustomAccentColorValue = initialColor;
                CustomAccentHexText    = initialHex;
                parsedCustomHex        = initialHex;
                hasCustomDraft         = true;
            }
            finally
            {
                isSyncing = false;
            }
        }

        SelectedThemeAccent = ThemeAccent.Custom;
    }

    private void PreviewCustomColor(Color color, string normalizedHex, bool syncColor, bool syncText)
    {
        isSyncing = true;
        try
        {
            if (syncColor)
                CustomAccentColorValue = color;

            if (syncText)
                CustomAccentHexText = normalizedHex;

            if (SelectedThemeAccent != ThemeAccent.Custom)
                SelectedThemeAccent = ThemeAccent.Custom;
        }
        finally
        {
            isSyncing = false;
        }

        PreviewDraft();
        NotifyValidationAndSaveState();
    }

    private void NotifyValidationAndSaveState()
    {
        OnPropertyChanged(nameof(HasColorCodeError));
        OnPropertyChanged(nameof(ColorCodeErrorMessage));
        OnPropertyChanged(nameof(HasLowContrastWarning));
        OnPropertyChanged(nameof(LowContrastWarningMessage));
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(CanSave));
    }

    private void PreviewDraft() =>
        ThemeManager.Apply(
            SelectedAppearanceMode,
            SelectedThemeAccent,
            GetPreviewCustomHex(),
            draftBackgroundImagePath,
            BackgroundOpacityPercent / 100.0,
            CardOpacityPercent / 100.0);

    private string? GetPreviewCustomHex() =>
        SelectedThemeAccent == ThemeAccent.Custom
            ? parsedCustomHex ?? ThemeManager.FormatColorCode(CustomAccentColorValue)
            : settingsStore.Settings.UI.CustomAccentColor;

    private void RefreshBackgroundState()
    {
        OnPropertyChanged(nameof(HasBackgroundImage));
        OnPropertyChanged(nameof(HasBackgroundThumbnail));
        OnPropertyChanged(nameof(BackgroundDisplayName));
    }

    private ImageSource? LoadPreviewThumbnail(string? configuredPath)
    {
        var resolved = ThemeBackgroundImageHelper.ResolveImagePath(configuredPath, appPaths.RoamingPath);
        if (resolved == null || !File.Exists(resolved))
            return null;

        try
        {
            return ThemeBackgroundImageHelper.LoadBitmap(resolved);
        }
        catch
        {
            return null;
        }
    }

    private static int ToPercent(double value) =>
        (int)Math.Round(value * 100.0);
}
