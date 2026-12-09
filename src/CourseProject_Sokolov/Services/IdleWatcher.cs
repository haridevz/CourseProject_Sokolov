using System;
using System.Configuration;
using System.Diagnostics;
using System.Windows.Forms;

namespace CourseProject_Sokolov.Services
{
    internal sealed class IdleWatcher : IMessageFilter, IDisposable
    {
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        private readonly Timer _timer;
        private readonly Stopwatch _inactivity = new Stopwatch();
        private bool _fired;

        public event EventHandler TimedOut;

        public IdleWatcher(int timeoutSeconds = 0)
        {
            TimeoutSeconds = timeoutSeconds > 0 ? timeoutSeconds : ReadConfiguredTimeout();
            _timer = new Timer { Interval = 1000 };
            _timer.Tick += OnTick;
        }

        public int TimeoutSeconds { get; private set; }

        public void Start()
        {
            _fired = false;
            _inactivity.Restart();
            Application.AddMessageFilter(this);
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
            _inactivity.Stop();
            Application.RemoveMessageFilter(this);
        }

        public void Reset()
        {
            _inactivity.Restart();
            _fired = false;
        }

        bool IMessageFilter.PreFilterMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_MOUSEMOVE:
                case WM_LBUTTONDOWN:
                case WM_RBUTTONDOWN:
                case WM_MBUTTONDOWN:
                case WM_MOUSEWHEEL:
                case WM_KEYDOWN:
                case WM_SYSKEYDOWN:
                    _inactivity.Restart();
                    break;
            }
            return false;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_fired) return;
            if (_inactivity.Elapsed.TotalSeconds < TimeoutSeconds) return;

            _fired = true;
            _timer.Stop();

            EventHandler handler = TimedOut;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public static int ReadConfiguredTimeout()
        {
            int seconds;
            if (int.TryParse(ConfigurationManager.AppSettings["IdleTimeoutSeconds"], out seconds)
                && seconds > 0)
                return seconds;
            return 30;
        }

        public void Dispose()
        {
            Stop();
            _timer.Dispose();
        }
    }
}
