namespace RightKeyboard {
	partial class MainForm {
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing) {
			if(disposing && (components != null)) {
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent() {
			this.components = new System.ComponentModel.Container();
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
			this.notifyIcon = new System.Windows.Forms.NotifyIcon(this.components);
			this.contextMenuStrip = new System.Windows.Forms.ContextMenuStrip(this.components);
			this.clearToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.setDefaultLayoutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.openLogToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.instantSwitchToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
			this.exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			this.contextMenuStrip.SuspendLayout();
			this.SuspendLayout();
			// 
			// notifyIcon
			// 
			this.notifyIcon.ContextMenuStrip = this.contextMenuStrip;
			this.notifyIcon.Icon = ((System.Drawing.Icon)(resources.GetObject("notifyIcon.Icon")));
			this.notifyIcon.Text = "RightKeyboard (Right-click this icon to close)";
			this.notifyIcon.Visible = true;
			// 
			// contextMenuStrip
			// 
			this.contextMenuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.clearToolStripMenuItem,
            this.setDefaultLayoutToolStripMenuItem,
            this.instantSwitchToolStripMenuItem,
            this.openLogToolStripMenuItem,
            this.toolStripSeparator1,
            this.exitToolStripMenuItem});
			this.contextMenuStrip.Name = "contextMenuStrip";
			this.contextMenuStrip.Size = new System.Drawing.Size(180, 120);
			// 
			// clearToolStripMenuItem
			// 
			this.clearToolStripMenuItem.Name = "clearToolStripMenuItem";
			this.clearToolStripMenuItem.Size = new System.Drawing.Size(103, 22);
			this.clearToolStripMenuItem.Text = "&Clear";
			this.clearToolStripMenuItem.Click += new System.EventHandler(this.clearToolStripMenuItem_Click);
			// 
			// exitToolStripMenuItem
			// 
			this.exitToolStripMenuItem.Name = "exitToolStripMenuItem";
			this.exitToolStripMenuItem.Size = new System.Drawing.Size(103, 22);
			this.exitToolStripMenuItem.Text = "&Exit";
			this.exitToolStripMenuItem.Click += new System.EventHandler(this.exitToolStripMenuItem_Click);
			// 
			// setDefaultLayoutToolStripMenuItem
			// 
			this.setDefaultLayoutToolStripMenuItem.Name = "setDefaultLayoutToolStripMenuItem";
			this.setDefaultLayoutToolStripMenuItem.Size = new System.Drawing.Size(179, 22);
			this.setDefaultLayoutToolStripMenuItem.Text = "Set &Default Layout";
			this.setDefaultLayoutToolStripMenuItem.Click += new System.EventHandler(this.setDefaultLayoutToolStripMenuItem_Click);
			// 
			// openLogToolStripMenuItem
			// 
			this.openLogToolStripMenuItem.Name = "openLogToolStripMenuItem";
			this.openLogToolStripMenuItem.Size = new System.Drawing.Size(179, 22);
			this.openLogToolStripMenuItem.Text = "Open &Log";
			this.openLogToolStripMenuItem.Click += new System.EventHandler(this.openLogToolStripMenuItem_Click);
			// 
			// toolStripSeparator1
			// 
			this.toolStripSeparator1.Name = "toolStripSeparator1";
			this.toolStripSeparator1.Size = new System.Drawing.Size(176, 6);
			// 
			// instantSwitchToolStripMenuItem
			// 
			this.instantSwitchToolStripMenuItem.Name = "instantSwitchToolStripMenuItem";
			this.instantSwitchToolStripMenuItem.Size = new System.Drawing.Size(179, 22);
			this.instantSwitchToolStripMenuItem.Text = "&Instant Switch";
			this.instantSwitchToolStripMenuItem.CheckOnClick = true;
			this.instantSwitchToolStripMenuItem.Click += new System.EventHandler(this.instantSwitchToolStripMenuItem_Click);
			// 
			// MainForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(206, 122);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
			this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
			this.Name = "MainForm";
			this.ShowInTaskbar = false;
			this.Text = "RightKeyboard";
			this.contextMenuStrip.ResumeLayout(false);
			this.ResumeLayout(false);

		}

		#endregion

		private System.Windows.Forms.NotifyIcon notifyIcon;
		private System.Windows.Forms.ContextMenuStrip contextMenuStrip;
		private System.Windows.Forms.ToolStripMenuItem clearToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem setDefaultLayoutToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem openLogToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem instantSwitchToolStripMenuItem;
		private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
		private System.Windows.Forms.ToolStripMenuItem exitToolStripMenuItem;
	}
}