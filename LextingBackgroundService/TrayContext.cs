using System;
using System.Drawing;
using System.Windows.Forms;

namespace LextingBackgroundService
{
    sealed class TrayContext : ApplicationContext
    {
        readonly PcSecretStore _store;
        readonly UdpHost _host;
        readonly NotifyIcon _tray;
        readonly PairingForm _pairing;
        readonly Timer _timer;
        readonly ToolStripMenuItem _toggle;

        public TrayContext()
        {
            _store = new PcSecretStore();
            _store.LoadOrCreate();
            _pairing = new PairingForm();
            _host = new UdpHost(_store, SetStatus);
            _toggle = new ToolStripMenuItem(_store.TypingEnabled ? "Stop typing" : "Start typing", null, OnToggle);
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show pairing", null, OnShowPairing);
            menu.Items.Add(_toggle);
            menu.Items.Add("Unpair", null, OnUnpair);
            menu.Items.Add("Exit", null, OnExit);
            _tray = new NotifyIcon
            {
                Icon = AppIcon.Load(),
                Visible = true,
                Text = "Lexting",
                ContextMenuStrip = menu
            };
            _timer = new Timer { Interval = 15 };
            _timer.Tick += (_, __) =>
            {
                _host.Pump();
                // The pairing window kept showing a code after the 5-minute window closed.
                // The PC then ignored the hello and the Quest reported a timeout.
                if (_pairing.Visible && !_store.IsPaired && !_host.PairingOpen)
                {
                    _host.BeginPairing();
                    _pairing.ShowPairing(_host.PairingCode, _store.StaticPublic);
                }
            };
            _timer.Start();
            if (!_store.IsPaired)
                OnShowPairing(null, EventArgs.Empty);
            else
                SetStatus("Ready");
        }

        void OnShowPairing(object sender, EventArgs e)
        {
            _host.BeginPairing();
            _pairing.ShowPairing(_host.PairingCode, _store.StaticPublic);
        }

        void OnToggle(object sender, EventArgs e)
        {
            if (_store.TypingEnabled)
                _host.StopTyping();
            else
                _host.StartTyping();
            _toggle.Text = _store.TypingEnabled ? "Stop typing" : "Start typing";
        }

        void OnUnpair(object sender, EventArgs e)
        {
            _host.Unpair();
            _pairing.ShowPairing(_host.PairingCode, _store.StaticPublic);
        }

        void OnExit(object sender, EventArgs e)
        {
            _timer.Stop();
            _tray.Visible = false;
            _host.Dispose();
            _pairing.Close();
            ExitThread();
        }

        void SetStatus(string status)
        {
            // Pairing succeeded on 197, but this window stayed open and kept the
            // "Lexting pairing" title. SendInput then typed into that focused dialog.
            if (status == "Paired")
                _pairing.HidePairing();
            var text = "Lexting: " + status;
            if (text.Length > 63)
                text = text.Substring(0, 63);
            _tray.Text = text;
        }
    }
}
