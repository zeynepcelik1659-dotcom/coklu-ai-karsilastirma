namespace CokluAI.App
{
    partial class AskPage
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

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlContent = new System.Windows.Forms.Panel();
            this.lblEyebrow = new System.Windows.Forms.Label();
            this.ttlHero = new CokluAI.App.Ui.GradientTitle();
            this.lblLead = new System.Windows.Forms.Label();
            this.pnlComposer = new CokluAI.App.Ui.RoundedPanel();
            this.txtQuestion = new System.Windows.Forms.TextBox();
            this.flpExamples = new System.Windows.Forms.FlowLayoutPanel();
            this.btnExample1 = new CokluAI.App.Ui.PillButton();
            this.btnExample2 = new CokluAI.App.Ui.PillButton();
            this.btnExample3 = new CokluAI.App.Ui.PillButton();
            this.btnExample4 = new CokluAI.App.Ui.PillButton();
            this.lblCounter = new System.Windows.Forms.Label();
            this.lblActiveCount = new System.Windows.Forms.Label();
            this.btnSend = new CokluAI.App.Ui.PillButton();
            this.lblPrivacy = new System.Windows.Forms.Label();
            this.pnlProviders = new CokluAI.App.Ui.RoundedPanel();
            this.lblProvidersTitle = new System.Windows.Forms.Label();
            this.lblProvidersSummary = new System.Windows.Forms.Label();
            this.btnHealth = new CokluAI.App.Ui.PillButton();
            this.flpChips = new System.Windows.Forms.FlowLayoutPanel();
            this.lblLegend = new System.Windows.Forms.Label();
            this.pnlError = new CokluAI.App.Ui.RoundedPanel();
            this.lblError = new System.Windows.Forms.Label();
            this.pnlEcho = new CokluAI.App.Ui.RoundedPanel();
            this.lblEchoTag = new System.Windows.Forms.Label();
            this.lblEchoQuestion = new System.Windows.Forms.Label();
            this.lblEchoMeta = new System.Windows.Forms.Label();
            this.lblProgressText = new System.Windows.Forms.Label();
            this.lblProgressTime = new System.Windows.Forms.Label();
            this.prgAnswers = new CokluAI.App.Ui.SegmentedProgress();
            this.secAnswers = new CokluAI.App.Ui.SectionTitle();
            this.secComparison = new CokluAI.App.Ui.SectionTitle();
            this.ctlComparison = new CokluAI.App.Ui.ComparisonView();
            this.secSummary = new CokluAI.App.Ui.SectionTitle();
            this.ctlSummary = new CokluAI.App.Ui.SummaryView();
            this.pnlGeneral = new CokluAI.App.Ui.RoundedPanel();
            this.lblGeneralTitle = new System.Windows.Forms.Label();
            this.lblGeneralHint = new System.Windows.Forms.Label();
            this.pnlGeneralHost = new CokluAI.App.Ui.RoundedPanel();
            this.txtGeneral = new System.Windows.Forms.TextBox();
            this.btnGeneralSave = new CokluAI.App.Ui.PillButton();
            this.tmrTick = new System.Windows.Forms.Timer(this.components);
            this.pnlContent.SuspendLayout();
            this.pnlComposer.SuspendLayout();
            this.flpExamples.SuspendLayout();
            this.pnlProviders.SuspendLayout();
            this.pnlError.SuspendLayout();
            this.pnlEcho.SuspendLayout();
            this.pnlGeneral.SuspendLayout();
            this.pnlGeneralHost.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlContent
            //
            this.pnlContent.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlContent.Controls.Add(this.lblEyebrow);
            this.pnlContent.Controls.Add(this.ttlHero);
            this.pnlContent.Controls.Add(this.lblLead);
            this.pnlContent.Controls.Add(this.pnlComposer);
            this.pnlContent.Controls.Add(this.pnlProviders);
            this.pnlContent.Controls.Add(this.pnlError);
            this.pnlContent.Controls.Add(this.pnlEcho);
            this.pnlContent.Controls.Add(this.lblProgressText);
            this.pnlContent.Controls.Add(this.lblProgressTime);
            this.pnlContent.Controls.Add(this.prgAnswers);
            this.pnlContent.Controls.Add(this.secAnswers);
            this.pnlContent.Controls.Add(this.secComparison);
            this.pnlContent.Controls.Add(this.ctlComparison);
            this.pnlContent.Controls.Add(this.secSummary);
            this.pnlContent.Controls.Add(this.ctlSummary);
            this.pnlContent.Controls.Add(this.pnlGeneral);
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlContent.Location = new System.Drawing.Point(0, 0);
            this.pnlContent.Name = "pnlContent";
            this.pnlContent.Size = new System.Drawing.Size(1287, 1780);
            this.pnlContent.TabIndex = 0;
            this.pnlContent.SizeChanged += new System.EventHandler(this.pnlContent_SizeChanged);
            //
            // lblEyebrow
            //
            this.lblEyebrow.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.lblEyebrow.Font = new System.Drawing.Font("Segoe UI Semibold", 8.5F);
            this.lblEyebrow.ForeColor = System.Drawing.Color.FromArgb(34, 211, 238);
            this.lblEyebrow.Location = new System.Drawing.Point(53, 28);
            this.lblEyebrow.Name = "lblEyebrow";
            this.lblEyebrow.Size = new System.Drawing.Size(1180, 22);
            this.lblEyebrow.TabIndex = 0;
            this.lblEyebrow.Text = "YAPAY ZEKÂ KARŞILAŞTIRMA PLATFORMU";
            this.lblEyebrow.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblEyebrow.UseMnemonic = false;
            //
            // ttlHero
            //
            this.ttlHero.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.ttlHero.Font = new System.Drawing.Font("Segoe UI", 26F, System.Drawing.FontStyle.Bold);
            this.ttlHero.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.ttlHero.Location = new System.Drawing.Point(53, 58);
            this.ttlHero.Name = "ttlHero";
            this.ttlHero.Size = new System.Drawing.Size(1180, 53);
            this.ttlHero.TabIndex = 1;
            this.ttlHero.TabStop = false;
            this.ttlHero.Text = "Bir soru, birçok yapay zekâ, tek bir ortak cevap.";
            //
            // lblLead
            //
            this.lblLead.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.lblLead.Font = new System.Drawing.Font("Segoe UI", 11F);
            this.lblLead.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblLead.Location = new System.Drawing.Point(263, 119);
            this.lblLead.Name = "lblLead";
            this.lblLead.Size = new System.Drawing.Size(760, 44);
            this.lblLead.TabIndex = 2;
            this.lblLead.Text = "Sorunuz aktif bütün yapay zekâlara aynı anda gider. Her biri bağımsız cevap verir, merkezi sistem cevapları karşılaştırıp tek bir ortak cevap oluşturur.";
            this.lblLead.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.lblLead.UseMnemonic = false;
            //
            // pnlComposer
            //
            this.pnlComposer.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlComposer.Controls.Add(this.txtQuestion);
            this.pnlComposer.Controls.Add(this.flpExamples);
            this.pnlComposer.Controls.Add(this.lblCounter);
            this.pnlComposer.Controls.Add(this.lblActiveCount);
            this.pnlComposer.Controls.Add(this.btnSend);
            this.pnlComposer.Controls.Add(this.lblPrivacy);
            this.pnlComposer.GradientBorder = true;
            this.pnlComposer.Location = new System.Drawing.Point(53, 187);
            this.pnlComposer.Name = "pnlComposer";
            this.pnlComposer.Padding = new System.Windows.Forms.Padding(18);
            this.pnlComposer.Radius = 16;
            this.pnlComposer.Size = new System.Drawing.Size(1180, 249);
            this.pnlComposer.TabIndex = 3;
            //
            // txtQuestion
            //
            this.txtQuestion.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.txtQuestion.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtQuestion.Font = new System.Drawing.Font("Segoe UI", 12F);
            this.txtQuestion.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.txtQuestion.Location = new System.Drawing.Point(20, 20);
            this.txtQuestion.Multiline = true;
            this.txtQuestion.Name = "txtQuestion";
            this.txtQuestion.PlaceholderText = "Sorunuzu yazın…";
            this.txtQuestion.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtQuestion.Size = new System.Drawing.Size(1140, 92);
            this.txtQuestion.TabIndex = 0;
            this.txtQuestion.TextChanged += new System.EventHandler(this.txtQuestion_TextChanged);
            this.txtQuestion.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtQuestion_KeyDown);
            //
            // flpExamples
            //
            this.flpExamples.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.flpExamples.Controls.Add(this.btnExample1);
            this.flpExamples.Controls.Add(this.btnExample2);
            this.flpExamples.Controls.Add(this.btnExample3);
            this.flpExamples.Controls.Add(this.btnExample4);
            this.flpExamples.Location = new System.Drawing.Point(20, 124);
            this.flpExamples.Name = "flpExamples";
            this.flpExamples.Size = new System.Drawing.Size(1140, 33);
            this.flpExamples.TabIndex = 1;
            //
            // btnExample1
            //
            this.btnExample1.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnExample1.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.btnExample1.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnExample1.Location = new System.Drawing.Point(0, 0);
            this.btnExample1.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnExample1.Name = "btnExample1";
            this.btnExample1.Size = new System.Drawing.Size(241, 25);
            this.btnExample1.TabIndex = 0;
            this.btnExample1.Text = "Yapay zekâ eğitimde nasıl kullanılabilir?";
            this.btnExample1.Click += new System.EventHandler(this.btnExample_Click);
            //
            // btnExample2
            //
            this.btnExample2.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnExample2.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.btnExample2.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnExample2.Location = new System.Drawing.Point(249, 0);
            this.btnExample2.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnExample2.Name = "btnExample2";
            this.btnExample2.Size = new System.Drawing.Size(213, 25);
            this.btnExample2.TabIndex = 1;
            this.btnExample2.Text = "Bugün Düzce\'de hava kaç derece?";
            this.btnExample2.Click += new System.EventHandler(this.btnExample_Click);
            //
            // btnExample3
            //
            this.btnExample3.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnExample3.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.btnExample3.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnExample3.Location = new System.Drawing.Point(470, 0);
            this.btnExample3.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnExample3.Name = "btnExample3";
            this.btnExample3.Size = new System.Drawing.Size(244, 25);
            this.btnExample3.TabIndex = 2;
            this.btnExample3.Text = "Kuantum bilgisayar nedir? Basitçe anlat.";
            this.btnExample3.Click += new System.EventHandler(this.btnExample_Click);
            //
            // btnExample4
            //
            this.btnExample4.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnExample4.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.btnExample4.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnExample4.Location = new System.Drawing.Point(722, 0);
            this.btnExample4.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnExample4.Name = "btnExample4";
            this.btnExample4.Size = new System.Drawing.Size(320, 25);
            this.btnExample4.TabIndex = 3;
            this.btnExample4.Text = "Güneş enerjisinin avantajları ve dezavantajları nelerdir?";
            this.btnExample4.Click += new System.EventHandler(this.btnExample_Click);
            //
            // lblCounter
            //
            this.lblCounter.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblCounter.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblCounter.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblCounter.Location = new System.Drawing.Point(20, 173);
            this.lblCounter.Name = "lblCounter";
            this.lblCounter.Size = new System.Drawing.Size(110, 20);
            this.lblCounter.TabIndex = 2;
            this.lblCounter.Text = "0 / 4.000";
            this.lblCounter.UseMnemonic = false;
            //
            // lblActiveCount
            //
            this.lblActiveCount.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblActiveCount.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblActiveCount.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblActiveCount.Location = new System.Drawing.Point(138, 173);
            this.lblActiveCount.Name = "lblActiveCount";
            this.lblActiveCount.Size = new System.Drawing.Size(260, 20);
            this.lblActiveCount.TabIndex = 3;
            this.lblActiveCount.UseMnemonic = false;
            //
            // btnSend
            //
            this.btnSend.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnSend.Font = new System.Drawing.Font("Segoe UI Semibold", 10.5F);
            this.btnSend.Kind = CokluAI.App.Ui.ButtonKind.Primary;
            this.btnSend.Location = new System.Drawing.Point(1053, 165);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(107, 37);
            this.btnSend.TabIndex = 4;
            this.btnSend.Text = "Gönder";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            //
            // lblPrivacy
            //
            this.lblPrivacy.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblPrivacy.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblPrivacy.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblPrivacy.Location = new System.Drawing.Point(20, 214);
            this.lblPrivacy.Name = "lblPrivacy";
            this.lblPrivacy.Size = new System.Drawing.Size(1140, 15);
            this.lblPrivacy.TabIndex = 5;
            this.lblPrivacy.Text = "Ücretsiz servisler gönderilen soruları modellerini geliştirmek için kullanabilir. Kişisel bilgi yazmayın.  ·  Ctrl + Enter ile gönderebilirsiniz.";
            this.lblPrivacy.UseMnemonic = false;
            //
            // pnlProviders
            //
            this.pnlProviders.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlProviders.Controls.Add(this.lblProvidersTitle);
            this.pnlProviders.Controls.Add(this.lblProvidersSummary);
            this.pnlProviders.Controls.Add(this.btnHealth);
            this.pnlProviders.Controls.Add(this.flpChips);
            this.pnlProviders.Controls.Add(this.lblLegend);
            this.pnlProviders.Location = new System.Drawing.Point(53, 454);
            this.pnlProviders.Name = "pnlProviders";
            this.pnlProviders.Padding = new System.Windows.Forms.Padding(18);
            this.pnlProviders.Size = new System.Drawing.Size(1180, 327);
            this.pnlProviders.TabIndex = 4;
            //
            // lblProvidersTitle
            //
            this.lblProvidersTitle.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblProvidersTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 12.5F);
            this.lblProvidersTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblProvidersTitle.Location = new System.Drawing.Point(20, 18);
            this.lblProvidersTitle.Name = "lblProvidersTitle";
            this.lblProvidersTitle.Size = new System.Drawing.Size(1000, 26);
            this.lblProvidersTitle.TabIndex = 0;
            this.lblProvidersTitle.Text = "Yapay zekâ sistemleri";
            this.lblProvidersTitle.UseMnemonic = false;
            //
            // lblProvidersSummary
            //
            this.lblProvidersSummary.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblProvidersSummary.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblProvidersSummary.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblProvidersSummary.Location = new System.Drawing.Point(20, 46);
            this.lblProvidersSummary.Name = "lblProvidersSummary";
            this.lblProvidersSummary.Size = new System.Drawing.Size(1000, 20);
            this.lblProvidersSummary.TabIndex = 1;
            this.lblProvidersSummary.Text = "Yükleniyor…";
            this.lblProvidersSummary.UseMnemonic = false;
            //
            // btnHealth
            //
            this.btnHealth.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnHealth.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnHealth.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnHealth.Location = new System.Drawing.Point(1020, 20);
            this.btnHealth.Name = "btnHealth";
            this.btnHealth.Size = new System.Drawing.Size(140, 27);
            this.btnHealth.TabIndex = 2;
            this.btnHealth.Text = "Bağlantıları test et";
            this.btnHealth.Click += new System.EventHandler(this.btnHealth_Click);
            //
            // flpChips
            //
            this.flpChips.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.flpChips.Location = new System.Drawing.Point(20, 78);
            this.flpChips.Name = "flpChips";
            this.flpChips.Size = new System.Drawing.Size(1140, 210);
            this.flpChips.TabIndex = 3;
            //
            // lblLegend
            //
            this.lblLegend.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblLegend.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            this.lblLegend.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblLegend.Location = new System.Drawing.Point(20, 292);
            this.lblLegend.Name = "lblLegend";
            this.lblLegend.Size = new System.Drawing.Size(1140, 15);
            this.lblLegend.TabIndex = 4;
            this.lblLegend.Text = "●  Yeşil: bağlı    ●  Sarı: uyarı    ●  Kırmızı: hata    ●  Gri: anahtar yok    —   Bir sisteme tıklayarak bu sorguya ekleyin veya çıkarın. Ücretli sistemlerde tıklayınca satın alma ve anahtar penceresi açılır.";
            this.lblLegend.UseMnemonic = false;
            //
            // pnlError
            //
            this.pnlError.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlError.BorderColor = System.Drawing.Color.FromArgb(248, 113, 113);
            this.pnlError.Controls.Add(this.lblError);
            this.pnlError.Location = new System.Drawing.Point(53, 799);
            this.pnlError.Name = "pnlError";
            this.pnlError.Padding = new System.Windows.Forms.Padding(18);
            this.pnlError.Size = new System.Drawing.Size(1180, 47);
            this.pnlError.TabIndex = 5;
            this.pnlError.Visible = false;
            //
            // lblError
            //
            this.lblError.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblError.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.lblError.ForeColor = System.Drawing.Color.FromArgb(248, 113, 113);
            this.lblError.Location = new System.Drawing.Point(20, 14);
            this.lblError.Name = "lblError";
            this.lblError.Size = new System.Drawing.Size(1140, 19);
            this.lblError.TabIndex = 0;
            this.lblError.Text = "Hata mesajı burada görünür.";
            this.lblError.UseMnemonic = false;
            //
            // pnlEcho
            //
            this.pnlEcho.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlEcho.Controls.Add(this.lblEchoTag);
            this.pnlEcho.Controls.Add(this.lblEchoQuestion);
            this.pnlEcho.Controls.Add(this.lblEchoMeta);
            this.pnlEcho.Location = new System.Drawing.Point(53, 864);
            this.pnlEcho.Name = "pnlEcho";
            this.pnlEcho.Padding = new System.Windows.Forms.Padding(18);
            this.pnlEcho.Size = new System.Drawing.Size(1180, 105);
            this.pnlEcho.TabIndex = 6;
            this.pnlEcho.Visible = false;
            //
            // lblEchoTag
            //
            this.lblEchoTag.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblEchoTag.Font = new System.Drawing.Font("Segoe UI Semibold", 8.5F);
            this.lblEchoTag.ForeColor = System.Drawing.Color.FromArgb(34, 211, 238);
            this.lblEchoTag.Location = new System.Drawing.Point(20, 20);
            this.lblEchoTag.Name = "lblEchoTag";
            this.lblEchoTag.Size = new System.Drawing.Size(1140, 18);
            this.lblEchoTag.TabIndex = 0;
            this.lblEchoTag.Text = "SORU";
            this.lblEchoTag.UseMnemonic = false;
            //
            // lblEchoQuestion
            //
            this.lblEchoQuestion.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblEchoQuestion.Font = new System.Drawing.Font("Segoe UI Semibold", 12F);
            this.lblEchoQuestion.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblEchoQuestion.Location = new System.Drawing.Point(20, 42);
            this.lblEchoQuestion.Name = "lblEchoQuestion";
            this.lblEchoQuestion.Size = new System.Drawing.Size(1140, 21);
            this.lblEchoQuestion.TabIndex = 1;
            this.lblEchoQuestion.Text = "Sorulan soru burada görünür.";
            this.lblEchoQuestion.UseMnemonic = false;
            //
            // lblEchoMeta
            //
            this.lblEchoMeta.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblEchoMeta.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblEchoMeta.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblEchoMeta.Location = new System.Drawing.Point(20, 69);
            this.lblEchoMeta.Name = "lblEchoMeta";
            this.lblEchoMeta.Size = new System.Drawing.Size(1140, 20);
            this.lblEchoMeta.TabIndex = 2;
            this.lblEchoMeta.Text = "Az önce soruldu  ·  6 yapay zekâya gönderildi";
            this.lblEchoMeta.UseMnemonic = false;
            //
            // lblProgressText
            //
            this.lblProgressText.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.lblProgressText.Font = new System.Drawing.Font("Segoe UI Semibold", 10F);
            this.lblProgressText.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblProgressText.Location = new System.Drawing.Point(53, 987);
            this.lblProgressText.Name = "lblProgressText";
            this.lblProgressText.Size = new System.Drawing.Size(1080, 22);
            this.lblProgressText.TabIndex = 7;
            this.lblProgressText.Text = "0 / 6 yapay zekâ cevap verdi";
            this.lblProgressText.UseMnemonic = false;
            this.lblProgressText.Visible = false;
            //
            // lblProgressTime
            //
            this.lblProgressTime.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.lblProgressTime.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblProgressTime.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblProgressTime.Location = new System.Drawing.Point(1133, 987);
            this.lblProgressTime.Name = "lblProgressTime";
            this.lblProgressTime.Size = new System.Drawing.Size(100, 22);
            this.lblProgressTime.TabIndex = 8;
            this.lblProgressTime.Text = "0,0 sn";
            this.lblProgressTime.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblProgressTime.UseMnemonic = false;
            this.lblProgressTime.Visible = false;
            //
            // prgAnswers
            //
            this.prgAnswers.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.prgAnswers.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.prgAnswers.Location = new System.Drawing.Point(53, 1015);
            this.prgAnswers.Name = "prgAnswers";
            this.prgAnswers.Size = new System.Drawing.Size(1180, 10);
            this.prgAnswers.TabIndex = 9;
            this.prgAnswers.TabStop = false;
            this.prgAnswers.Visible = false;
            //
            // secAnswers
            //
            this.secAnswers.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.secAnswers.Font = new System.Drawing.Font("Segoe UI Semibold", 15F);
            this.secAnswers.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.secAnswers.Location = new System.Drawing.Point(53, 1051);
            this.secAnswers.Name = "secAnswers";
            this.secAnswers.Size = new System.Drawing.Size(1180, 40);
            this.secAnswers.TabIndex = 10;
            this.secAnswers.TabStop = false;
            this.secAnswers.Text = "Yapay zekâ cevapları";
            this.secAnswers.Visible = false;
            //
            // secComparison
            //
            this.secComparison.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.secComparison.Font = new System.Drawing.Font("Segoe UI Semibold", 15F);
            this.secComparison.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.secComparison.Location = new System.Drawing.Point(53, 1113);
            this.secComparison.Name = "secComparison";
            this.secComparison.Number = "2";
            this.secComparison.Size = new System.Drawing.Size(1180, 40);
            this.secComparison.TabIndex = 11;
            this.secComparison.TabStop = false;
            this.secComparison.Text = "Karşılaştırma";
            this.secComparison.Visible = false;
            //
            // ctlComparison
            //
            this.ctlComparison.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.ctlComparison.Location = new System.Drawing.Point(53, 1165);
            this.ctlComparison.Name = "ctlComparison";
            this.ctlComparison.Size = new System.Drawing.Size(1180, 120);
            this.ctlComparison.TabIndex = 12;
            this.ctlComparison.Visible = false;
            this.ctlComparison.HeightChanged += new System.EventHandler(this.ctlResults_HeightChanged);
            //
            // secSummary
            //
            this.secSummary.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.secSummary.Font = new System.Drawing.Font("Segoe UI Semibold", 15F);
            this.secSummary.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.secSummary.Location = new System.Drawing.Point(53, 1311);
            this.secSummary.Name = "secSummary";
            this.secSummary.Number = "3";
            this.secSummary.Size = new System.Drawing.Size(1180, 40);
            this.secSummary.TabIndex = 13;
            this.secSummary.TabStop = false;
            this.secSummary.Text = "Ortak cevap";
            this.secSummary.Visible = false;
            //
            // ctlSummary
            //
            this.ctlSummary.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.ctlSummary.Location = new System.Drawing.Point(53, 1363);
            this.ctlSummary.Name = "ctlSummary";
            this.ctlSummary.Size = new System.Drawing.Size(1180, 120);
            this.ctlSummary.TabIndex = 14;
            this.ctlSummary.Visible = false;
            this.ctlSummary.HeightChanged += new System.EventHandler(this.ctlResults_HeightChanged);
            //
            // pnlGeneral
            //
            this.pnlGeneral.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlGeneral.Controls.Add(this.lblGeneralTitle);
            this.pnlGeneral.Controls.Add(this.lblGeneralHint);
            this.pnlGeneral.Controls.Add(this.pnlGeneralHost);
            this.pnlGeneral.Controls.Add(this.btnGeneralSave);
            this.pnlGeneral.Location = new System.Drawing.Point(53, 1509);
            this.pnlGeneral.Name = "pnlGeneral";
            this.pnlGeneral.Padding = new System.Windows.Forms.Padding(18);
            this.pnlGeneral.Size = new System.Drawing.Size(1180, 213);
            this.pnlGeneral.TabIndex = 15;
            this.pnlGeneral.Visible = false;
            //
            // lblGeneralTitle
            //
            this.lblGeneralTitle.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblGeneralTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 12F);
            this.lblGeneralTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblGeneralTitle.Location = new System.Drawing.Point(20, 20);
            this.lblGeneralTitle.Name = "lblGeneralTitle";
            this.lblGeneralTitle.Size = new System.Drawing.Size(1140, 26);
            this.lblGeneralTitle.TabIndex = 0;
            this.lblGeneralTitle.Text = "Genel değerlendirme";
            this.lblGeneralTitle.UseMnemonic = false;
            //
            // lblGeneralHint
            //
            this.lblGeneralHint.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblGeneralHint.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblGeneralHint.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblGeneralHint.Location = new System.Drawing.Point(20, 48);
            this.lblGeneralHint.Name = "lblGeneralHint";
            this.lblGeneralHint.Size = new System.Drawing.Size(1140, 20);
            this.lblGeneralHint.TabIndex = 1;
            this.lblGeneralHint.Text = "Bu sorgunun sonuçları hakkında genel görüşünüzü yazın.";
            this.lblGeneralHint.UseMnemonic = false;
            //
            // pnlGeneralHost
            //
            this.pnlGeneralHost.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.pnlGeneralHost.Controls.Add(this.txtGeneral);
            this.pnlGeneralHost.Fill = System.Drawing.Color.FromArgb(30, 35, 48);
            this.pnlGeneralHost.Location = new System.Drawing.Point(20, 76);
            this.pnlGeneralHost.Name = "pnlGeneralHost";
            this.pnlGeneralHost.Padding = new System.Windows.Forms.Padding(18);
            this.pnlGeneralHost.Radius = 10;
            this.pnlGeneralHost.Size = new System.Drawing.Size(1140, 80);
            this.pnlGeneralHost.TabIndex = 2;
            //
            // txtGeneral
            //
            this.txtGeneral.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            this.txtGeneral.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtGeneral.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtGeneral.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.txtGeneral.Location = new System.Drawing.Point(12, 10);
            this.txtGeneral.MaxLength = 2000;
            this.txtGeneral.Multiline = true;
            this.txtGeneral.Name = "txtGeneral";
            this.txtGeneral.PlaceholderText = "Görüşünüz…";
            this.txtGeneral.Size = new System.Drawing.Size(1116, 60);
            this.txtGeneral.TabIndex = 0;
            //
            // btnGeneralSave
            //
            this.btnGeneralSave.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.btnGeneralSave.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnGeneralSave.Location = new System.Drawing.Point(1084, 166);
            this.btnGeneralSave.Name = "btnGeneralSave";
            this.btnGeneralSave.Size = new System.Drawing.Size(76, 27);
            this.btnGeneralSave.TabIndex = 3;
            this.btnGeneralSave.Text = "Kaydet";
            this.btnGeneralSave.Click += new System.EventHandler(this.btnGeneralSave_Click);
            //
            // tmrTick
            //
            this.tmrTick.Interval = 60;
            this.tmrTick.Tick += new System.EventHandler(this.tmrTick_Tick);
            //
            // AskPage
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.Controls.Add(this.pnlContent);
            this.DoubleBuffered = true;
            this.Name = "AskPage";
            this.Size = new System.Drawing.Size(1304, 789);
            this.pnlContent.ResumeLayout(false);
            this.pnlComposer.ResumeLayout(false);
            this.pnlComposer.PerformLayout();
            this.flpExamples.ResumeLayout(false);
            this.pnlProviders.ResumeLayout(false);
            this.pnlError.ResumeLayout(false);
            this.pnlEcho.ResumeLayout(false);
            this.pnlGeneral.ResumeLayout(false);
            this.pnlGeneralHost.ResumeLayout(false);
            this.pnlGeneralHost.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlContent;
        private System.Windows.Forms.Label lblEyebrow;
        private CokluAI.App.Ui.GradientTitle ttlHero;
        private System.Windows.Forms.Label lblLead;
        private CokluAI.App.Ui.RoundedPanel pnlComposer;
        private System.Windows.Forms.TextBox txtQuestion;
        private System.Windows.Forms.FlowLayoutPanel flpExamples;
        private CokluAI.App.Ui.PillButton btnExample1;
        private CokluAI.App.Ui.PillButton btnExample2;
        private CokluAI.App.Ui.PillButton btnExample3;
        private CokluAI.App.Ui.PillButton btnExample4;
        private System.Windows.Forms.Label lblCounter;
        private System.Windows.Forms.Label lblActiveCount;
        private CokluAI.App.Ui.PillButton btnSend;
        private System.Windows.Forms.Label lblPrivacy;
        private CokluAI.App.Ui.RoundedPanel pnlProviders;
        private System.Windows.Forms.Label lblProvidersTitle;
        private System.Windows.Forms.Label lblProvidersSummary;
        private CokluAI.App.Ui.PillButton btnHealth;
        private System.Windows.Forms.FlowLayoutPanel flpChips;
        private System.Windows.Forms.Label lblLegend;
        private CokluAI.App.Ui.RoundedPanel pnlError;
        private System.Windows.Forms.Label lblError;
        private CokluAI.App.Ui.RoundedPanel pnlEcho;
        private System.Windows.Forms.Label lblEchoTag;
        private System.Windows.Forms.Label lblEchoQuestion;
        private System.Windows.Forms.Label lblEchoMeta;
        private System.Windows.Forms.Label lblProgressText;
        private System.Windows.Forms.Label lblProgressTime;
        private CokluAI.App.Ui.SegmentedProgress prgAnswers;
        private CokluAI.App.Ui.SectionTitle secAnswers;
        private CokluAI.App.Ui.SectionTitle secComparison;
        private CokluAI.App.Ui.ComparisonView ctlComparison;
        private CokluAI.App.Ui.SectionTitle secSummary;
        private CokluAI.App.Ui.SummaryView ctlSummary;
        private CokluAI.App.Ui.RoundedPanel pnlGeneral;
        private System.Windows.Forms.Label lblGeneralTitle;
        private System.Windows.Forms.Label lblGeneralHint;
        private CokluAI.App.Ui.RoundedPanel pnlGeneralHost;
        private System.Windows.Forms.TextBox txtGeneral;
        private CokluAI.App.Ui.PillButton btnGeneralSave;
        private System.Windows.Forms.Timer tmrTick;
    }
}
