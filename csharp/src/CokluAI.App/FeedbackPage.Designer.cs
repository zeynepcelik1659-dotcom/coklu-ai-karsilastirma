namespace CokluAI.App
{
    partial class FeedbackPage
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblLead = new System.Windows.Forms.Label();
            this.kpiQueries = new CokluAI.App.Ui.KpiTile();
            this.kpiSuccess = new CokluAI.App.Ui.KpiTile();
            this.kpiRating = new CokluAI.App.Ui.KpiTile();
            this.kpiFeedback = new CokluAI.App.Ui.KpiTile();
            this.pnlStats = new CokluAI.App.Ui.RoundedPanel();
            this.lblStatsTitle = new System.Windows.Forms.Label();
            this.dgvStats = new System.Windows.Forms.DataGridView();
            this.colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAvg = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLikes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDislikes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colWrong = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMissing = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlList = new CokluAI.App.Ui.RoundedPanel();
            this.lblListTitle = new System.Windows.Forms.Label();
            this.dgvList = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTarget = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEval = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComment = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colQuestion = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlStats.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvStats)).BeginInit();
            this.pnlList.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvList)).BeginInit();
            this.SuspendLayout();
            // 
            // lblTitle
            // 
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 22F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblTitle.Location = new System.Drawing.Point(62, 28);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(1180, 44);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Geri bildirimler ve değerlendirme";
            // 
            // lblLead
            // 
            this.lblLead.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.lblLead.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblLead.Location = new System.Drawing.Point(62, 74);
            this.lblLead.Name = "lblLead";
            this.lblLead.Size = new System.Drawing.Size(1180, 24);
            this.lblLead.TabIndex = 1;
            this.lblLead.Text = "Yapay zekâ sistemlerinin başarı oranları ve kullanıcı değerlendirmeleri.";
            // 
            // kpiQueries
            // 
            this.kpiQueries.Accent = System.Drawing.Color.FromArgb(34, 211, 238);
            this.kpiQueries.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.kpiQueries.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.kpiQueries.Label = "Toplam sorgu";
            this.kpiQueries.Location = new System.Drawing.Point(62, 114);
            this.kpiQueries.Name = "kpiQueries";
            this.kpiQueries.Size = new System.Drawing.Size(283, 92);
            this.kpiQueries.TabIndex = 2;
            this.kpiQueries.TabStop = false;
            this.kpiQueries.Value = "—";
            // 
            // kpiSuccess
            // 
            this.kpiSuccess.Accent = System.Drawing.Color.FromArgb(52, 211, 153);
            this.kpiSuccess.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.kpiSuccess.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.kpiSuccess.Label = "Genel cevap başarı oranı";
            this.kpiSuccess.Location = new System.Drawing.Point(361, 114);
            this.kpiSuccess.Name = "kpiSuccess";
            this.kpiSuccess.Size = new System.Drawing.Size(283, 92);
            this.kpiSuccess.TabIndex = 3;
            this.kpiSuccess.TabStop = false;
            this.kpiSuccess.Value = "—";
            // 
            // kpiRating
            // 
            this.kpiRating.Accent = System.Drawing.Color.FromArgb(251, 191, 36);
            this.kpiRating.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.kpiRating.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.kpiRating.Label = "Ortak cevap puanı";
            this.kpiRating.Location = new System.Drawing.Point(660, 114);
            this.kpiRating.Name = "kpiRating";
            this.kpiRating.Size = new System.Drawing.Size(283, 92);
            this.kpiRating.TabIndex = 4;
            this.kpiRating.TabStop = false;
            this.kpiRating.Value = "—";
            // 
            // kpiFeedback
            // 
            this.kpiFeedback.Accent = System.Drawing.Color.FromArgb(139, 92, 246);
            this.kpiFeedback.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.kpiFeedback.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.kpiFeedback.Label = "Toplam geri bildirim";
            this.kpiFeedback.Location = new System.Drawing.Point(959, 114);
            this.kpiFeedback.Name = "kpiFeedback";
            this.kpiFeedback.Size = new System.Drawing.Size(283, 92);
            this.kpiFeedback.TabIndex = 5;
            this.kpiFeedback.TabStop = false;
            this.kpiFeedback.Value = "—";
            // 
            // pnlStats
            // 
            this.pnlStats.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlStats.Controls.Add(this.lblStatsTitle);
            this.pnlStats.Controls.Add(this.dgvStats);
            this.pnlStats.Location = new System.Drawing.Point(62, 222);
            this.pnlStats.Name = "pnlStats";
            this.pnlStats.Padding = new System.Windows.Forms.Padding(18);
            this.pnlStats.Size = new System.Drawing.Size(1180, 156);
            this.pnlStats.TabIndex = 6;
            // 
            // lblStatsTitle
            // 
            this.lblStatsTitle.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblStatsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 12F);
            this.lblStatsTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblStatsTitle.Location = new System.Drawing.Point(18, 16);
            this.lblStatsTitle.Name = "lblStatsTitle";
            this.lblStatsTitle.Size = new System.Drawing.Size(1144, 26);
            this.lblStatsTitle.TabIndex = 0;
            this.lblStatsTitle.Text = "Sistemlerin değerlendirme sonuçları";
            // 
            // dgvStats
            // 
            this.dgvStats.AllowUserToAddRows = false;
            this.dgvStats.AllowUserToDeleteRows = false;
            this.dgvStats.AllowUserToResizeRows = false;
            this.dgvStats.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvStats.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
            this.dgvStats.BackgroundColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.dgvStats.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvStats.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvStats.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            dataGridViewCellStyle1.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            dataGridViewCellStyle1.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.dgvStats.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dgvStats.ColumnHeadersHeight = 40;
            this.dgvStats.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvStats.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colName,
            this.colRate,
            this.colAvg,
            this.colLikes,
            this.colDislikes,
            this.colWrong,
            this.colMissing});
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle2.Padding = new System.Windows.Forms.Padding(8);
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(51, 42, 87);
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgvStats.DefaultCellStyle = dataGridViewCellStyle2;
            this.dgvStats.EnableHeadersVisualStyles = false;
            this.dgvStats.GridColor = System.Drawing.Color.FromArgb(43, 49, 66);
            this.dgvStats.Location = new System.Drawing.Point(18, 50);
            this.dgvStats.MultiSelect = false;
            this.dgvStats.Name = "dgvStats";
            this.dgvStats.ReadOnly = true;
            this.dgvStats.RowHeadersVisible = false;
            this.dgvStats.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvStats.Size = new System.Drawing.Size(1144, 88);
            this.dgvStats.TabIndex = 1;
            this.dgvStats.CellPainting += new System.Windows.Forms.DataGridViewCellPaintingEventHandler(this.dgvStats_CellPainting);
            // 
            // colName
            // 
            this.colName.FillWeight = 22F;
            this.colName.HeaderText = "Sistem";
            this.colName.Name = "colName";
            this.colName.ReadOnly = true;
            // 
            // colRate
            // 
            this.colRate.FillWeight = 30F;
            this.colRate.HeaderText = "Başarı oranı";
            this.colRate.Name = "colRate";
            this.colRate.ReadOnly = true;
            // 
            // colAvg
            // 
            this.colAvg.FillWeight = 12F;
            this.colAvg.HeaderText = "Ort. süre";
            this.colAvg.Name = "colAvg";
            this.colAvg.ReadOnly = true;
            // 
            // colLikes
            // 
            this.colLikes.FillWeight = 9F;
            this.colLikes.HeaderText = "Beğeni";
            this.colLikes.Name = "colLikes";
            this.colLikes.ReadOnly = true;
            // 
            // colDislikes
            // 
            this.colDislikes.FillWeight = 11F;
            this.colDislikes.HeaderText = "Beğenmeme";
            this.colDislikes.Name = "colDislikes";
            this.colDislikes.ReadOnly = true;
            // 
            // colWrong
            // 
            this.colWrong.FillWeight = 8F;
            this.colWrong.HeaderText = "Hatalı";
            this.colWrong.Name = "colWrong";
            this.colWrong.ReadOnly = true;
            // 
            // colMissing
            // 
            this.colMissing.FillWeight = 8F;
            this.colMissing.HeaderText = "Eksik";
            this.colMissing.Name = "colMissing";
            this.colMissing.ReadOnly = true;
            // 
            // pnlList
            // 
            this.pnlList.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlList.Controls.Add(this.lblListTitle);
            this.pnlList.Controls.Add(this.dgvList);
            this.pnlList.Location = new System.Drawing.Point(62, 394);
            this.pnlList.Name = "pnlList";
            this.pnlList.Padding = new System.Windows.Forms.Padding(18);
            this.pnlList.Size = new System.Drawing.Size(1180, 363);
            this.pnlList.TabIndex = 7;
            // 
            // lblListTitle
            // 
            this.lblListTitle.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.lblListTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 12F);
            this.lblListTitle.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            this.lblListTitle.Location = new System.Drawing.Point(18, 16);
            this.lblListTitle.Name = "lblListTitle";
            this.lblListTitle.Size = new System.Drawing.Size(1144, 26);
            this.lblListTitle.TabIndex = 0;
            this.lblListTitle.Text = "Son geri bildirimler";
            // 
            // dgvList
            // 
            this.dgvList.AllowUserToAddRows = false;
            this.dgvList.AllowUserToDeleteRows = false;
            this.dgvList.AllowUserToResizeRows = false;
            this.dgvList.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvList.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
            this.dgvList.BackgroundColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.dgvList.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvList.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvList.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle3.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            dataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            dataGridViewCellStyle3.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.dgvList.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle3;
            this.dgvList.ColumnHeadersHeight = 40;
            this.dgvList.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvList.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colDate,
            this.colTarget,
            this.colEval,
            this.colComment,
            this.colQuestion});
            dataGridViewCellStyle4.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            dataGridViewCellStyle4.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            dataGridViewCellStyle4.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle4.Padding = new System.Windows.Forms.Padding(8);
            dataGridViewCellStyle4.SelectionBackColor = System.Drawing.Color.FromArgb(51, 42, 87);
            dataGridViewCellStyle4.SelectionForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle4.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgvList.DefaultCellStyle = dataGridViewCellStyle4;
            this.dgvList.EnableHeadersVisualStyles = false;
            this.dgvList.GridColor = System.Drawing.Color.FromArgb(43, 49, 66);
            this.dgvList.Location = new System.Drawing.Point(18, 50);
            this.dgvList.MultiSelect = false;
            this.dgvList.Name = "dgvList";
            this.dgvList.ReadOnly = true;
            this.dgvList.RowHeadersVisible = false;
            this.dgvList.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvList.Size = new System.Drawing.Size(1144, 295);
            this.dgvList.TabIndex = 1;
            // 
            // colDate
            // 
            this.colDate.FillWeight = 16F;
            this.colDate.HeaderText = "Tarih";
            this.colDate.Name = "colDate";
            this.colDate.ReadOnly = true;
            // 
            // colTarget
            // 
            this.colTarget.FillWeight = 16F;
            this.colTarget.HeaderText = "Hedef";
            this.colTarget.Name = "colTarget";
            this.colTarget.ReadOnly = true;
            // 
            // colEval
            // 
            this.colEval.FillWeight = 16F;
            this.colEval.HeaderText = "Değerlendirme";
            this.colEval.Name = "colEval";
            this.colEval.ReadOnly = true;
            // 
            // colComment
            // 
            this.colComment.FillWeight = 28F;
            this.colComment.HeaderText = "Yorum";
            this.colComment.Name = "colComment";
            this.colComment.ReadOnly = true;
            // 
            // colQuestion
            // 
            this.colQuestion.FillWeight = 24F;
            this.colQuestion.HeaderText = "Soru";
            this.colQuestion.Name = "colQuestion";
            this.colQuestion.ReadOnly = true;
            // 
            // FeedbackPage
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.lblLead);
            this.Controls.Add(this.pnlStats);
            this.Controls.Add(this.pnlList);
            this.Controls.Add(this.kpiQueries);
            this.Controls.Add(this.kpiSuccess);
            this.Controls.Add(this.kpiRating);
            this.Controls.Add(this.kpiFeedback);
            this.Name = "FeedbackPage";
            this.Size = new System.Drawing.Size(1304, 789);
            this.pnlStats.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvStats)).EndInit();
            this.pnlList.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvList)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblLead;
        private CokluAI.App.Ui.KpiTile kpiQueries;
        private CokluAI.App.Ui.KpiTile kpiSuccess;
        private CokluAI.App.Ui.KpiTile kpiRating;
        private CokluAI.App.Ui.KpiTile kpiFeedback;
        private CokluAI.App.Ui.RoundedPanel pnlStats;
        private System.Windows.Forms.Label lblStatsTitle;
        private System.Windows.Forms.DataGridView dgvStats;
        private System.Windows.Forms.DataGridViewTextBoxColumn colName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAvg;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLikes;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDislikes;
        private System.Windows.Forms.DataGridViewTextBoxColumn colWrong;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMissing;
        private CokluAI.App.Ui.RoundedPanel pnlList;
        private System.Windows.Forms.Label lblListTitle;
        private System.Windows.Forms.DataGridView dgvList;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTarget;
        private System.Windows.Forms.DataGridViewTextBoxColumn colEval;
        private System.Windows.Forms.DataGridViewTextBoxColumn colComment;
        private System.Windows.Forms.DataGridViewTextBoxColumn colQuestion;
    }
}
