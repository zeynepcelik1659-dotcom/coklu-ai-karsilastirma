namespace CokluAI.App
{
    partial class KeyDialog
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.avatar = new CokluAI.App.Ui.Avatar();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblSteps = new System.Windows.Forms.Label();
            this.flpLinks = new System.Windows.Forms.FlowLayoutPanel();
            this.btnBuy = new CokluAI.App.Ui.PillButton();
            this.btnKeyPage = new CokluAI.App.Ui.PillButton();
            this.lblField1 = new System.Windows.Forms.Label();
            this.pnlField1 = new CokluAI.App.Ui.RoundedPanel();
            this.txtField1 = new System.Windows.Forms.TextBox();
            this.lblField2 = new System.Windows.Forms.Label();
            this.pnlField2 = new CokluAI.App.Ui.RoundedPanel();
            this.txtField2 = new System.Windows.Forms.TextBox();
            this.lblSecurity = new System.Windows.Forms.Label();
            this.lblResult = new System.Windows.Forms.Label();
            this.btnSave = new CokluAI.App.Ui.PillButton();
            this.btnClose = new CokluAI.App.Ui.PillButton();
            this.flpLinks.SuspendLayout();
            this.pnlField1.SuspendLayout();
            this.pnlField2.SuspendLayout();
            this.SuspendLayout();
            //
            // avatar
            //
            this.avatar.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.avatar.Color = System.Drawing.Color.FromArgb(139, 92, 246);
            this.avatar.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.avatar.Letter = "C";
            this.avatar.Location = new System.Drawing.Point(24, 24);
            this.avatar.Name = "avatar";
            this.avatar.Size = new System.Drawing.Size(44, 44);
            this.avatar.TabIndex = 0;
            this.avatar.TabStop = false;
            //
            // lblTitle
            //
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 13F);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblTitle.Location = new System.Drawing.Point(82, 24);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(454, 26);
            this.lblTitle.TabIndex = 1;
            this.lblTitle.Text = "ChatGPT ücretli bir servistir";
            this.lblTitle.UseMnemonic = false;
            //
            // lblSubtitle
            //
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblSubtitle.Location = new System.Drawing.Point(82, 50);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(454, 20);
            this.lblSubtitle.TabIndex = 2;
            this.lblSubtitle.Text = "OpenAI · gpt-5.4-nano";
            this.lblSubtitle.UseMnemonic = false;
            //
            // lblSteps
            //
            this.lblSteps.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblSteps.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblSteps.Location = new System.Drawing.Point(24, 86);
            this.lblSteps.Name = "lblSteps";
            this.lblSteps.Size = new System.Drawing.Size(512, 95);
            this.lblSteps.TabIndex = 3;
            this.lblSteps.Text = "Cevap alabilmek için:\r\n1.  Satın alma sayfasından kredi yükleyin. OpenAI\'de en az 5 $ ön ödemeli kredi yüklemek gerekir.\r\n2.  Anahtar sayfasından bir API anahtarı oluşturun.\r\n3.  Anahtarı aşağıya yapıştırıp \"Kaydet ve test et\" düğmesine basın.";
            this.lblSteps.UseMnemonic = false;
            //
            // flpLinks
            //
            this.flpLinks.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.flpLinks.Controls.Add(this.btnBuy);
            this.flpLinks.Controls.Add(this.btnKeyPage);
            this.flpLinks.Location = new System.Drawing.Point(24, 195);
            this.flpLinks.Name = "flpLinks";
            this.flpLinks.Size = new System.Drawing.Size(512, 44);
            this.flpLinks.TabIndex = 4;
            this.flpLinks.WrapContents = false;
            //
            // btnBuy
            //
            this.btnBuy.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnBuy.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F);
            this.btnBuy.Kind = CokluAI.App.Ui.ButtonKind.Primary;
            this.btnBuy.Location = new System.Drawing.Point(0, 0);
            this.btnBuy.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.btnBuy.Name = "btnBuy";
            this.btnBuy.Size = new System.Drawing.Size(203, 37);
            this.btnBuy.TabIndex = 0;
            this.btnBuy.Text = "Satın alma sayfasını aç";
            this.btnBuy.Click += new System.EventHandler(this.btnBuy_Click);
            //
            // btnKeyPage
            //
            this.btnKeyPage.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnKeyPage.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnKeyPage.Location = new System.Drawing.Point(213, 4);
            this.btnKeyPage.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.btnKeyPage.Name = "btnKeyPage";
            this.btnKeyPage.Size = new System.Drawing.Size(151, 27);
            this.btnKeyPage.TabIndex = 1;
            this.btnKeyPage.Text = "Anahtar sayfasını aç";
            this.btnKeyPage.Click += new System.EventHandler(this.btnKeyPage_Click);
            //
            // lblField1
            //
            this.lblField1.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F);
            this.lblField1.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblField1.Location = new System.Drawing.Point(24, 249);
            this.lblField1.Name = "lblField1";
            this.lblField1.Size = new System.Drawing.Size(512, 22);
            this.lblField1.TabIndex = 5;
            this.lblField1.Text = "API anahtarı";
            this.lblField1.UseMnemonic = false;
            //
            // pnlField1
            //
            this.pnlField1.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlField1.Controls.Add(this.txtField1);
            this.pnlField1.Fill = System.Drawing.Color.FromArgb(30, 35, 48);
            this.pnlField1.Location = new System.Drawing.Point(24, 273);
            this.pnlField1.Name = "pnlField1";
            this.pnlField1.Padding = new System.Windows.Forms.Padding(18);
            this.pnlField1.Radius = 10;
            this.pnlField1.Size = new System.Drawing.Size(512, 42);
            this.pnlField1.TabIndex = 6;
            //
            // txtField1
            //
            this.txtField1.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            this.txtField1.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtField1.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtField1.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.txtField1.Location = new System.Drawing.Point(12, 11);
            this.txtField1.Name = "txtField1";
            this.txtField1.PlaceholderText = "Buraya yapıştırın";
            this.txtField1.Size = new System.Drawing.Size(488, 19);
            this.txtField1.TabIndex = 0;
            this.txtField1.UseSystemPasswordChar = true;
            //
            // lblField2
            //
            this.lblField2.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F);
            this.lblField2.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblField2.Location = new System.Drawing.Point(24, 325);
            this.lblField2.Name = "lblField2";
            this.lblField2.Size = new System.Drawing.Size(512, 22);
            this.lblField2.TabIndex = 7;
            this.lblField2.Text = "İkinci alan (yalnızca gereken sistemlerde görünür)";
            this.lblField2.UseMnemonic = false;
            //
            // pnlField2
            //
            this.pnlField2.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlField2.Controls.Add(this.txtField2);
            this.pnlField2.Fill = System.Drawing.Color.FromArgb(30, 35, 48);
            this.pnlField2.Location = new System.Drawing.Point(24, 349);
            this.pnlField2.Name = "pnlField2";
            this.pnlField2.Padding = new System.Windows.Forms.Padding(18);
            this.pnlField2.Radius = 10;
            this.pnlField2.Size = new System.Drawing.Size(512, 42);
            this.pnlField2.TabIndex = 8;
            //
            // txtField2
            //
            this.txtField2.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            this.txtField2.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtField2.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.txtField2.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.txtField2.Location = new System.Drawing.Point(12, 11);
            this.txtField2.Name = "txtField2";
            this.txtField2.PlaceholderText = "Buraya yapıştırın";
            this.txtField2.Size = new System.Drawing.Size(488, 19);
            this.txtField2.TabIndex = 0;
            //
            // lblSecurity
            //
            this.lblSecurity.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblSecurity.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblSecurity.Location = new System.Drawing.Point(24, 401);
            this.lblSecurity.Name = "lblSecurity";
            this.lblSecurity.Size = new System.Drawing.Size(512, 30);
            this.lblSecurity.TabIndex = 9;
            this.lblSecurity.Text = "Güvenlik: Ödeme yalnızca servisin kendi sitesinde yapılır; bu uygulama kart bilgisi almaz. Anahtar yalnızca bu bilgisayardaki .env dosyasına yazılır, ekranda ve log dosyasında görünmez.";
            this.lblSecurity.UseMnemonic = false;
            //
            // lblResult
            //
            this.lblResult.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.lblResult.Location = new System.Drawing.Point(24, 443);
            this.lblResult.Name = "lblResult";
            this.lblResult.Size = new System.Drawing.Size(512, 40);
            this.lblResult.TabIndex = 10;
            this.lblResult.UseMnemonic = false;
            //
            // btnSave
            //
            this.btnSave.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnSave.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnSave.Location = new System.Drawing.Point(323, 489);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(133, 27);
            this.btnSave.TabIndex = 11;
            this.btnSave.Text = "Kaydet ve test et";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            //
            // btnClose
            //
            this.btnClose.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnClose.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnClose.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnClose.Location = new System.Drawing.Point(466, 489);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(70, 27);
            this.btnClose.TabIndex = 12;
            this.btnClose.Text = "Kapat";
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            //
            // KeyDialog
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.ClientSize = new System.Drawing.Size(560, 540);
            this.Controls.Add(this.avatar);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.lblSubtitle);
            this.Controls.Add(this.lblSteps);
            this.Controls.Add(this.flpLinks);
            this.Controls.Add(this.lblField1);
            this.Controls.Add(this.pnlField1);
            this.Controls.Add(this.lblField2);
            this.Controls.Add(this.pnlField2);
            this.Controls.Add(this.lblSecurity);
            this.Controls.Add(this.lblResult);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.btnClose);
            this.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "KeyDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Satın alma ve API anahtarı";
            this.flpLinks.ResumeLayout(false);
            this.pnlField1.ResumeLayout(false);
            this.pnlField1.PerformLayout();
            this.pnlField2.ResumeLayout(false);
            this.pnlField2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private CokluAI.App.Ui.Avatar avatar;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblSteps;
        private System.Windows.Forms.FlowLayoutPanel flpLinks;
        private CokluAI.App.Ui.PillButton btnBuy;
        private CokluAI.App.Ui.PillButton btnKeyPage;
        private System.Windows.Forms.Label lblField1;
        private CokluAI.App.Ui.RoundedPanel pnlField1;
        private System.Windows.Forms.TextBox txtField1;
        private System.Windows.Forms.Label lblField2;
        private CokluAI.App.Ui.RoundedPanel pnlField2;
        private System.Windows.Forms.TextBox txtField2;
        private System.Windows.Forms.Label lblSecurity;
        private System.Windows.Forms.Label lblResult;
        private CokluAI.App.Ui.PillButton btnSave;
        private CokluAI.App.Ui.PillButton btnClose;
    }
}
