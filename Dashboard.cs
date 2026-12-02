// Cahoot metrics dashboard (shown after sign-in)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Cahoot
{
    class Metric
    {
        public string Name; public int[] Values;
        public Metric(string name, params int[] values) { Name = name; Values = values; }
    }

    class DashboardData
    {
        public int LabelReady, Processing, Shipped, PartnersYesterday, PartnersLast7Days;
        public string[] Holidays = new string[0];
        public List<Metric> SellerViolations = new List<Metric>();
        public List<Metric> FailedLabels = new List<Metric>();
        public List<Metric> ShipmentInsights = new List<Metric>();
    }

    // Hosts the scrollable dashboard canvas plus the Sign out button
    class Dashboard : UserControl
    {
        public event EventHandler SignOutRequested;
        readonly float S;
        readonly Panel body;
        readonly DashCanvas canvas;
        readonly PillButton signOut;
        readonly HeaderBar header;
        readonly DashboardData data;

        public Dashboard(string user, DashboardData data, Image logo, float scale)
        {
            S = scale; this.data = data;
            Dock = DockStyle.Fill; BackColor = DashCanvas.PageBg;
            body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = DashCanvas.PageBg };
            canvas = new DashCanvas(user, data, logo, scale) { Location = Point.Empty };
            signOut = new PillButton { Text = "Sign out", Font = new Font(Theme.FontName, 9.5f, FontStyle.Bold) };
            signOut.Click += (s, e) => { if (SignOutRequested != null) SignOutRequested(this, EventArgs.Empty); };
            header = new HeaderBar(user, logo, scale) { Dock = DockStyle.Top, Height = (int)(76 * scale) };
            header.Controls.Add(signOut);
            header.Resize += (s, e) => signOut.Bounds = new Rectangle(header.Width - (int)((14 + 96) * S), (int)(22 * S), (int)(96 * S), (int)(32 * S));
            body.Controls.Add(canvas);
            Controls.Add(body);
            Controls.Add(header);
            body.Resize += (s, e) => LayoutCanvas();
            LayoutCanvas();
        }

        void LayoutCanvas()
        {
            int minW = (int)(DashCanvas.MinLogicalWidth * S);
            int w = Math.Max(body.ClientSize.Width, minW);
            int availH = body.ClientSize.Height - (body.ClientSize.Width < minW && !body.HorizontalScroll.Visible ? SystemInformation.HorizontalScrollBarHeight : 0);
            int h = (int)Math.Max(availH, DashCanvas.ContentHeight(data) * S);
            canvas.Size = new Size(w, h);
            canvas.Invalidate();
        }
    }

    // Logo + signed-in email (Sign out button is added as a child control)
    class HeaderBar : Control
    {
        readonly string user; readonly Image logo; readonly float S;
        public HeaderBar(string user, Image logo, float scale)
        {
            this.user = user; this.logo = logo; S = scale; BackColor = DashCanvas.PageBg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(BackColor);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.ScaleTransform(S, S);
            float lw = Width / S;
            float logoH = 56, logoW = logoH * logo.Width / logo.Height;
            g.DrawImage(logo, 18, 10, logoW, logoH);
            using (var f = new Font("Arial", 12.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(28, 28, 28)))
            {
                float tw = g.MeasureString(user, f, PointF.Empty, StringFormat.GenericTypographic).Width;
                g.DrawString(user, f, b, lw - 14 - 96 - 16 - tw, 32, StringFormat.GenericTypographic);
            }
        }
    }

    class DashCanvas : Control
    {
        public static readonly Color PageBg = Color.FromArgb(244, 245, 246);
        static readonly Color Card = Color.White;
        static readonly Color CardBorder = Color.FromArgb(226, 228, 230);
        static readonly Color Heading = Color.FromArgb(28, 28, 28);
        static readonly Color Body = Color.FromArgb(40, 40, 40);
        static readonly Color Gray = Color.FromArgb(140, 140, 140);
        static readonly Color Rule = Color.FromArgb(225, 228, 231);
        static readonly Color Link = Color.FromArgb(44, 138, 230);
        static readonly Color HeaderFill = Color.FromArgb(220, 234, 248);
        static readonly Color Stripe = Color.FromArgb(243, 244, 245);
        static readonly Color InfoBlue = Color.FromArgb(31, 95, 173);
        static readonly Color NumGray = Color.FromArgb(70, 70, 70);

        const string F = "Arial";
        static readonly Font fTitle = new Font(F, 20f, FontStyle.Bold, GraphicsUnit.Pixel);
        static readonly Font fTitle2 = new Font(F, 17f, FontStyle.Bold, GraphicsUnit.Pixel);
        static readonly Font fCaps = new Font(F, 10f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font fStat = new Font(F, 21f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font fSmall = new Font(F, 11.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font fTable = new Font(F, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font fTableB = new Font(F, 12.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        static readonly Font fSub = new Font(F, 9.5f, FontStyle.Regular, GraphicsUnit.Pixel);
        static readonly Font fIcon = new Font(F, 10f, FontStyle.Bold, GraphicsUnit.Pixel);

        // Layout constants (logical pixels at 96 DPI)
        const float Pad = 14, Gap = 14, TopY = 4;
        const float OrdersH = 230, SellerHeadH = 56, FailedHeadH = 52, InsightsHeadH = 56;
        const float HeadRowH = 30, RowH = 30, TwoLineHeadH = 34;

        readonly string user; readonly DashboardData d; readonly float S; readonly Image logo;
        RectangleF refreshRect; DateTime lastRefresh = DateTime.Now;

        public DashCanvas(string user, DashboardData data, Image logo, float scale)
        {
            this.user = user; d = data; S = scale; this.logo = logo;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = PageBg;
        }

        static float SellerH(DashboardData d) { return SellerHeadH + HeadRowH + Math.Max(1, d.SellerViolations.Count) * RowH + 22; }
        static float FailedH(DashboardData d) { return FailedHeadH + TwoLineHeadH + Math.Max(1, d.FailedLabels.Count) * RowH + 22; }
        static float InsightsH(DashboardData d) { return InsightsHeadH + HeadRowH + Math.Max(1, d.ShipmentInsights.Count) * RowH + 24; }

        public const float MinLogicalWidth = 1240;

        public static float ContentHeight(DashboardData dd)
        {
            float left = TopY + OrdersH + Gap + SellerH(dd);
            float right = TopY + FailedH(dd) + Gap + InsightsH(dd);
            return Math.Max(left, right) + 70;
        }


        // ---------- drawing helpers ----------
        Graphics g;
        void Str(string t, Font f, Color c, float x, float y) { using (var b = new SolidBrush(c)) g.DrawString(t, f, b, x, y, StringFormat.GenericTypographic); }
        float W(string t, Font f) { return g.MeasureString(t, f, PointF.Empty, StringFormat.GenericTypographic).Width; }
        void StrC(string t, Font f, Color c, float cx, float y) { Str(t, f, c, cx - W(t, f) / 2, y); }
        void Line(float x1, float y, float x2) { using (var p = new Pen(Rule, 1)) g.DrawLine(p, x1, y, x2, y); }

        void CardBox(float x, float y, float w, float h)
        {
            using (var sh = new SolidBrush(Color.FromArgb(14, 0, 0, 0))) g.FillRectangle(sh, x, y + 2, w, h);
            using (var b = new SolidBrush(Card)) g.FillRectangle(b, x, y, w, h);
            using (var p = new Pen(CardBorder)) g.DrawRectangle(p, x, y, w, h);
        }

        void InfoIcon(float x, float cy)
        {
            using (var b = new SolidBrush(InfoBlue)) g.FillEllipse(b, x, cy - 6.5f, 13, 13);
            StrC("i", fIcon, Color.White, x + 6.5f, cy - 6f);
        }

        void HelpIcon(float x, float cy)
        {
            using (var p = new Pen(Link, 1f)) g.DrawEllipse(p, x, cy - 5.5f, 11, 11);
            StrC("?", fSub, Link, x + 5.5f, cy - 5f);
        }

        void RefreshIcon(float x, float cy)
        {
            using (var p = new Pen(Link, 1.4f))
            {
                g.DrawArc(p, x, cy - 5, 10, 10, 30, 290);
                g.FillPolygon(new SolidBrush(Link), new[] { new PointF(x + 10.5f, cy - 5.5f), new PointF(x + 11f, cy + 0.5f), new PointF(x + 6f, cy - 2f) });
            }
        }

        // Table with a light-blue header; first column left aligned, the rest centered at fractions of the width
        void Table(float x, float y, float w, string[] heads, string[] subs, float[] fr, List<Metric> rows, bool striped, bool helpIconOnName)
        {
            float hh = subs != null ? TwoLineHeadH : HeadRowH;
            // Use the preferred column positions if they fit; otherwise spread the number columns evenly
            float nameEnd = x + 20 + 28, colMin = 0;
            foreach (var m in rows) nameEnd = Math.Max(nameEnd, x + 20 + W(m.Name, fTable) + (helpIconOnName ? 22 : 0) + 24);
            for (int i = 1; i < heads.Length; i++) colMin = Math.Max(colMin, Math.Max(W(heads[i], fTableB), subs != null ? W(subs[i], fSub) : 0) + 18);
            bool fits = x + w * fr[0] - colMin / 2 >= nameEnd && x + w * fr[fr.Length - 1] + colMin / 2 <= x + w;
            for (int i = 1; i < fr.Length && fits; i++) if ((fr[i] - fr[i - 1]) * w < colMin) fits = false;
            if (!fits)
            {
                float slot = (x + w - 8 - nameEnd) / fr.Length;
                fr = new float[fr.Length];
                for (int i = 0; i < fr.Length; i++) fr[i] = (nameEnd + slot * (i + 0.5f) - x) / w;
            }
            using (var b = new SolidBrush(HeaderFill)) g.FillRectangle(b, x, y, w, hh);
            float hy = subs != null ? y + 5 : y + (hh - 13) / 2;
            Str(heads[0], fTableB, Heading, x + 20, hy);
            for (int i = 1; i < heads.Length; i++)
            {
                StrC(heads[i], fTableB, Heading, x + w * fr[i - 1], hy);
                if (subs != null) StrC(subs[i], fSub, Body, x + w * fr[i - 1], hy + 15);
            }
            float ry = y + hh;
            if (rows.Count == 0) { Str("No data", fTable, Gray, x + 20, ry + 8); return; }
            for (int r = 0; r < rows.Count; r++)
            {
                if (striped && r % 2 == 1) using (var b = new SolidBrush(Stripe)) g.FillRectangle(b, x, ry, w, RowH);
                float ty = ry + (RowH - 13) / 2;
                Str(rows[r].Name, fTable, Body, x + 20, ty);
                if (helpIconOnName) HelpIcon(x + 24 + W(rows[r].Name, fTable), ry + RowH / 2);
                for (int i = 0; i < rows[r].Values.Length && i < fr.Length; i++)
                {
                    int v = rows[r].Values[i];
                    StrC(v.ToString(), fTable, v != 0 ? Link : Body, x + w * fr[i], ty);
                }
                ry += RowH;
            }
        }

        // ---------- paint ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            g = e.Graphics;
            g.Clear(PageBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.ScaleTransform(S, S);
            float lw = Width / S, lh = Height / S;


            float colW = lw - 2 * Pad - Gap;
            float leftW = colW * 0.51f, rightW = colW - leftW;
            float lx = Pad, rx = Pad + leftW + Gap;

            // --- Orders Summary / Shipped by Partners / Holidays ---
            float y = TopY;
            CardBox(lx, y, leftW, OrdersH);
            float cx = lx + 32, blockW = Math.Max(leftW * 0.46f, 300);
            Str("Orders Summary", fTitle, Heading, cx, y + 16);
            Str("Today", fSmall, Gray, cx + W("Orders Summary", fTitle) + 6, y + 24);
            Line(cx, y + 44, cx + blockW);
            string[] caps = { "LABEL READY", "PROCESSING", "SHIPPED" };
            int[] nums = { d.LabelReady, d.Processing, d.Shipped };
            for (int i = 0; i < 3; i++)
            {
                float c = cx + blockW / 3 * (i + 0.5f);
                StrC(caps[i], fCaps, Gray, c, y + 50);
                StrC(nums[i].ToString(), fStat, Link, c, y + 64);
            }
            float pw = Math.Max(leftW * 0.26f, 210), px = Math.Max(lx + leftW * 0.70f, cx + blockW + 30); pw = Math.Min(pw, lx + leftW - 20 - px);
            Str("Shipped by Partners", fTitle2, Heading, px, y + 20);
            Line(px, y + 44, px + pw);
            StrC("YESTERDAY", fCaps, Gray, px + pw * 0.25f, y + 50);
            StrC(d.PartnersYesterday.ToString(), fStat, NumGray, px + pw * 0.25f, y + 64);
            StrC("LAST 7 DAYS", fCaps, Gray, px + pw * 0.75f, y + 50);
            StrC(d.PartnersLast7Days.ToString(), fStat, NumGray, px + pw * 0.75f, y + 64);

            Str("Your Recent Holidays", fTitle2, Heading, cx, y + 156);
            Line(cx, y + 179, cx + blockW);
            string hol = d.Holidays.Length > 0 ? string.Join("   ·   ", d.Holidays) : "No recent holidays";
            Str(hol, fSmall, Gray, cx, y + 186);

            // --- Seller Violations ---
            y = TopY + OrdersH + Gap;
            float sh = SellerH(d);
            CardBox(lx, y, leftW, sh);
            Str("Seller Violations", fTitle, Heading, lx + 20, y + 16);
            Line(lx + 20, y + 44, lx + leftW - 20);
            Table(lx + 20, y + SellerHeadH - 4, leftW - 40,
                new[] { "Metric Name", "Today", "Yesterday", "30 days" }, null,
                new[] { 0.625f, 0.775f, 0.917f }, d.SellerViolations, false, false);

            // --- Failed Labels ---
            y = TopY;
            float fh = FailedH(d);
            CardBox(rx, y, rightW, fh);
            Str("Failed Labels", fTitle, Heading, rx + 26, y + 16);
            InfoIcon(rx + 26 + W("Failed Labels", fTitle) + 10, y + 27);
            Line(rx + 20, y + 44, rx + rightW - 20);
            Table(rx + 20, y + FailedHeadH - 4, rightW - 40,
                new[] { "Error", "Your Orders", "Partner Orders", "Your Orders", "Partner Orders" },
                new[] { "", "(today)", "(today)", "(last 7 days)", "(last 7 days)" },
                new[] { 0.265f, 0.39f, 0.77f, 0.905f }, d.FailedLabels, false, true);

            // --- Shipment Insights ---
            y = TopY + fh + Gap;
            CardBox(rx, y, rightW, InsightsH(d));
            Str("Shipment Insights", fTitle, Heading, rx + 20, y + 16);
            float ix = rx + 20 + W("Shipment Insights", fTitle) + 8;
            RefreshIcon(ix, y + 29);
            Str("Refresh", fSmall, Link, ix + 14, y + 23);
            refreshRect = new RectangleF(ix - 2, y + 18, 16 + W("Refresh", fSmall), 20);
            float ii = ix + 14 + W("Refresh", fSmall) + 12;
            InfoIcon(ii, y + 29);
            Str("Updated " + lastRefresh.ToString("h:mm tt"), fSub, Gray, ii + 20, y + 25);
            Line(rx + 20, y + 46, rx + rightW - 20);
            Table(rx + 20, y + InsightsHeadH - 2, rightW - 40,
                new[] { "Metric Name", "Today", "Yesterday", "30 days" }, null,
                new[] { 0.625f, 0.775f, 0.918f }, d.ShipmentInsights, true, false);

            // --- Footer ---
            float contentBottom = Math.Max(TopY + OrdersH + Gap + sh, TopY + fh + Gap + InsightsH(d));
            float fy = Math.Max(contentBottom + 36, lh - 34);
            Str("Copyright © " + DateTime.Now.Year + " Cahoot®. All Rights Reserved.", fSmall, Body, Pad, fy);
            string[] links = { "Terms of Use", "Privacy Policy", "Merchant Code of Conduct", "FAQs", "Developers and API" };
            float lxr = lw - Pad - 10;
            for (int i = links.Length - 1; i >= 0; i--)
            {
                float lwid = W(links[i], fSmall);
                Str(links[i], fSmall, Link, lxr - lwid, fy);
                lxr -= lwid + 24;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = refreshRect.Contains(e.X / S, e.Y / S) ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (refreshRect.Contains(e.X / S, e.Y / S)) { lastRefresh = DateTime.Now; Invalidate(); }
            base.OnMouseClick(e);
        }
    }
}
