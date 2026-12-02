// Cahoot Sign-In - Windows desktop app (.NET Framework 4.x, built into Windows 10/11)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Cahoot Sign In")]
[assembly: AssemblyProduct("Cahoot")]
[assembly: AssemblyCompany("Cahoot")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Cahoot
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { if (Environment.OSVersion.Platform == PlatformID.Win32NT) SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    static class Accounts
    {
        // Activated accounts: email (lower-case) -> SHA-256 hash of password.
        // To activate another account, add a line here and rebuild.
        static readonly Dictionary<string, string> Activated = new Dictionary<string, string>
        {
            { "rjuwono@cahoot.ai", "8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92" },
        };

        // Dashboard metrics per activated account
        static readonly Dictionary<string, DashboardData> Data = new Dictionary<string, DashboardData>
        {
            { "rjuwono@cahoot.ai", new DashboardData {
                LabelReady = 208, Processing = 20, Shipped = 50,
                PartnersYesterday = 405, PartnersLast7Days = 2108,
                Holidays = new[] { "Thu, 26 Nov 2026" },
                SellerViolations = new List<Metric> {
                    new Metric("Shipped in Amazon Seller Central", 0, 0, 6),
                },
                FailedLabels = new List<Metric> {
                    new Metric("Manual Review", 4, 0, 0, 0),
                },
                ShipmentInsights = new List<Metric> {
                    new Metric("Orders Not Yet Shipped", 223, 4, 238),
                    new Metric("Labels Printed Late", 0, 26, 174),
                    new Metric("Returned to Cahoot", 0, 0, 0),
                    new Metric("Returned to Sender", 0, 0, 0),
                    new Metric("Late Origin Scans", 0, 2, 340),
                    new Metric("Carrier Exceptions", 0, 0, 0),
                    new Metric("Carrier Missed SLA", 0, 0, 0),
                    new Metric("Eligible Orders Shipped Outside Cahoot", 0, 38, 677),
                    new Metric("Package Scan Weight / Dim Mismatch", 47, 404, 6778),
                },
            } },
        };

        public static DashboardData DataFor(string email)
        {
            DashboardData d;
            return Data.TryGetValue(email, out d) ? d : new DashboardData();
        }

        public enum Result { Ok, NotActivated, WrongPassword }

        public static Result Check(string email, string password)
        {
            string hash;
            if (!Activated.TryGetValue(email.Trim().ToLowerInvariant(), out hash)) return Result.NotActivated;
            return string.Equals(Sha256(password), hash, StringComparison.OrdinalIgnoreCase) ? Result.Ok : Result.WrongPassword;
        }

        static string Sha256(string s)
        {
            using (var sha = SHA256.Create())
            {
                var b = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                var sb = new StringBuilder();
                foreach (var x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }
    }

    static class Theme
    {
        public static readonly Color Green = Color.FromArgb(0, 170, 0);
        public static readonly Color GreenDark = Color.FromArgb(0, 140, 0);
        public static readonly Color GreenTint = Color.FromArgb(236, 248, 236);
        public static readonly Color Ink = Color.FromArgb(20, 20, 20);
        public static readonly Color Muted = Color.FromArgb(105, 110, 115);
        public static readonly Color Border = Color.FromArgb(205, 210, 214);
        public static readonly Color Error = Color.FromArgb(196, 32, 32);
        public static readonly Color ErrorTint = Color.FromArgb(253, 238, 238);
        public const string FontName = "Segoe UI";
    }

    // Rounded, filled button
    class PillButton : Button
    {
        bool hover;
        public PillButton()
        {
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            BackColor = Theme.Green; ForeColor = Color.White; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(r, 8))
            using (var br = new SolidBrush(Enabled ? (hover ? Theme.GreenDark : BackColor) : Color.FromArgb(150, 200, 150)))
                g.FillPath(br, path);
            TextRenderer.DrawText(g, Text, Font, r, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        public static GraphicsPath Rounded(Rectangle r, int rad)
        {
            var p = new GraphicsPath(); int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    // Text box with padding + border that turns green on focus
    class InputBox : Panel
    {
        public readonly TextBox Box = new TextBox();
        bool focused;
        public InputBox(bool password)
        {
            BackColor = Color.White; Padding = new Padding(10, 9, 10, 7); Height = 40;
            Box.BorderStyle = BorderStyle.None; Box.Dock = DockStyle.Fill;
            Box.Font = new Font(Theme.FontName, 11f); Box.ForeColor = Theme.Ink;
            if (password) Box.UseSystemPasswordChar = true;
            Box.GotFocus += (s, e) => { focused = true; Invalidate(); };
            Box.LostFocus += (s, e) => { focused = false; Invalidate(); };
            Controls.Add(Box);
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            Cursor = Cursors.IBeam; Click += (s, e) => Box.Focus();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(focused ? Theme.Green : Theme.Border, focused ? 2 : 1))
                e.Graphics.DrawRectangle(pen, focused ? new Rectangle(1, 1, Width - 2, Height - 2) : new Rectangle(0, 0, Width - 1, Height - 1));
        }
    }

    // Message panel with a colored left bar
    class NoticePanel : Panel
    {
        public Color Accent = Theme.Green;
        public NoticePanel() { SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var b = new SolidBrush(Accent)) e.Graphics.FillRectangle(b, 0, 0, 4, Height);
        }
    }

    class MainForm : Form
    {
        const int W = 380;          // content width
        const int Left0 = 50;       // content left margin
        readonly Image logo;
        Panel signInView;
        Dashboard dash;
        Button signInButton;
        Size signInClientSize;
        InputBox email, password;
        NoticePanel errorPanel; Label errorLabel;

        public MainForm()
        {
            Text = "Cahoot - Sign In";
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font(Theme.FontName, 9.5f);
            AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(480, 704);

            var asm = Assembly.GetExecutingAssembly();
            using (var s = asm.GetManifestResourceStream("logo.png")) logo = Image.FromStream(new MemoryStream(ReadAll(s)));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { try { using (var s = asm.GetManifestResourceStream("app.ico")) if (s != null) Icon = new Icon(s); } catch { } }

            BuildSignIn();
            Controls.Add(signInView);
            Shown += (s, e) => { signInClientSize = ClientSize; email.Box.Focus(); };
        }

        static byte[] ReadAll(Stream s) { var ms = new MemoryStream(); s.CopyTo(ms); return ms.ToArray(); }

        PictureBox Logo(int y)
        {
            int w = 260, h = (int)(w * (double)logo.Height / logo.Width);
            return new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle((480 - w) / 2, y, w, h) };
        }

        Label Text_(string t, float size, FontStyle st, Color c, int y, int h, ContentAlignment a = ContentAlignment.TopLeft)
        {
            return new Label { Text = t, Font = new Font(Theme.FontName, size, st), ForeColor = c, Bounds = new Rectangle(Left0, y, W, h), TextAlign = a, BackColor = Color.Transparent };
        }

        void BuildSignIn()
        {
            signInView = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var c = signInView.Controls;
            c.Add(Logo(36));

            c.Add(Text_("Sign in", 18f, FontStyle.Bold, Theme.Ink, 150, 40));
            c.Add(Text_("Enter your activated Cahoot account details.", 10f, FontStyle.Regular, Theme.Muted, 190, 22));

            // Activation notice
            var notice = new NoticePanel { BackColor = Theme.GreenTint, Bounds = new Rectangle(Left0, 226, W, 100) };
            notice.Controls.Add(new Label { Text = "Activation required", Font = new Font(Theme.FontName, 10f, FontStyle.Bold), ForeColor = Theme.GreenDark, Bounds = new Rectangle(16, 10, W - 28, 20), BackColor = Color.Transparent });
            notice.Controls.Add(new Label { Text = "Your account must be activated before you can sign in. To request activation, please reach out to your Cahoot Account Manager.", Font = new Font(Theme.FontName, 9.5f), ForeColor = Theme.Ink, Bounds = new Rectangle(16, 32, W - 28, 64), BackColor = Color.Transparent });
            c.Add(notice);

            c.Add(Text_("Email", 9.5f, FontStyle.Bold, Theme.Ink, 344, 20));
            email = new InputBox(false) { Bounds = new Rectangle(Left0, 366, W, 40) };
            c.Add(email);

            c.Add(Text_("Password", 9.5f, FontStyle.Bold, Theme.Ink, 418, 20));
            password = new InputBox(true) { Bounds = new Rectangle(Left0, 440, W, 40) };
            c.Add(password);

            var show = new CheckBox { Text = "Show password", Font = new Font(Theme.FontName, 9f), ForeColor = Theme.Muted, Bounds = new Rectangle(Left0, 486, 160, 22), Cursor = Cursors.Hand };
            show.CheckedChanged += (s, e) => password.Box.UseSystemPasswordChar = !show.Checked;
            c.Add(show);

            errorPanel = new NoticePanel { BackColor = Theme.ErrorTint, Accent = Theme.Error, Bounds = new Rectangle(Left0, 514, W, 54), Visible = false };
            errorLabel = new Label { Font = new Font(Theme.FontName, 9.5f), ForeColor = Theme.Error, Bounds = new Rectangle(14, 6, W - 24, 44), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
            errorPanel.Controls.Add(errorLabel);
            c.Add(errorPanel);

            var btn = new PillButton { Text = "Sign in", Font = new Font(Theme.FontName, 11f, FontStyle.Bold), Bounds = new Rectangle(Left0, 580, W, 46) };
            btn.Click += (s, e) => TrySignIn();
            c.Add(btn);
            AcceptButton = btn; signInButton = btn;

            c.Add(Text_("© " + DateTime.Now.Year + " Cahoot  ·  Power of Many", 8.5f, FontStyle.Regular, Theme.Muted, 664, 20, ContentAlignment.MiddleCenter));

            email.Box.TextChanged += (s, e) => errorPanel.Visible = false;
            password.Box.TextChanged += (s, e) => errorPanel.Visible = false;
        }

        void ShowError(string msg) { errorLabel.Text = msg; errorPanel.Visible = true; }

        void TrySignIn()
        {
            string e = email.Box.Text.Trim(), p = password.Box.Text;
            if (e.Length == 0 || p.Length == 0) { ShowError("Please enter your email and password."); return; }
            switch (Accounts.Check(e, p))
            {
                case Accounts.Result.NotActivated:
                    ShowError("This account has not been activated. Please reach out to your Cahoot Account Manager to request activation.");
                    break;
                case Accounts.Result.WrongPassword:
                    ShowError("Incorrect password. Please try again.");
                    password.Box.SelectAll(); password.Box.Focus();
                    break;
                default:
                    password.Box.Text = "";
                    ShowDashboard(e.Trim().ToLowerInvariant());
                    break;
            }
        }

        void ShowDashboard(string user)
        {
            float scale; using (var g = CreateGraphics()) scale = g.DpiX / 96f;
            signInView.Visible = false;
            dash = new Dashboard(user, Accounts.DataFor(user), logo, scale);
            dash.SignOutRequested += (s, e) => SignOut();
            Controls.Add(dash); dash.BringToFront();
            AcceptButton = null;
            FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true;
            var wa = Screen.FromControl(this).WorkingArea;
            MinimumSize = new Size(Math.Min((int)(1000 * scale), wa.Width), Math.Min((int)(620 * scale), wa.Height));
            WindowState = FormWindowState.Maximized;
            Text = "Cahoot - Dashboard";
        }

        void SignOut()
        {
            if (dash != null) { Controls.Remove(dash); dash.Dispose(); dash = null; }
            WindowState = FormWindowState.Normal;
            MinimumSize = Size.Empty;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            ClientSize = signInClientSize;
            var wa = Screen.FromControl(this).WorkingArea;
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
            signInView.Visible = true; errorPanel.Visible = false;
            AcceptButton = signInButton;
            Text = "Cahoot - Sign In";
            password.Box.Text = ""; password.Box.Focus();
        }
    }
}
