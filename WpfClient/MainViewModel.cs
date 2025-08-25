using Microsoft.Win32;
using System.Collections.ObjectModel;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using System.Runtime.CompilerServices;
using System.Linq;

namespace WpfClient
{
    public class MainViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<WindowInfo> WindowInfos { get; } = new ObservableCollection<WindowInfo>();

        private readonly DispatcherTimer _activityTimer = new DispatcherTimer();
        private DateTime _lastActivityTime = DateTime.Now;

        public MainViewModel()
        {
            // Таймер для проверки активности каждую секунду
            _activityTimer.Interval = TimeSpan.FromSeconds(1);
            _activityTimer.Tick += OnActivityCheck;
            _activityTimer.Start();

            // Подписка на события Windows
            SystemEvents.SessionSwitch += OnSessionSwitch;
        }

        public event PropertyChangedEventHandler PropertyChanged
        {
            add
            {
                ((INotifyPropertyChanged)WindowInfos).PropertyChanged += value;
            }

            remove
            {
                ((INotifyPropertyChanged)WindowInfos).PropertyChanged -= value;
            }
        }

        private void OnActivityCheck(object sender, EventArgs e)
        {
            var currentWindow = GetActiveWindowInfo();
            UpdateWindowActivity(currentWindow);
            CheckUserInactivity();
        }

        private WindowInfo GetActiveWindowInfo()
        {
            // Реализация через WinAPI
            IntPtr hwnd = GetForegroundWindow();
            GetWindowThreadProcessId(hwnd, out uint pid);
            var process = Process.GetProcessById((int)pid);

            return new WindowInfo
            {
                ApplicationName = process.ProcessName,
                WindowTitle = GetWindowTitle(hwnd),
                UserName = process.StartInfo.UserName
            };
        }

        private void UpdateWindowActivity(WindowInfo currentWindow)
        {
            var existing = WindowInfos.FirstOrDefault(w =>
                w.ApplicationName == currentWindow.ApplicationName &&
                w.WindowTitle == currentWindow.WindowTitle);

            if (existing != null)
            {
                existing.ActivityCount++;
            }
            else
            {
                WindowInfos.Add(currentWindow);
            }
        }

        private void CheckUserInactivity()
        {
            var inactiveTime = DateTime.Now - _lastActivityTime;
            foreach (var window in WindowInfos)
            {
                window.InactiveTime = inactiveTime;
            }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            // Обработка блокировки/разблокировки сеанса
            if (e.Reason == SessionSwitchReason.SessionLock)
            {
                _lastActivityTime = DateTime.Now;
            }
        }

        // WinAPI импорты
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        private string GetWindowTitle(IntPtr hwnd)
        {
            StringBuilder buffer = new StringBuilder(256);
            GetWindowText(hwnd, buffer, buffer.Capacity);
            return buffer.ToString();
        }
    }

    public class WindowInfo : INotifyPropertyChanged
    {
        private int _activityCount;
        private TimeSpan _inactiveTime;

        public string ApplicationName { get; set; }
        public string WindowTitle { get; set; }
        public string UserName { get; set; }

        public int ActivityCount
        {
            get => _activityCount;
            set { _activityCount = value; OnPropertyChanged(); }
        }

        public TimeSpan InactiveTime
        {
            get => _inactiveTime;
            set { _inactiveTime = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

}