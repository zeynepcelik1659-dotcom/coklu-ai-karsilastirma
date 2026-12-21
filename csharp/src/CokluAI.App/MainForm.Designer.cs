namespace CokluAI.App
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlHeader = new CokluAI.App.Ui.GradientHeader();
            this.logo = new CokluAI.App.Ui.AppLogo();
            this.btnNavSorgu = new CokluAI.App.Ui.PillButton();
            this.btnNavGecmis = new CokluAI.App.Ui.PillButton();
            this.btnNavGeriBildirim = new CokluAI.App.Ui.PillButton();
            this.pnlHost = new System.Windows.Forms.Panel();
            this.pageAsk = new CokluAI.App.AskPage();
            this.pageHistory = new CokluAI.App.HistoryPage();
            this.pageFeedback = new CokluAI.App.FeedbackPage();
            this.lblToast = new System.Windows.Forms.Label();
            this.tmrToast = new System.Windows.Forms.Timer(this.components);
            this.pnlHeader.SuspendLayout();
            this.pnlHost.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlHeader
            //
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlHeader.Controls.Add(this.logo);
            this.pnlHeader.Controls.Add(this.btnNavSorgu);
            this.pnlHeader.Controls.Add(this.btnNavGecmis);
            this.pnlHeader.Controls.Add(this.btnNavGeriBildirim);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1304, 72);
            this.pnlHeader.TabIndex = 0;
            this.pnlHeader.Resize += new System.EventHandler(this.pnlHeader_Resize);
            //
            // logo
            //
            this.logo.BackColor = System.Drawing.Color.Transparent;
            this.logo.Location = new System.Drawing.Point(20, 16);
            this.logo.Name = "logo";
            this.logo.Size = new System.Drawing.Size(184, 40);
            this.logo.TabIndex = 0;
            this.logo.TabStop = false;
            //
            // btnNavSorgu
            //
            this.btnNavSorgu.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnNavSorgu.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnNavSorgu.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.btnNavSorgu.Kind = CokluAI.App.Ui.ButtonKind.Primary;
            this.btnNavSorgu.Location = new System.Drawing.Point(959, 17);
            this.btnNavSorgu.Name = "btnNavSorgu";
            this.btnNavSorgu.Size = new System.Drawing.Size(98, 37);
            this.btnNavSorgu.TabIndex = 1;
            this.btnNavSorgu.Text = "Sorgu";
            this.btnNavSorgu.Click += new System.EventHandler(this.btnNavSorgu_Click);
            //
            // btnNavGecmis
            //
            this.btnNavGecmis.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnNavGecmis.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnNavGecmis.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.btnNavGecmis.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnNavGecmis.Location = new System.Drawing.Point(1065, 21);
            this.btnNavGecmis.Name = "btnNavGecmis";
            this.btnNavGecmis.Size = new System.Drawing.Size(81, 29);
            this.btnNavGecmis.TabIndex = 2;
            this.btnNavGecmis.Text = "Geçmiş";
            this.btnNavGecmis.Click += new System.EventHandler(this.btnNavGecmis_Click);
            //
            // btnNavGeriBildirim
            //
            this.btnNavGeriBildirim.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnNavGeriBildirim.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnNavGeriBildirim.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.btnNavGeriBildirim.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnNavGeriBildirim.Location = new System.Drawing.Point(1154, 21);
            this.btnNavGeriBildirim.Name = "btnNavGeriBildirim";
            this.btnNavGeriBildirim.Size = new System.Drawing.Size(126, 29);
            this.btnNavGeriBildirim.TabIndex = 3;
            this.btnNavGeriBildirim.Text = "Geri Bildirimler";
            this.btnNavGeriBildirim.Click += new System.EventHandler(this.btnNavGeriBildirim_Click);
            //
            // pnlHost
            //
            this.pnlHost.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlHost.Controls.Add(this.pageAsk);
            this.pnlHost.Controls.Add(this.pageHistory);
            this.pnlHost.Controls.Add(this.pageFeedback);
            this.pnlHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlHost.Location = new System.Drawing.Point(0, 72);
            this.pnlHost.Name = "pnlHost";
            this.pnlHost.Size = new System.Drawing.Size(1304, 789);
            this.pnlHost.TabIndex = 1;
            //
            // pageAsk
            //
            this.pageAsk.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pageAsk.Location = new System.Drawing.Point(0, 0);
            this.pageAsk.Name = "pageAsk";
            this.pageAsk.Size = new System.Drawing.Size(1304, 789);
            this.pageAsk.TabIndex = 0;
            //
            // pageHistory
            //
            this.pageHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pageHistory.Location = new System.Drawing.Point(0, 0);
            this.pageHistory.Name = "pageHistory";
            this.pageHistory.Size = new System.Drawing.Size(1304, 789);
            this.pageHistory.TabIndex = 1;
            this.pageHistory.Visible = false;
            //
            // pageFeedback
            //
            this.pageFeedback.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pageFeedback.Location = new System.Drawing.Point(0, 0);
            this.pageFeedback.Name = "pageFeedback";
            this.pageFeedback.Size = new System.Drawing.Size(1304, 789);
            this.pageFeedback.TabIndex = 2;
            this.pageFeedback.Visible = false;
            //
            // lblToast
            //
            this.lblToast.BackColor = System.Drawing.Color.FromArgb(42, 49, 66);
            this.lblToast.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblToast.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblToast.Location = new System.Drawing.Point(562, 791);
            this.lblToast.Name = "lblToast";
            this.lblToast.Size = new System.Drawing.Size(180, 42);
            this.lblToast.TabIndex = 2;
            this.lblToast.Text = "Bildirim mesajı";
            this.lblToast.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblToast.UseMnemonic = false;
            this.lblToast.Visible = false;
            //
            // tmrToast
            //
            this.tmrToast.Interval = 2600;
            this.tmrToast.Tick += new System.EventHandler(this.tmrToast_Tick);
            //
            // MainForm
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.ClientSize = new System.Drawing.Size(1304, 861);
            this.Controls.Add(this.lblToast);
            this.Controls.Add(this.pnlHost);
            this.Controls.Add(this.pnlHeader);
            this.DoubleBuffered = true;
            this.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.MinimumSize = new System.Drawing.Size(900, 640);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Çoklu AI Karşılaştırma";
            this.pnlHeader.ResumeLayout(false);
            this.pnlHost.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private CokluAI.App.Ui.GradientHeader pnlHeader;
        private CokluAI.App.Ui.AppLogo logo;
        private CokluAI.App.Ui.PillButton btnNavSorgu;
        private CokluAI.App.Ui.PillButton btnNavGecmis;
        private CokluAI.App.Ui.PillButton btnNavGeriBildirim;
        private System.Windows.Forms.Panel pnlHost;
        private CokluAI.App.AskPage pageAsk;
        private CokluAI.App.HistoryPage pageHistory;
        private CokluAI.App.FeedbackPage pageFeedback;
        private System.Windows.Forms.Label lblToast;
        private System.Windows.Forms.Timer tmrToast;
    }
}
