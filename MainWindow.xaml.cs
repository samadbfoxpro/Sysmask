using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using Path = System.IO.Path;

namespace VideoLockerApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// Modern Animated Lock Screen, In-App Sliding Settings, and Reversible Video Obfuscator
    /// </summary>
    public partial class MainWindow : Window
    {
        // Backup mapping filename for safety
        private const string BackupFileName = "file_map_backup.txt";

        // Recognized standard video extensions for locking
        private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mkv", ".avi", ".mov", ".flv",
            ".wmv", ".webm", ".m4v", ".3gp", ".ts",
            ".mpeg", ".mpg", ".m2ts", ".vob", ".ogv", ".divx", ".f4v"
        };

        private string? _selectedFolderPath;
        private bool _isProcessing;
        private int _logEntryCount;
        private bool _isLoaded;

        // Pattern Lock Controllers for Login and Setup
        private readonly PatternLockEngine _loginPatternEngine = new PatternLockEngine();
        private readonly PatternLockEngine _setupPatternEngine = new PatternLockEngine();
        private string? _tempRecordedSetupPattern;

        public MainWindow()
        {
            InitializeComponent();
        }

        #region Window Lifecycle & Master Authentication

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;
            AuthManager.LoadConfiguration();
            InitializePatternCanvases();
            StartShieldPulseAnimation();
            CheckAuthenticationStatus();
        }

        private void StartShieldPulseAnimation()
        {
            try
            {
                var sb = (Storyboard)FindResource("PulsingShieldStoryboard");
                sb.Begin(this, true);
            }
            catch { }
        }

        private void InitializePatternCanvases()
        {
            _loginPatternEngine.Initialize(LoginPatternCanvas, 210, OnLoginPatternCompleted);
            _setupPatternEngine.Initialize(SetupPatternCanvas, 170, OnSetupPatternCompleted);
        }

        /// <summary>
        /// Checks the authentication status and displays the appropriate login or setup view.
        /// </summary>
        private void CheckAuthenticationStatus()
        {
            if (!AuthManager.IsMasterConfigured())
            {
                // First-time launch: Prompt user to set Master Password
                AuthOverlay.Visibility = Visibility.Visible;
                AuthOverlay.Opacity = 1.0;
                SetupPasswordPanel.Visibility = Visibility.Visible;
                LoginPasswordPanel.Visibility = Visibility.Collapsed;
                LoginPatternPanel.Visibility = Visibility.Collapsed;
                BtnQuickLock.Visibility = Visibility.Collapsed;
                BtnSettings.Visibility = Visibility.Collapsed;
                TxtSetupError.Visibility = Visibility.Collapsed;
                TxtNewPassword.Focus();
            }
            else
            {
                // Authenticated app exists: Display configured login method
                AuthOverlay.Visibility = Visibility.Visible;
                AuthOverlay.Opacity = 1.0;
                SetupPasswordPanel.Visibility = Visibility.Collapsed;
                BtnQuickLock.Visibility = Visibility.Collapsed;
                BtnSettings.Visibility = Visibility.Collapsed;

                if (AuthManager.CurrentAuthMode == AuthModeType.Pattern && AuthManager.IsPatternSet())
                {
                    ShowPatternLogin();
                }
                else
                {
                    ShowPasswordLogin();
                }
            }
        }

        private void ShowPasswordLogin()
        {
            LoginPasswordPanel.Visibility = Visibility.Visible;
            LoginPatternPanel.Visibility = Visibility.Collapsed;
            TxtLoginError.Visibility = Visibility.Collapsed;
            TxtLoginPassword.Password = string.Empty;
            BtnSwitchToPattern.Visibility = AuthManager.IsPatternSet() ? Visibility.Visible : Visibility.Collapsed;
            TxtLoginPassword.Focus();
        }

        private void ShowPatternLogin()
        {
            LoginPasswordPanel.Visibility = Visibility.Collapsed;
            LoginPatternPanel.Visibility = Visibility.Visible;
            TxtPatternLoginError.Visibility = Visibility.Collapsed;
            _loginPatternEngine.ResetPattern();
        }

        private void SetPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            string newPass = TxtNewPassword.Password;
            string confirmPass = TxtConfirmPassword.Password;

            if (string.IsNullOrWhiteSpace(newPass))
            {
                ShowSetupError("Password cannot be empty.");
                TriggerShakeAnimation();
                TxtNewPassword.Focus();
                return;
            }

            if (newPass.Length < 4)
            {
                ShowSetupError("Password must be at least 4 characters long.");
                TriggerShakeAnimation();
                TxtNewPassword.Focus();
                return;
            }

            if (newPass != confirmPass)
            {
                ShowSetupError("Passwords do not match. Please re-enter.");
                TriggerShakeAnimation();
                TxtConfirmPassword.Focus();
                return;
            }

            try
            {
                AuthManager.SavePassword(newPass);
                UnlockUserInterfaceWithAnimation("Master password configured successfully. Welcome!");
            }
            catch (Exception ex)
            {
                ShowSetupError($"Failed to save password: {ex.Message}");
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string password = TxtLoginPassword.Password;

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowLoginError("Please enter your master password.");
                TriggerShakeAnimation();
                TxtLoginPassword.Focus();
                return;
            }

            if (AuthManager.VerifyPassword(password))
            {
                UnlockUserInterfaceWithAnimation("Authentication successful. Welcome back!");
            }
            else
            {
                ShowLoginError("Incorrect password. Please try again.");
                TriggerShakeAnimation();
                TxtLoginPassword.Password = string.Empty;
                TxtLoginPassword.Focus();
            }
        }

        private void SetupPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SetPasswordButton_Click(sender, e);
            }
        }

        private void LoginPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }

        private void QuickLock_Click(object sender, RoutedEventArgs e)
        {
            // Instantly lock the application
            SettingsOverlay.Visibility = Visibility.Collapsed;
            BtnQuickLock.Visibility = Visibility.Collapsed;
            BtnSettings.Visibility = Visibility.Collapsed;

            // Remove any previous animation holding on properties
            AuthOverlay.BeginAnimation(UIElement.OpacityProperty, null);
            AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            AuthCardScaleTransform.ScaleX = 1.0;
            AuthCardScaleTransform.ScaleY = 1.0;

            // Smooth fade-in to lock screen
            AuthOverlay.Opacity = 0.0;
            AuthOverlay.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            AuthOverlay.BeginAnimation(UIElement.OpacityProperty, fadeIn);

            if (AuthManager.CurrentAuthMode == AuthModeType.Pattern && AuthManager.IsPatternSet())
            {
                ShowPatternLogin();
            }
            else
            {
                ShowPasswordLogin();
            }

            AppendLog("[Security] Application locked by user.");
            SetStatus("Application Locked", isReady: false);
        }

        private void SwitchToPattern_Click(object sender, RoutedEventArgs e)
        {
            ShowPatternLogin();
        }

        private void SwitchToPassword_Click(object sender, RoutedEventArgs e)
        {
            ShowPasswordLogin();
        }

        private void UnlockUserInterfaceWithAnimation(string welcomeLog)
        {
            // Smooth unlock fade-out and scale transition
            var fadeOut = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            var scaleUp = new DoubleAnimation(1.0, 1.05, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            fadeOut.Completed += (s, e) =>
            {
                AuthOverlay.Visibility = Visibility.Collapsed;
                AuthOverlay.BeginAnimation(UIElement.OpacityProperty, null);
                AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                AuthOverlay.Opacity = 1.0;
                AuthCardScaleTransform.ScaleX = 1.0;
                AuthCardScaleTransform.ScaleY = 1.0;

                BtnQuickLock.Visibility = Visibility.Visible;
                BtnSettings.Visibility = Visibility.Visible;
                TxtNewPassword.Password = string.Empty;
                TxtConfirmPassword.Password = string.Empty;
                TxtLoginPassword.Password = string.Empty;
                _loginPatternEngine.ResetPattern();
                AppendLog($"[Auth] {welcomeLog}");
                SetStatus("Ready", isReady: true);
            };

            AuthOverlay.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleUp);
            AuthCardScaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleUp);
        }

        private void TriggerShakeAnimation()
        {
            var shakeAnim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromMilliseconds(380)
            };

            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0.0)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-12, KeyTime.FromPercent(0.15)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(12, KeyTime.FromPercent(0.30)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-8, KeyTime.FromPercent(0.45)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(8, KeyTime.FromPercent(0.60)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-4, KeyTime.FromPercent(0.75)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(4, KeyTime.FromPercent(0.90)));
            shakeAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(1.0)));

            AuthCardShakeTransform.BeginAnimation(TranslateTransform.XProperty, shakeAnim);
        }

        private void ShowSetupError(string message)
        {
            TxtSetupError.Text = message;
            TxtSetupError.Visibility = Visibility.Visible;
        }

        private void ShowLoginError(string message)
        {
            TxtLoginError.Text = message;
            TxtLoginError.Visibility = Visibility.Visible;
        }

        #endregion

        #region 3x3 Pattern Lock Events

        private void OnLoginPatternCompleted(string patternSequence)
        {
            if (string.IsNullOrEmpty(patternSequence)) return;

            if (AuthManager.VerifyPattern(patternSequence))
            {
                _loginPatternEngine.HighlightSuccess();
                UnlockUserInterfaceWithAnimation("Pattern authentication successful!");
            }
            else
            {
                _loginPatternEngine.HighlightError();
                TriggerShakeAnimation();
                TxtPatternLoginError.Text = "Incorrect pattern. Please try again.";
                TxtPatternLoginError.Visibility = Visibility.Visible;
            }
        }

        private void OnSetupPatternCompleted(string patternSequence)
        {
            if (patternSequence.Length < 4)
            {
                TxtSettingsPatternStatus.Text = "Pattern too short! Connect at least 4 dots.";
                TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("DangerBrush");
                _tempRecordedSetupPattern = null;
                return;
            }

            _tempRecordedSetupPattern = patternSequence;
            TxtSettingsPatternStatus.Text = $"Pattern recorded ({patternSequence.Length} dots). Click 'Save Pattern'.";
            TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("AccentEmeraldBrush");
        }

        private void ResetLoginPattern_Click(object sender, RoutedEventArgs e)
        {
            _loginPatternEngine.ResetPattern();
            TxtPatternLoginError.Visibility = Visibility.Collapsed;
        }

        private void ResetSetupPattern_Click(object sender, RoutedEventArgs e)
        {
            _setupPatternEngine.ResetPattern();
            _tempRecordedSetupPattern = null;
            TxtSettingsPatternStatus.Text = "Pattern reset. Drag dots on the left.";
            TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush");
        }

        private void SavePattern_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_tempRecordedSetupPattern) || _tempRecordedSetupPattern.Length < 4)
            {
                MessageBox.Show("Please draw a valid pattern with at least 4 dots first.", "Pattern Incomplete", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                AuthManager.SavePattern(_tempRecordedSetupPattern);
                TxtSettingsPatternStatus.Text = "Pattern saved as default unlock method!";
                TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("AccentEmeraldBrush");
                AppendLog("[Security] Master 3x3 Pattern updated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save pattern: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Mouse event triggers for PatternLockEngine
        private void PatternCanvas_MouseDown(object sender, MouseButtonEventArgs e) => _loginPatternEngine.OnMouseDown(e.GetPosition(LoginPatternCanvas));
        private void PatternCanvas_MouseMove(object sender, MouseEventArgs e) => _loginPatternEngine.OnMouseMove(e.GetPosition(LoginPatternCanvas));
        private void PatternCanvas_MouseUp(object sender, MouseButtonEventArgs e) => _loginPatternEngine.OnMouseUp();
        private void PatternCanvas_MouseLeave(object sender, MouseEventArgs e) => _loginPatternEngine.OnMouseLeave();

        private void SetupPatternCanvas_MouseDown(object sender, MouseButtonEventArgs e) => _setupPatternEngine.OnMouseDown(e.GetPosition(SetupPatternCanvas));
        private void SetupPatternCanvas_MouseMove(object sender, MouseEventArgs e) => _setupPatternEngine.OnMouseMove(e.GetPosition(SetupPatternCanvas));
        private void SetupPatternCanvas_MouseUp(object sender, MouseButtonEventArgs e) => _setupPatternEngine.OnMouseUp();
        private void SetupPatternCanvas_MouseLeave(object sender, MouseEventArgs e) => _setupPatternEngine.OnMouseLeave();

        #endregion

        #region In-App Sliding Settings Drawer

        private void ToggleSettingsDrawer_Click(object sender, RoutedEventArgs e)
        {
            if (SettingsOverlay.Visibility == Visibility.Visible)
            {
                CloseSettingsDrawer_Click(sender, e);
            }
            else
            {
                OpenSettingsDrawer();
            }
        }

        private void OpenSettingsDrawer()
        {
            // Populate current values
            RbAuthPassword.IsChecked = (AuthManager.CurrentAuthMode == AuthModeType.Password);
            RbAuthPattern.IsChecked = (AuthManager.CurrentAuthMode == AuthModeType.Pattern);

            if (AuthManager.ObfuscatedExtension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
                RbExtDll.IsChecked = true;
            else if (AuthManager.ObfuscatedExtension.Equals(".dat", StringComparison.OrdinalIgnoreCase))
                RbExtDat.IsChecked = true;
            else
                RbExtSys.IsChecked = true;

            TxtSettingsCurrentPassword.Password = string.Empty;
            TxtSettingsNewPassword.Password = string.Empty;
            TxtSettingsPassFeedback.Visibility = Visibility.Collapsed;

            _setupPatternEngine.ResetPattern();
            _tempRecordedSetupPattern = null;
            TxtSettingsPatternStatus.Text = AuthManager.IsPatternSet() 
                ? "Pattern active. Drag dots to record a new pattern." 
                : "No pattern recorded yet. Drag dots above.";
            TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush");

            SettingsOverlay.Visibility = Visibility.Visible;

            // Slide in animation from right (+450 to 0)
            var slideIn = new DoubleAnimation(450, 0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            SettingsDrawerTransform.BeginAnimation(TranslateTransform.XProperty, slideIn);
        }

        private void CloseSettingsDrawer_Click(object sender, RoutedEventArgs e)
        {
            // Save obfuscation extension
            if (RbExtDll.IsChecked == true)
                AuthManager.ObfuscatedExtension = ".dll";
            else if (RbExtDat.IsChecked == true)
                AuthManager.ObfuscatedExtension = ".dat";
            else
                AuthManager.ObfuscatedExtension = ".sys";

            AuthManager.SaveConfiguration();

            // Slide out animation to right (0 to +450)
            var slideOut = new DoubleAnimation(0, 450, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            slideOut.Completed += (s, ev) =>
            {
                SettingsOverlay.Visibility = Visibility.Collapsed;
            };

            SettingsDrawerTransform.BeginAnimation(TranslateTransform.XProperty, slideOut);
            AppendLog($"[Settings] Preferences saved. Active disguise: {AuthManager.ObfuscatedExtension}");
        }

        private void AuthMode_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoaded || RbAuthPattern == null || TxtSettingsPatternStatus == null) return;

            if (RbAuthPattern.IsChecked == true)
            {
                if (!AuthManager.IsPatternSet() && string.IsNullOrEmpty(_tempRecordedSetupPattern))
                {
                    TxtSettingsPatternStatus.Text = "Please draw and save a pattern below to enable pattern lock.";
                    TxtSettingsPatternStatus.Foreground = (SolidColorBrush)FindResource("WarningBrush");
                }
                AuthManager.CurrentAuthMode = AuthModeType.Pattern;
            }
            else
            {
                AuthManager.CurrentAuthMode = AuthModeType.Password;
            }
            AuthManager.SaveConfiguration();
        }

        private void UpdatePassword_Click(object sender, RoutedEventArgs e)
        {
            string currentPass = TxtSettingsCurrentPassword.Password;
            string newPass = TxtSettingsNewPassword.Password;

            if (string.IsNullOrWhiteSpace(currentPass))
            {
                ShowSettingsPassFeedback("Please enter your current password.", isError: true);
                return;
            }

            if (!AuthManager.VerifyPassword(currentPass))
            {
                ShowSettingsPassFeedback("Current password is incorrect.", isError: true);
                return;
            }

            if (string.IsNullOrWhiteSpace(newPass) || newPass.Length < 4)
            {
                ShowSettingsPassFeedback("New password must be at least 4 characters long.", isError: true);
                return;
            }

            try
            {
                AuthManager.SavePassword(newPass);
                ShowSettingsPassFeedback("Password updated successfully!", isError: false);
                TxtSettingsCurrentPassword.Password = string.Empty;
                TxtSettingsNewPassword.Password = string.Empty;
                AppendLog("[Security] Master Password updated successfully.");
            }
            catch (Exception ex)
            {
                ShowSettingsPassFeedback($"Failed to update: {ex.Message}", isError: true);
            }
        }

        private void ShowSettingsPassFeedback(string message, bool isError)
        {
            TxtSettingsPassFeedback.Text = message;
            TxtSettingsPassFeedback.Foreground = (SolidColorBrush)FindResource(isError ? "DangerBrush" : "AccentEmeraldBrush");
            TxtSettingsPassFeedback.Visibility = Visibility.Visible;
        }

        #endregion

        #region Window Chrome & Drag Controls

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion

        #region Drag & Drop Folder Handling

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (AuthOverlay.Visibility == Visibility.Visible || SettingsOverlay.Visibility == Visibility.Visible)
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
                return;
            }

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0 && Directory.Exists(files[0]))
                {
                    e.Effects = DragDropEffects.Copy;
                    e.Handled = true;
                    return;
                }
            }
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (AuthOverlay.Visibility == Visibility.Visible || SettingsOverlay.Visibility == Visibility.Visible) return;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0)
                {
                    string path = files[0];
                    if (Directory.Exists(path))
                    {
                        SetSelectedFolder(path);
                    }
                    else if (File.Exists(path))
                    {
                        string? parentDir = Path.GetDirectoryName(path);
                        if (!string.IsNullOrEmpty(parentDir) && Directory.Exists(parentDir))
                        {
                            SetSelectedFolder(parentDir);
                        }
                    }
                }
            }
        }

        #endregion

        #region Folder Selection

        private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    Title = "Select Main Directory Containing Video Files",
                    Multiselect = false
                };

                if (!string.IsNullOrEmpty(_selectedFolderPath) && Directory.Exists(_selectedFolderPath))
                {
                    dialog.InitialDirectory = _selectedFolderPath;
                }

                if (dialog.ShowDialog() == true)
                {
                    SetSelectedFolder(dialog.FolderName);
                }
            }
            catch (Exception ex)
            {
                AppendLog($"[Error] Failed to open folder picker: {ex.Message}");
                SetStatus("Folder selection failed", isError: true);
            }
        }

        private void SetSelectedFolder(string folderPath)
        {
            _selectedFolderPath = folderPath;
            TxtFolderPath.Text = folderPath;
            TxtFolderPath.Foreground = (SolidColorBrush)FindResource("TextPrimaryBrush");
            AppendLog($"[Target] Selected directory: \"{folderPath}\"");
            SetStatus("Ready to process selected folder & subfolders", isReady: true);
        }

        #endregion

        #region Recursive Lock Logic with Incremental Filter & Subfolder Append

        private async void LockFolderButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessing) return;

            if (string.IsNullOrWhiteSpace(_selectedFolderPath) || !Directory.Exists(_selectedFolderPath))
            {
                MessageBox.Show("Please select a valid directory first.", "No Folder Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetProcessingState(true, "Scanning and obfuscating new video files recursively...");

            try
            {
                string targetFolder = _selectedFolderPath;
                string activeExt = AuthManager.ObfuscatedExtension;
                var progress = new Progress<ProgressReport>(report =>
                {
                    if (report.LogMessage != null) AppendLog(report.LogMessage);
                    if (report.StatusText != null) SetStatus(report.StatusText, isWorking: true);
                });

                var summary = await Task.Run(() => ObfuscateVideosRecursively(targetFolder, activeExt, progress));

                AppendLog($"[Complete] Lock process finished: {summary.ProcessedCount} new videos obfuscated, {summary.SkippedCount} existing/skipped.");
                SetStatus($"Incremental Lock Complete ({summary.ProcessedCount} new files locked)", isSuccess: true);
            }
            catch (Exception ex)
            {
                AppendLog($"[Fatal Error] Lock operation encountered an error: {ex.Message}");
                SetStatus("Operation failed", isError: true);
            }
            finally
            {
                SetProcessingState(false);
            }
        }

        private OperationSummary ObfuscateVideosRecursively(string rootFolder, string activeExt, IProgress<ProgressReport> progress)
        {
            var summary = new OperationSummary();
            var modifiedBackupFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            IEnumerable<string> allFiles;
            try
            {
                allFiles = Directory.EnumerateFiles(rootFolder, "*.*", SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                progress.Report(new ProgressReport { LogMessage = $"[Access Denied] Unable to enumerate directory: {ex.Message}" });
                return summary;
            }

            foreach (var filePath in allFiles)
            {
                try
                {
                    string fileName = Path.GetFileName(filePath);

                    // Skip the backup map file itself
                    if (string.Equals(fileName, BackupFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string extension = Path.GetExtension(filePath);

                    // Skip already obfuscated files (.sys, .dll, .dat)
                    if (string.Equals(extension, activeExt, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".sys", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".dll", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(extension, ".dat", StringComparison.OrdinalIgnoreCase))
                    {
                        summary.SkippedCount++;
                        continue;
                    }

                    // Only process un-obfuscated video files matching standard extensions
                    if (!VideoExtensions.Contains(extension))
                    {
                        continue;
                    }

                    string? directory = Path.GetDirectoryName(filePath);
                    if (string.IsNullOrEmpty(directory))
                    {
                        directory = rootFolder;
                    }

                    string originalFileNameWithExt = fileName;

                    // Reversible safe Base64 transformation
                    string base64Encoded = EncodeStringToSafeBase64(originalFileNameWithExt);
                    string targetFileName = $"{base64Encoded}{activeExt}";
                    string targetFilePath = Path.Combine(directory, targetFileName);

                    // Skip if target name collision exists
                    if (File.Exists(targetFilePath))
                    {
                        progress.Report(new ProgressReport
                        {
                            LogMessage = $"[Skip] Target file already exists: \"{targetFileName}\""
                        });
                        summary.SkippedCount++;
                        continue;
                    }

                    // Perform atomic file rename
                    File.Move(filePath, targetFilePath);

                    // Append mapping to file_map_backup.txt inside this specific subfolder
                    string subfolderBackupPath = Path.Combine(directory, BackupFileName);
                    AppendToSubfolderBackupFile(subfolderBackupPath, $"{targetFileName}|{originalFileNameWithExt}");
                    modifiedBackupFiles.Add(subfolderBackupPath);

                    summary.ProcessedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[LOCKED] \"{originalFileNameWithExt}\" -> \"{targetFileName}\"",
                        StatusText = $"Obfuscated {summary.ProcessedCount} new video files..."
                    });
                }
                catch (IOException ioEx)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - In Use] {Path.GetFileName(filePath)} ({ioEx.Message})"
                    });
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - Access Denied] {Path.GetFileName(filePath)} ({uaEx.Message})"
                    });
                }
                catch (Exception ex)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - Error] {Path.GetFileName(filePath)}: {ex.Message}"
                    });
                }
            }

            // Ensure all touched backup files are marked Hidden
            foreach (var backupPath in modifiedBackupFiles)
            {
                EnsureFileIsHidden(backupPath);
            }

            return summary;
        }

        #endregion

        #region Recursive Unlock Logic & Subfolder Cleanup

        private async void UnlockFolderButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isProcessing) return;

            if (string.IsNullOrWhiteSpace(_selectedFolderPath) || !Directory.Exists(_selectedFolderPath))
            {
                MessageBox.Show("Please select a valid directory first.", "No Folder Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetProcessingState(true, "Scanning and restoring locked files across all subfolders...");

            try
            {
                string targetFolder = _selectedFolderPath;
                var progress = new Progress<ProgressReport>(report =>
                {
                    if (report.LogMessage != null) AppendLog(report.LogMessage);
                    if (report.StatusText != null) SetStatus(report.StatusText, isWorking: true);
                });

                var summary = await Task.Run(() => RestoreVideosRecursively(targetFolder, progress));

                AppendLog($"[Complete] Restore process finished: {summary.ProcessedCount} files restored, {summary.SkippedCount} skipped.");
                SetStatus($"Restore Complete ({summary.ProcessedCount} files unlocked)", isSuccess: true);
            }
            catch (Exception ex)
            {
                AppendLog($"[Fatal Error] Restore operation encountered an error: {ex.Message}");
                SetStatus("Operation failed", isError: true);
            }
            finally
            {
                SetProcessingState(false);
            }
        }

        private OperationSummary RestoreVideosRecursively(string rootFolder, IProgress<ProgressReport> progress)
        {
            var summary = new OperationSummary();

            IEnumerable<string> allFiles;
            try
            {
                allFiles = Directory.EnumerateFiles(rootFolder, "*.*", SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                progress.Report(new ProgressReport { LogMessage = $"[Access Denied] Unable to enumerate directory: {ex.Message}" });
                return summary;
            }

            var lockedFiles = allFiles.Where(f =>
            {
                string ext = Path.GetExtension(f);
                return string.Equals(ext, ".sys", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(ext, ".dll", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(ext, ".dat", StringComparison.OrdinalIgnoreCase);
            });

            foreach (var filePath in lockedFiles)
            {
                try
                {
                    string fileName = Path.GetFileName(filePath);
                    string? directory = Path.GetDirectoryName(filePath);
                    if (string.IsNullOrEmpty(directory))
                    {
                        directory = rootFolder;
                    }

                    string base64Token = Path.GetFileNameWithoutExtension(filePath);

                    if (!TryDecodeSafeBase64ToString(base64Token, out string originalFileName) || string.IsNullOrWhiteSpace(originalFileName))
                    {
                        summary.SkippedCount++;
                        continue;
                    }

                    if (originalFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    {
                        summary.SkippedCount++;
                        continue;
                    }

                    string targetFilePath = Path.Combine(directory, originalFileName);

                    if (File.Exists(targetFilePath))
                    {
                        progress.Report(new ProgressReport
                        {
                            LogMessage = $"[Skip] Target restored file already exists: \"{originalFileName}\""
                        });
                        summary.SkippedCount++;
                        continue;
                    }

                    File.Move(filePath, targetFilePath);

                    summary.ProcessedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[RESTORED] \"{fileName}\" -> \"{originalFileName}\"",
                        StatusText = $"Restored {summary.ProcessedCount} video files..."
                    });
                }
                catch (IOException ioEx)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - In Use] {Path.GetFileName(filePath)} ({ioEx.Message})"
                    });
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - Access Denied] {Path.GetFileName(filePath)} ({uaEx.Message})"
                    });
                }
                catch (Exception ex)
                {
                    summary.SkippedCount++;
                    progress.Report(new ProgressReport
                    {
                        LogMessage = $"[Skipped - Error] {Path.GetFileName(filePath)}: {ex.Message}"
                    });
                }
            }

            CleanupAllBackupFilesRecursively(rootFolder, progress);

            return summary;
        }

        #endregion

        #region Subfolder Backup Log Management (Append Mode & Hidden Attribute)

        private static void AppendToSubfolderBackupFile(string backupFilePath, string logLine)
        {
            try
            {
                if (File.Exists(backupFilePath))
                {
                    File.SetAttributes(backupFilePath, FileAttributes.Normal);
                }

                File.AppendAllLines(backupFilePath, new[] { logLine }, Encoding.UTF8);
                File.SetAttributes(backupFilePath, FileAttributes.Hidden);
            }
            catch
            {
                // Silently ignore to ensure video file renaming is never interrupted
            }
        }

        private static void EnsureFileIsHidden(string backupFilePath)
        {
            try
            {
                if (File.Exists(backupFilePath))
                {
                    File.SetAttributes(backupFilePath, FileAttributes.Hidden);
                }
            }
            catch
            {
                // Ignore attribute assignment errors
            }
        }

        private static void CleanupAllBackupFilesRecursively(string rootFolder, IProgress<ProgressReport> progress)
        {
            try
            {
                var backupFiles = Directory.EnumerateFiles(rootFolder, BackupFileName, SearchOption.AllDirectories);

                foreach (var file in backupFiles)
                {
                    try
                    {
                        File.SetAttributes(file, FileAttributes.Normal);
                        File.Delete(file);
                        progress.Report(new ProgressReport
                        {
                            LogMessage = $"[Cleanup] Deleted backup map in: \"{Path.GetDirectoryName(file)}\""
                        });
                    }
                    catch
                    {
                        // Ignore individual deletion exceptions
                    }
                }
            }
            catch
            {
                // Ignore directory enumeration exceptions
            }
        }

        #endregion

        #region Safe Base64 Reversible Encoding Utilities

        private static string EncodeStringToSafeBase64(string plainText)
        {
            byte[] plainTextBytes = Encoding.UTF8.GetBytes(plainText);
            string base64 = Convert.ToBase64String(plainTextBytes);
            return base64.Replace('/', '_');
        }

        private static bool TryDecodeSafeBase64ToString(string safeBase64, out string result)
        {
            result = string.Empty;
            try
            {
                string base64 = safeBase64.Replace('_', '/');

                int mod4 = base64.Length % 4;
                if (mod4 > 0)
                {
                    base64 += new string('=', 4 - mod4);
                }

                byte[] base64Bytes = Convert.FromBase64String(base64);
                result = Encoding.UTF8.GetString(base64Bytes);
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region UI State & Logging Helpers

        private void SetProcessingState(bool isProcessing, string? message = null)
        {
            _isProcessing = isProcessing;
            BtnLock.IsEnabled = !isProcessing;
            BtnUnlock.IsEnabled = !isProcessing;
            OperationProgressBar.Visibility = isProcessing ? Visibility.Visible : Visibility.Collapsed;

            if (isProcessing && message != null)
            {
                SetStatus(message, isWorking: true);
            }
        }

        private void SetStatus(string message, bool isReady = false, bool isWorking = false, bool isSuccess = false, bool isError = false)
        {
            TxtStatus.Text = message;

            if (isError)
            {
                StatusDot.Fill = (SolidColorBrush)FindResource("DangerBrush");
            }
            else if (isSuccess)
            {
                StatusDot.Fill = (SolidColorBrush)FindResource("AccentEmeraldBrush");
            }
            else if (isWorking)
            {
                StatusDot.Fill = (SolidColorBrush)FindResource("WarningBrush");
            }
            else
            {
                StatusDot.Fill = (SolidColorBrush)FindResource("AccentIndigoBrush");
            }
        }

        private void AppendLog(string message)
        {
            string timeStamp = DateTime.Now.ToString("HH:mm:ss");
            string entry = $"[{timeStamp}] {message}";

            if (string.IsNullOrWhiteSpace(TxtLogConsole.Text))
            {
                TxtLogConsole.Text = entry;
            }
            else
            {
                TxtLogConsole.AppendText(Environment.NewLine + entry);
            }

            _logEntryCount++;
            TxtLogCounter.Text = $"({_logEntryCount} operations)";
            LogScrollViewer.ScrollToEnd();
        }

        private void ClearLogButton_Click(object sender, RoutedEventArgs e)
        {
            TxtLogConsole.Text = $"[{DateTime.Now:HH:mm:ss}] [System] Activity log cleared.";
            _logEntryCount = 0;
            TxtLogCounter.Text = "(0 operations)";
        }

        #endregion

        #region Internal Helper Models & Auth Manager

        private class OperationSummary
        {
            public int ProcessedCount { get; set; }
            public int SkippedCount { get; set; }
        }

        private class ProgressReport
        {
            public string? LogMessage { get; set; }
            public string? StatusText { get; set; }
        }

        public enum AuthModeType
        {
            Password = 0,
            Pattern = 1
        }

        /// <summary>
        /// Manages configuration, password hashing, and pattern hashing.
        /// </summary>
        private static class AuthManager
        {
            private static readonly string VaultDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SysMask");

            private static readonly string VaultPasswordFile = Path.Combine(VaultDirectory, "pass.dat");
            private static readonly string VaultPatternFile = Path.Combine(VaultDirectory, "pattern.dat");
            private static readonly string SettingsFile = Path.Combine(VaultDirectory, "config.json");

            public static AuthModeType CurrentAuthMode { get; set; } = AuthModeType.Password;
            public static string ObfuscatedExtension { get; set; } = ".sys";

            public static void LoadConfiguration()
            {
                try
                {
                    // Migrate from old directory if exists
                    string oldDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VideoLockerApp");
                    if (Directory.Exists(oldDir) && !Directory.Exists(VaultDirectory))
                    {
                        Directory.Move(oldDir, VaultDirectory);
                    }
                    if (File.Exists(SettingsFile))
                    {
                        string json = File.ReadAllText(SettingsFile);
                        var data = JsonSerializer.Deserialize<AppConfigData>(json);
                        if (data != null)
                        {
                            CurrentAuthMode = data.AuthMode;
                            if (!string.IsNullOrWhiteSpace(data.ObfuscatedExtension))
                                ObfuscatedExtension = data.ObfuscatedExtension;
                        }
                    }
                }
                catch { }
            }

            public static void SaveConfiguration()
            {
                try
                {
                    Directory.CreateDirectory(VaultDirectory);
                    var data = new AppConfigData
                    {
                        AuthMode = CurrentAuthMode,
                        ObfuscatedExtension = ObfuscatedExtension
                    };
                    string json = JsonSerializer.Serialize(data);
                    File.WriteAllText(SettingsFile, json);
                }
                catch { }
            }

            public static bool IsMasterConfigured() => File.Exists(VaultPasswordFile) || File.Exists(VaultPatternFile);
            public static bool IsPasswordSet() => File.Exists(VaultPasswordFile);
            public static bool IsPatternSet() => File.Exists(VaultPatternFile);

            public static void SavePassword(string password)
            {
                SaveHashedSecret(VaultPasswordFile, password);
                SaveConfiguration();
            }

            public static bool VerifyPassword(string password)
            {
                return VerifyHashedSecret(VaultPasswordFile, password);
            }

            public static void SavePattern(string pattern)
            {
                SaveHashedSecret(VaultPatternFile, pattern);
                CurrentAuthMode = AuthModeType.Pattern;
                SaveConfiguration();
            }

            public static bool VerifyPattern(string pattern)
            {
                return VerifyHashedSecret(VaultPatternFile, pattern);
            }

            private static void SaveHashedSecret(string filePath, string secret)
            {
                Directory.CreateDirectory(VaultDirectory);
                byte[] salt = RandomNumberGenerator.GetBytes(16);

                using var pbkdf2 = new Rfc2898DeriveBytes(secret, salt, 100_000, HashAlgorithmName.SHA256);
                byte[] hash = pbkdf2.GetBytes(32);

                byte[] payload = new byte[48];
                Buffer.BlockCopy(salt, 0, payload, 0, 16);
                Buffer.BlockCopy(hash, 0, payload, 16, 32);

                File.WriteAllBytes(filePath, payload);
            }

            private static bool VerifyHashedSecret(string filePath, string secret)
            {
                if (!File.Exists(filePath)) return false;

                byte[] payload = File.ReadAllBytes(filePath);
                if (payload.Length != 48) return false;

                byte[] salt = new byte[16];
                byte[] storedHash = new byte[32];

                Buffer.BlockCopy(payload, 0, salt, 0, 16);
                Buffer.BlockCopy(payload, 16, storedHash, 0, 32);

                using var pbkdf2 = new Rfc2898DeriveBytes(secret, salt, 100_000, HashAlgorithmName.SHA256);
                byte[] computedHash = pbkdf2.GetBytes(32);

                return CryptographicOperations.FixedTimeEquals(storedHash, computedHash);
            }

            private class AppConfigData
            {
                public AuthModeType AuthMode { get; set; }
                public string ObfuscatedExtension { get; set; } = ".sys";
            }
        }

        #endregion

        #region Pattern Lock Engine (Interactive 3x3 Grid with Vector Animations)

        /// <summary>
        /// Handles vector drawing, dot collision, dynamic line dragging, and sequence recording for a 3x3 pattern canvas.
        /// </summary>
        private class PatternLockEngine
        {
            private Canvas? _canvas;
            private double _size;
            private Action<string>? _onCompleted;
            private readonly List<Point> _dotCenters = new List<Point>();
            private readonly List<Ellipse> _dotVisuals = new List<Ellipse>();
            private readonly List<Ellipse> _outerVisuals = new List<Ellipse>();
            private readonly List<int> _activeSequence = new List<int>();
            private readonly List<Line> _connectingLines = new List<Line>();
            private Line? _activeTrackingLine;
            private bool _isDrawing;

            private static readonly SolidColorBrush DotNormalBrush = new SolidColorBrush(Color.FromRgb(158, 158, 175)); // #9E9EAF
            private static readonly SolidColorBrush DotActiveBrush = new SolidColorBrush(Color.FromRgb(99, 102, 241));  // #6366F1
            private static readonly SolidColorBrush DotSuccessBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)); // #10B981
            private static readonly SolidColorBrush DotErrorBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68));    // #EF4444
            private static readonly SolidColorBrush LineBrush = new SolidColorBrush(Color.FromArgb(210, 99, 102, 241));

            public void Initialize(Canvas canvas, double size, Action<string> onCompleted)
            {
                _canvas = canvas;
                _size = size;
                _onCompleted = onCompleted;
                BuildGrid();
            }

            private void BuildGrid()
            {
                if (_canvas == null) return;
                _canvas.Children.Clear();
                _dotCenters.Clear();
                _dotVisuals.Clear();
                _outerVisuals.Clear();
                _connectingLines.Clear();

                double padding = _size * 0.20;
                double step = (_size - (padding * 2)) / 2;

                for (int row = 0; row < 3; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        double x = padding + (col * step);
                        double y = padding + (row * step);
                        var center = new Point(x, y);
                        _dotCenters.Add(center);

                        // Outer glowing ring
                        var outer = new Ellipse
                        {
                            Width = 32,
                            Height = 32,
                            Fill = Brushes.Transparent,
                            Stroke = Brushes.Transparent,
                            StrokeThickness = 2
                        };
                        Canvas.SetLeft(outer, x - 16);
                        Canvas.SetTop(outer, y - 16);
                        _canvas.Children.Add(outer);
                        _outerVisuals.Add(outer);

                        // Inner central dot
                        var inner = new Ellipse
                        {
                            Width = 10,
                            Height = 10,
                            Fill = DotNormalBrush
                        };
                        Canvas.SetLeft(inner, x - 5);
                        Canvas.SetTop(inner, y - 5);
                        _canvas.Children.Add(inner);
                        _dotVisuals.Add(inner);
                    }
                }
            }

            public void OnMouseDown(Point mousePos)
            {
                int dotIndex = FindClosestDot(mousePos, 24);
                if (dotIndex != -1)
                {
                    ResetPattern();
                    _isDrawing = true;
                    ConnectDot(dotIndex);
                }
            }

            public void OnMouseMove(Point mousePos)
            {
                if (!_isDrawing || _canvas == null || _activeSequence.Count == 0) return;

                Point lastCenter = _dotCenters[_activeSequence.Last()];

                // Update active tracking line
                if (_activeTrackingLine == null)
                {
                    _activeTrackingLine = new Line
                    {
                        Stroke = LineBrush,
                        StrokeThickness = 3,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };
                    _canvas.Children.Add(_activeTrackingLine);
                }

                _activeTrackingLine.X1 = lastCenter.X;
                _activeTrackingLine.Y1 = lastCenter.Y;
                _activeTrackingLine.X2 = mousePos.X;
                _activeTrackingLine.Y2 = mousePos.Y;

                // Check collision with unvisited dots
                int nextDot = FindClosestDot(mousePos, 22);
                if (nextDot != -1 && !_activeSequence.Contains(nextDot))
                {
                    ConnectDot(nextDot);
                }
            }

            public void OnMouseUp()
            {
                if (!_isDrawing) return;
                _isDrawing = false;

                if (_activeTrackingLine != null && _canvas != null)
                {
                    _canvas.Children.Remove(_activeTrackingLine);
                    _activeTrackingLine = null;
                }

                if (_activeSequence.Count > 0)
                {
                    string sequence = string.Join("", _activeSequence);
                    _onCompleted?.Invoke(sequence);
                }
            }

            public void OnMouseLeave()
            {
                if (_isDrawing)
                {
                    OnMouseUp();
                }
            }

            private void ConnectDot(int index)
            {
                if (_canvas == null) return;

                if (_activeSequence.Count > 0)
                {
                    Point prevCenter = _dotCenters[_activeSequence.Last()];
                    Point newCenter = _dotCenters[index];

                    var fixedLine = new Line
                    {
                        X1 = prevCenter.X,
                        Y1 = prevCenter.Y,
                        X2 = newCenter.X,
                        Y2 = newCenter.Y,
                        Stroke = DotActiveBrush,
                        StrokeThickness = 3.5,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };

                    _canvas.Children.Insert(0, fixedLine);
                    _connectingLines.Add(fixedLine);
                }

                _activeSequence.Add(index);

                // Highlight dot
                _dotVisuals[index].Fill = DotActiveBrush;
                _outerVisuals[index].Stroke = new SolidColorBrush(Color.FromArgb(90, 99, 102, 241));
                _outerVisuals[index].Fill = new SolidColorBrush(Color.FromArgb(35, 99, 102, 241));
            }

            private int FindClosestDot(Point pos, double maxRadius)
            {
                for (int i = 0; i < _dotCenters.Count; i++)
                {
                    double dist = Math.Sqrt(Math.Pow(pos.X - _dotCenters[i].X, 2) + Math.Pow(pos.Y - _dotCenters[i].Y, 2));
                    if (dist <= maxRadius) return i;
                }
                return -1;
            }

            public void ResetPattern()
            {
                _isDrawing = false;
                _activeSequence.Clear();

                if (_canvas != null)
                {
                    foreach (var line in _connectingLines)
                    {
                        _canvas.Children.Remove(line);
                    }
                    _connectingLines.Clear();

                    if (_activeTrackingLine != null)
                    {
                        _canvas.Children.Remove(_activeTrackingLine);
                        _activeTrackingLine = null;
                    }
                }

                for (int i = 0; i < _dotVisuals.Count; i++)
                {
                    _dotVisuals[i].Fill = DotNormalBrush;
                    _outerVisuals[i].Stroke = Brushes.Transparent;
                    _outerVisuals[i].Fill = Brushes.Transparent;
                }
            }

            public void HighlightSuccess()
            {
                foreach (int idx in _activeSequence)
                {
                    _dotVisuals[idx].Fill = DotSuccessBrush;
                    _outerVisuals[idx].Stroke = DotSuccessBrush;
                }
                foreach (var line in _connectingLines)
                {
                    line.Stroke = DotSuccessBrush;
                }
            }

            public void HighlightError()
            {
                foreach (int idx in _activeSequence)
                {
                    _dotVisuals[idx].Fill = DotErrorBrush;
                    _outerVisuals[idx].Stroke = DotErrorBrush;
                }
                foreach (var line in _connectingLines)
                {
                    line.Stroke = DotErrorBrush;
                }
            }
        }

        #endregion
    }
}