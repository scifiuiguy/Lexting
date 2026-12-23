using System;
using System.Drawing;
using System.Windows.Forms;
using QRCoder;
using SpatialGestureText.Streaming;

namespace LextingBackgroundService
{
    sealed class PairingForm : Form
    {
        readonly Label _code;
        readonly PictureBox _qr;
        readonly Label _hint;

        public PairingForm()
        {
            Text = "Lexting pairing";
            Icon = AppIcon.Load();
            ShowIcon = true;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(360, 460);
            _code = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 28, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 70
            };
            _qr = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            _hint = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Bottom,
                Height = 60,
                Text = "Type this code on the Quest pairing screen, or scan the QR code."
            };
            Controls.Add(_qr);
            Controls.Add(_hint);
            Controls.Add(_code);
        }

        public void ShowPairing(string code, byte[] pcStaticPublic)
        {
            _code.Text = code;
            var payload = StreamPayload.BuildQr(UdpHost.LocalAddress(), StreamConstants.Port, code, pcStaticPublic);
            using (var generator = new QRCodeGenerator())
            using (var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q))
            using (var qr = new QRCode(data))
            {
                var old = _qr.Image;
                _qr.Image = qr.GetGraphic(8);
                old?.Dispose();
            }
            if (!Visible)
                Show();
            BringToFront();
        }

        public void HidePairing()
        {
            if (Visible)
                Hide();
        }
    }
}
