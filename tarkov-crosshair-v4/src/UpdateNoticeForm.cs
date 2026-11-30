// v5.3 (X26, Leo 30 Nov 2026): the small 更新公告 dialog. Built like ThemedDialog (owner font, spacing from the text height,
// Theme.Apply), own title 「更新公告 v5.x」, one accent button 「知道了」. Non-modal: the tray app keeps running behind it.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TarkovCrosshair
{
    internal sealed class UpdateNoticeForm : Form
    {
        private static UpdateNoticeForm open;

        private UpdateNoticeForm(Form owner, string version)
        {
            AutoScaleMode = AutoScaleMode.None;
            Font font = owner != null && !owner.IsDisposed ? owner.Font : Theme.Ui(11f);
            Font = font;
            Text = UpdateNoticeLogic.Title(version);
            if (owner != null && !owner.IsDisposed && owner.Icon != null) Icon = owner.Icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ShowInTaskbar = owner == null; // without the settings window it must still be findable
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            TopMost = owner == null || owner.TopMost;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            int u = Math.Max(8, font.Height);

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 1;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Padding = new Padding(u, u, u, u * 2 / 3);
            Label l = new Label();
            l.Text = UpdateNoticeLogic.Text;
            l.AutoSize = true;
            l.MaximumSize = new Size(u * 30, 0);
            l.Margin = new Padding(0, 0, 0, u);
            t.Controls.Add(l);
            Button ok = new Button();
            ok.Text = UpdateNoticeLogic.ButtonText;
            ok.DialogResult = DialogResult.OK;
            ok.AutoSize = true;
            ok.MinimumSize = new Size(u * 5, u + u / 2);
            ok.Tag = "theme:accent";
            ok.Anchor = AnchorStyles.Right;
            ok.Margin = new Padding(3, 3, 0, 3);
            ok.Padding = new Padding(u / 2, 0, u / 2, 0);
            ok.Click += delegate { Close(); };
            t.Controls.Add(ok);
            Controls.Add(t);
            AcceptButton = ok;
            CancelButton = ok;
            Theme.Apply(this);
        }

        /// <summary>Shows the announcement (one at a time: a second call brings the open one to the front). owner may be null
        /// (no settings window). Never throws.</summary>
        public static void ShowNotice(Form owner, string version)
        {
            try
            {
                if (owner != null && (owner.IsDisposed || !owner.Visible)) owner = null;
                if (open != null && !open.IsDisposed) { open.Activate(); return; }
                UpdateNoticeForm f = new UpdateNoticeForm(owner, version);
                f.FormClosed += delegate { if (open == f) open = null; }; // a non-modal form disposes itself on close
                open = f;
                if (owner != null) f.Show(owner); else f.Show();
                f.Activate();
            }
            catch (Exception ex) { Program.Log("UI: update notice: " + ex); }
        }
    }
}
