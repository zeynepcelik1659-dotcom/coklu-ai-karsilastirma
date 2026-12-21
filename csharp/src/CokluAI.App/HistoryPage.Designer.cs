namespace CokluAI.App
{
    partial class HistoryPage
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
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblLead = new System.Windows.Forms.Label();
            this.btnOpen = new CokluAI.App.Ui.PillButton();
            this.btnRefresh = new CokluAI.App.Ui.PillButton();
            this.pnlGrid = new CokluAI.App.Ui.RoundedPanel();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.colDate = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colQuestion = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAnswers = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSummary = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlGrid.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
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
            this.lblTitle.Text = "Geçmiş sorgular";
            //
            // lblLead
            //
            this.lblLead.Font = new System.Drawing.Font("Segoe UI", 10.5F);
            this.lblLead.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.lblLead.Location = new System.Drawing.Point(62, 74);
            this.lblLead.Name = "lblLead";
            this.lblLead.Size = new System.Drawing.Size(1180, 24);
            this.lblLead.TabIndex = 1;
            this.lblLead.Text = "Önceki bir sorguya çift tıklayarak bütün sonuçlarını yeniden görüntüleyin.";
            //
            // btnOpen
            //
            this.btnOpen.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnOpen.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnOpen.Location = new System.Drawing.Point(1030, 110);
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(133, 27);
            this.btnOpen.TabIndex = 2;
            this.btnOpen.Text = "Seçili sorguyu aç";
            this.btnOpen.Click += new System.EventHandler(this.btnOpen_Click);
            //
            // btnRefresh
            //
            this.btnRefresh.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.btnRefresh.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            this.btnRefresh.Kind = CokluAI.App.Ui.ButtonKind.Ghost;
            this.btnRefresh.Location = new System.Drawing.Point(1173, 110);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(69, 27);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = "Yenile";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // pnlGrid
            //
            this.pnlGrid.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.pnlGrid.Controls.Add(this.dgvHistory);
            this.pnlGrid.Location = new System.Drawing.Point(62, 151);
            this.pnlGrid.Name = "pnlGrid";
            this.pnlGrid.Padding = new System.Windows.Forms.Padding(18);
            this.pnlGrid.Size = new System.Drawing.Size(1180, 610);
            this.pnlGrid.TabIndex = 4;
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AllowUserToResizeRows = false;
            this.dgvHistory.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvHistory.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
            this.dgvHistory.BackgroundColor = System.Drawing.Color.FromArgb(22, 26, 35);
            this.dgvHistory.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvHistory.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvHistory.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            dataGridViewCellStyle1.ForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            dataGridViewCellStyle1.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(30, 35, 48);
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(152, 161, 182);
            this.dgvHistory.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            this.dgvHistory.ColumnHeadersHeight = 40;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colDate,
            this.colQuestion,
            this.colAnswers,
            this.colSummary});
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(22, 26, 35);
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle2.Padding = new System.Windows.Forms.Padding(8);
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.Color.FromArgb(51, 42, 87);
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.Color.FromArgb(232, 234, 242);
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgvHistory.DefaultCellStyle = dataGridViewCellStyle2;
            this.dgvHistory.EnableHeadersVisualStyles = false;
            this.dgvHistory.GridColor = System.Drawing.Color.FromArgb(43, 49, 66);
            this.dgvHistory.Location = new System.Drawing.Point(14, 14);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(1152, 582);
            this.dgvHistory.TabIndex = 0;
            this.dgvHistory.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvHistory_CellDoubleClick);
            //
            // colDate
            //
            this.colDate.FillWeight = 22F;
            this.colDate.HeaderText = "Tarih";
            this.colDate.Name = "colDate";
            this.colDate.ReadOnly = true;
            //
            // colQuestion
            //
            this.colQuestion.FillWeight = 58F;
            this.colQuestion.HeaderText = "Soru";
            this.colQuestion.Name = "colQuestion";
            this.colQuestion.ReadOnly = true;
            //
            // colAnswers
            //
            this.colAnswers.FillWeight = 12F;
            this.colAnswers.HeaderText = "Cevap";
            this.colAnswers.Name = "colAnswers";
            this.colAnswers.ReadOnly = true;
            //
            // colSummary
            //
            this.colSummary.FillWeight = 18F;
            this.colSummary.HeaderText = "Ortak cevap";
            this.colSummary.Name = "colSummary";
            this.colSummary.ReadOnly = true;
            //
            // HistoryPage
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(14, 16, 22);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.lblLead);
            this.Controls.Add(this.pnlGrid);
            this.Controls.Add(this.btnOpen);
            this.Controls.Add(this.btnRefresh);
            this.Name = "HistoryPage";
            this.Size = new System.Drawing.Size(1304, 789);
            this.pnlGrid.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblLead;
        private CokluAI.App.Ui.PillButton btnOpen;
        private CokluAI.App.Ui.PillButton btnRefresh;
        private CokluAI.App.Ui.RoundedPanel pnlGrid;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDate;
        private System.Windows.Forms.DataGridViewTextBoxColumn colQuestion;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAnswers;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSummary;
    }
}
