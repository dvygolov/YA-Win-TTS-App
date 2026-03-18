namespace YAWinTtsApp;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    private TableLayoutPanel rootLayoutPanel = null!;
    private TextBox textInputTextBox = null!;
    private TableLayoutPanel controlsLayoutPanel = null!;
    private Label voiceLabel = null!;
    private ComboBox voiceComboBox = null!;
    private FlowLayoutPanel buttonPanel = null!;
    private Button playButton = null!;
    private Button pauseButton = null!;
    private Button resumeButton = null!;
    private Button stopButton = null!;
    private Label statusLabel = null!;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        rootLayoutPanel = new TableLayoutPanel();
        textInputTextBox = new TextBox();
        controlsLayoutPanel = new TableLayoutPanel();
        voiceLabel = new Label();
        voiceComboBox = new ComboBox();
        buttonPanel = new FlowLayoutPanel();
        playButton = new Button();
        pauseButton = new Button();
        resumeButton = new Button();
        stopButton = new Button();
        statusLabel = new Label();
        rootLayoutPanel.SuspendLayout();
        controlsLayoutPanel.SuspendLayout();
        buttonPanel.SuspendLayout();
        SuspendLayout();
        // 
        // rootLayoutPanel
        // 
        rootLayoutPanel.ColumnCount = 1;
        rootLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        rootLayoutPanel.Controls.Add(textInputTextBox, 0, 0);
        rootLayoutPanel.Controls.Add(controlsLayoutPanel, 0, 1);
        rootLayoutPanel.Controls.Add(buttonPanel, 0, 2);
        rootLayoutPanel.Controls.Add(statusLabel, 0, 3);
        rootLayoutPanel.Dock = DockStyle.Fill;
        rootLayoutPanel.Location = new Point(0, 0);
        rootLayoutPanel.Name = "rootLayoutPanel";
        rootLayoutPanel.Padding = new Padding(16);
        rootLayoutPanel.RowCount = 4;
        rootLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootLayoutPanel.RowStyles.Add(new RowStyle());
        rootLayoutPanel.RowStyles.Add(new RowStyle());
        rootLayoutPanel.RowStyles.Add(new RowStyle());
        rootLayoutPanel.Size = new Size(944, 661);
        rootLayoutPanel.TabIndex = 0;
        // 
        // textInputTextBox
        // 
        textInputTextBox.AcceptsReturn = true;
        textInputTextBox.AcceptsTab = true;
        textInputTextBox.Dock = DockStyle.Fill;
        textInputTextBox.Font = new Font("Segoe UI", 11F);
        textInputTextBox.Location = new Point(19, 19);
        textInputTextBox.Margin = new Padding(3, 3, 3, 16);
        textInputTextBox.Multiline = true;
        textInputTextBox.Name = "textInputTextBox";
        textInputTextBox.ScrollBars = ScrollBars.Vertical;
        textInputTextBox.Size = new Size(906, 506);
        textInputTextBox.TabIndex = 0;
        textInputTextBox.Text = "Hello! This is a test of the local Piper speech engine.";
        textInputTextBox.TextChanged += textInputTextBox_TextChanged;
        // 
        // controlsLayoutPanel
        // 
        controlsLayoutPanel.ColumnCount = 2;
        controlsLayoutPanel.ColumnStyles.Add(new ColumnStyle());
        controlsLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        controlsLayoutPanel.Controls.Add(voiceLabel, 0, 0);
        controlsLayoutPanel.Controls.Add(voiceComboBox, 1, 0);
        controlsLayoutPanel.Dock = DockStyle.Fill;
        controlsLayoutPanel.Location = new Point(19, 544);
        controlsLayoutPanel.Name = "controlsLayoutPanel";
        controlsLayoutPanel.RowCount = 1;
        controlsLayoutPanel.RowStyles.Add(new RowStyle());
        controlsLayoutPanel.Size = new Size(906, 29);
        controlsLayoutPanel.TabIndex = 1;
        // 
        // voiceLabel
        // 
        voiceLabel.Anchor = AnchorStyles.Left;
        voiceLabel.AutoSize = true;
        voiceLabel.Location = new Point(3, 7);
        voiceLabel.Name = "voiceLabel";
        voiceLabel.Size = new Size(35, 15);
        voiceLabel.TabIndex = 0;
        voiceLabel.Text = "Voice";
        // 
        // voiceComboBox
        // 
        voiceComboBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        voiceComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        voiceComboBox.FormattingEnabled = true;
        voiceComboBox.Location = new Point(44, 3);
        voiceComboBox.Name = "voiceComboBox";
        voiceComboBox.Size = new Size(859, 23);
        voiceComboBox.TabIndex = 1;
        voiceComboBox.SelectedIndexChanged += voiceComboBox_SelectedIndexChanged;
        // 
        // buttonPanel
        // 
        buttonPanel.AutoSize = true;
        buttonPanel.Controls.Add(playButton);
        buttonPanel.Controls.Add(pauseButton);
        buttonPanel.Controls.Add(resumeButton);
        buttonPanel.Controls.Add(stopButton);
        buttonPanel.Location = new Point(19, 579);
        buttonPanel.Name = "buttonPanel";
        buttonPanel.Size = new Size(318, 39);
        buttonPanel.TabIndex = 2;
        // 
        // playButton
        // 
        playButton.AutoSize = true;
        playButton.Location = new Point(3, 3);
        playButton.Name = "playButton";
        playButton.Padding = new Padding(12, 4, 12, 4);
        playButton.Size = new Size(68, 33);
        playButton.TabIndex = 0;
        playButton.Text = "Play";
        playButton.UseVisualStyleBackColor = true;
        playButton.Click += playButton_Click;
        // 
        // pauseButton
        // 
        pauseButton.AutoSize = true;
        pauseButton.Location = new Point(77, 3);
        pauseButton.Name = "pauseButton";
        pauseButton.Padding = new Padding(12, 4, 12, 4);
        pauseButton.Size = new Size(77, 33);
        pauseButton.TabIndex = 1;
        pauseButton.Text = "Pause";
        pauseButton.UseVisualStyleBackColor = true;
        pauseButton.Click += pauseButton_Click;
        // 
        // resumeButton
        // 
        resumeButton.AutoSize = true;
        resumeButton.Location = new Point(160, 3);
        resumeButton.Name = "resumeButton";
        resumeButton.Padding = new Padding(12, 4, 12, 4);
        resumeButton.Size = new Size(87, 33);
        resumeButton.TabIndex = 2;
        resumeButton.Text = "Resume";
        resumeButton.UseVisualStyleBackColor = true;
        resumeButton.Click += resumeButton_Click;
        // 
        // stopButton
        // 
        stopButton.AutoSize = true;
        stopButton.Location = new Point(253, 3);
        stopButton.Name = "stopButton";
        stopButton.Padding = new Padding(12, 4, 12, 4);
        stopButton.Size = new Size(62, 33);
        stopButton.TabIndex = 3;
        stopButton.Text = "Stop";
        stopButton.UseVisualStyleBackColor = true;
        stopButton.Click += stopButton_Click;
        // 
        // statusLabel
        // 
        statusLabel.AutoSize = true;
        statusLabel.ForeColor = SystemColors.GrayText;
        statusLabel.Location = new Point(19, 621);
        statusLabel.Name = "statusLabel";
        statusLabel.Size = new Size(87, 15);
        statusLabel.TabIndex = 3;
        statusLabel.Text = "Loading voices";
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(944, 661);
        Controls.Add(rootLayoutPanel);
        MinimumSize = new Size(860, 620);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YA-Win-TTS-App";
        rootLayoutPanel.ResumeLayout(false);
        rootLayoutPanel.PerformLayout();
        controlsLayoutPanel.ResumeLayout(false);
        controlsLayoutPanel.PerformLayout();
        buttonPanel.ResumeLayout(false);
        buttonPanel.PerformLayout();
        ResumeLayout(false);
    }
}
