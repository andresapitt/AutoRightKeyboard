using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using RightKeyboard.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Globalization;

namespace RightKeyboard {
	public partial class MainForm : Form {
		private bool selectingLayout = false;
		private LayoutSelectionDialog layoutSelectionDialog = new LayoutSelectionDialog();

		private Dictionary<IntPtr, ushort> languageMappings = new Dictionary<IntPtr, ushort>();

		private Dictionary<string, IntPtr> devicesByName = new Dictionary<string, IntPtr>();

		// Reverse lookup: device handle → device name (for logging)
		private Dictionary<IntPtr, string> deviceNamesByHandle = new Dictionary<IntPtr, string>();

		// Optimization: cache last device to skip redundant layout checks
		private IntPtr lastDevice = IntPtr.Zero;

		// Default layout: auto-assign to unknown devices instead of prompting
		private ushort defaultLayout = 0;
		private bool hasDefaultLayout = false;

		// Instant Switch mode: backspace-and-retype on layout change
		private bool instantSwitchEnabled = false;
		private static readonly UIntPtr REINJECT_MARKER = new UIntPtr(0xDEAD);

		public MainForm() {
			InitializeComponent();

			RAWINPUTDEVICE rawInputDevice = new RAWINPUTDEVICE(1, 6, API.RIDEV_INPUTSINK, this);
			bool ok = API.RegisterRawInputDevices(rawInputDevice);
			if(!ok) {
				throw Marshal.GetExceptionForHR(Marshal.GetHRForLastWin32Error());
			}
			Debug.Assert(ok);

			WindowState = FormWindowState.Minimized;

			LoadDeviceList();
			LoadConfiguration();
			LoadDefaultLayout();
			LoadInstantSwitchSetting();
			LogDeviceList();
		}

		protected override void OnClosed(EventArgs e) {
			base.OnClosed(e);
			SaveConfiguration();
		}

		private void SaveConfiguration() {
			try {
				string configFilePath = GetConfigFilePath();
				using(TextWriter output = File.CreateText(configFilePath)) {
					foreach(KeyValuePair<string, IntPtr> entry in devicesByName) {
						ushort layout;
						if(languageMappings.TryGetValue(entry.Value, out layout)) {
							output.WriteLine("{0}={1:X04}", entry.Key, layout);
						}
					}
				}
			}
			catch(Exception err) {
				MessageBox.Show("Could not save the configuration. Reason: " + err.Message);
			}
		}

		private void LoadConfiguration() {
			try {
				string configFilePath = GetConfigFilePath();
				if(File.Exists(configFilePath)) {
					using(TextReader input = File.OpenText(configFilePath)) {
						string line;
						while((line = input.ReadLine()) != null) {
							string[] parts = line.Split('=');
							Debug.Assert(parts.Length == 2);

							string deviceName = parts[0];
							ushort layout = ushort.Parse(parts[1], NumberStyles.HexNumber);

							IntPtr deviceHandle;
							if(devicesByName.TryGetValue(deviceName, out deviceHandle)) {
								languageMappings.Add(deviceHandle, layout);
							}
						}
					}
				}
			}
			catch(Exception err) {
				MessageBox.Show("Could not load the configuration. Reason: " + err.Message);
			}
		}

		private static string GetConfigFilePath() {
			string configFileDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RightKeyboard");
			if(!Directory.Exists(configFileDir)) {
				Directory.CreateDirectory(configFileDir);
			}

			return Path.Combine(configFileDir, "config.txt");
		}

		private void LoadDeviceList() {
			foreach(API.RAWINPUTDEVICELIST rawInputDevice in API.GetRawInputDeviceList()) {
				if(rawInputDevice.dwType == API.RIM_TYPEKEYBOARD) {
					IntPtr deviceHandle = rawInputDevice.hDevice;
					string deviceName = API.GetRawInputDeviceName(deviceHandle);
					if (!devicesByName.ContainsKey(deviceName)) {
						devicesByName.Add(deviceName, deviceHandle);
						deviceNamesByHandle[deviceHandle] = deviceName;
					}
				}
			}
		}

		protected override void OnLoad(EventArgs e) {
			base.OnLoad(e);
			Hide();
		}

		protected override void WndProc(ref Message message) {
			switch(message.Msg) {
				case API.WM_INPUT:
					if(!selectingLayout) {
						ProcessInputMessage(message);
					}
					break;

				case API.WM_POWERBROADCAST:
					ProcessPowerMessage(message);
					break;

			case API.WM_DEVICECHANGE:
					// Re-enumerate devices when keyboards are plugged/unplugged
					devicesByName.Clear();
					deviceNamesByHandle.Clear();
					LoadDeviceList();
					Log("Device change detected — re-enumerated " + devicesByName.Count + " keyboard(s)");
					break;

				default:
					base.WndProc(ref message);
					break;
			}
		}

		private void ProcessPowerMessage(Message message) {
			switch(message.WParam.ToInt32()) {
				case API.PBT_APMQUERYSUSPEND:
					Debug.WriteLine("PBT_APMQUERYSUSPEND");
					break;

				case API.PBT_APMQUERYSTANDBY:
					Debug.WriteLine("PBT_APMQUERYSTANDBY");
					break;

				case API.PBT_APMQUERYSUSPENDFAILED:
					Debug.WriteLine("PBT_APMQUERYSUSPENDFAILED");
					break;

				case API.PBT_APMQUERYSTANDBYFAILED:
					Debug.WriteLine("PBT_APMQUERYSTANDBYFAILED");
					break;

				case API.PBT_APMSUSPEND:
					Debug.WriteLine("PBT_APMSUSPEND");
					break;

				case API.PBT_APMSTANDBY:
					Debug.WriteLine("PBT_APMSTANDBY");
					break;

				case API.PBT_APMRESUMECRITICAL:
					Debug.WriteLine("PBT_APMRESUMECRITICAL");
					break;

				case API.PBT_APMRESUMESUSPEND:
					Debug.WriteLine("PBT_APMRESUMESUSPEND");
					break;

				case API.PBT_APMRESUMESTANDBY:
					Debug.WriteLine("PBT_APMRESUMESTANDBY");
					break;

				case API.PBT_APMBATTERYLOW:
					Debug.WriteLine("PBT_APMBATTERYLOW");
					break;

				case API.PBT_APMPOWERSTATUSCHANGE:
					Debug.WriteLine("PBT_APMPOWERSTATUSCHANGE");
					break;

				case API.PBT_APMOEMEVENT:
					Debug.WriteLine("PBT_APMOEMEVENT");
					break;

				case API.PBT_APMRESUMEAUTOMATIC:
					Debug.WriteLine("PBT_APMRESUMEAUTOMATIC");
					break;

				default:
					break;
			}
		}

		private void ProcessInputMessage(Message message) {
			// Read full RAWINPUT data including keyboard info
			API.RawKeyboardData kbData;
			if (!API.GetRawInputKeyboardData(message.LParam, out kbData)) {
				// Fallback to header-only approach
				RAWINPUTHEADER header;
				uint result = API.GetRawInputData(message.LParam, API.RID_HEADER, out header);
				if (result == uint.MaxValue) return;
				kbData.hDevice = header.hDevice;
				kbData.vKey = 0;
				kbData.isKeyDown = false;
			}

			// Filter out virtual/system keyboard devices that fire on every keypress
			if (kbData.hDevice == IntPtr.Zero) return;

			// Filter out the "Microsoft Keyboard RID" virtual device
			string devName;
			if (deviceNamesByHandle.TryGetValue(kbData.hDevice, out devName)) {
				if (devName.IndexOf("Microsoft Keyboard RID", StringComparison.OrdinalIgnoreCase) >= 0) {
					return;
				}
			}

			ValidateCurrentDevice(kbData.hDevice, kbData);
		}

		private void ValidateCurrentDevice(IntPtr hCurrentDevice, API.RawKeyboardData kbData) {
			// Optimization: skip if same device as last keypress
			if (hCurrentDevice == lastDevice) return;

			ushort layout;
			if (!languageMappings.TryGetValue(hCurrentDevice, out layout)) {
				// Unknown device — get device name for logging
				string devName;
				deviceNamesByHandle.TryGetValue(hCurrentDevice, out devName);
				if (devName == null) devName = "handle=0x" + hCurrentDevice.ToString("X");

				if (hasDefaultLayout) {
					// Auto-assign default layout — no popup
					layout = defaultLayout;
					languageMappings[hCurrentDevice] = layout;
					Log("Auto-assigned default layout 0x" + layout.ToString("X04") + " to device: " + devName);
				} else {
					// No default — prompt user
					Log("Unknown device detected, prompting user: " + devName);
					selectingLayout = true;
					layoutSelectionDialog.ShowDialog();
					selectingLayout = false;
					if (layoutSelectionDialog.Layout == null) {
						Log("User skipped layout selection for: " + devName);
						return;
					}
					layout = layoutSelectionDialog.Layout.Identifier;
					languageMappings[hCurrentDevice] = layout;
					Log("User assigned layout 0x" + layout.ToString("X04") + " to device: " + devName);
				}
			}

			ushort currentSysLayout = (ushort)API.GetKeyboardLayout().ToInt32();

			if (currentSysLayout != layout) {
				SetCurrentLayout(layout);
				Log("Switched layout to 0x" + layout.ToString("X04"));

				// Instant Switch: backspace the wrong char and retype with correct layout
				if (instantSwitchEnabled && kbData.isKeyDown && kbData.vKey != 0) {
					CorrectLastKey(kbData, layout);
				}
			}

			lastDevice = hCurrentDevice;
		}

		private void SetCurrentLayout(ushort layout) {
			// Find the actual system HKL handle for this language ID
			IntPtr hkl = FindSystemHKL(layout);

			// 1. Load and activate the keyboard layout
			API.ActivateKeyboardLayout(hkl, API.KLF_SETFORPROCESS);

			// 2. Synchronously notify the foreground window (SendMessage blocks until processed)
			IntPtr hwnd = API.GetForegroundWindowPublic();
			if (hwnd != IntPtr.Zero) {
				API.SendMessage(hwnd, API.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
			}

			// 3. Broadcast to all other applications as fallback
			uint recipients = API.BSM_APPLICATIONS;
			API.BroadcastSystemMessage(API.BSF_POSTMESSAGE, ref recipients, API.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
		}

		/// <summary>
		/// Finds the actual system HKL handle for a given language ID by checking
		/// the installed keyboard layout list, falling back to LoadKeyboardLayout.
		/// </summary>
		private IntPtr FindSystemHKL(ushort languageId) {
			// Search installed layouts for a matching language ID
			IntPtr[] installedLayouts = API.GetKeyboardLayoutList();
			foreach (IntPtr hkl in installedLayouts) {
				ushort langId = unchecked((ushort)hkl.ToInt32());
				if (langId == languageId) {
					return hkl; // Use the real system handle
				}
			}

			// Fallback: try to load the layout
			string klid = string.Format("{0:X04}{0:X04}", languageId);
			IntPtr loaded = API.LoadKeyboardLayout(languageId, 0);
			if (loaded != IntPtr.Zero) {
				return loaded;
			}

			// Last resort: construct manually
			return new IntPtr(unchecked((int)((uint)languageId << 16 | (uint)languageId)));
		}

		private void clearToolStripMenuItem_Click(object sender, EventArgs e)
		{
			languageMappings = new Dictionary<IntPtr, ushort>();
			lastDevice = IntPtr.Zero;
			Log("All keyboard mappings cleared by user");
		}

		private void setDefaultLayoutToolStripMenuItem_Click(object sender, EventArgs e) {
			selectingLayout = true;
			layoutSelectionDialog.ShowDialog();
			selectingLayout = false;
			if (layoutSelectionDialog.Layout != null) {
				defaultLayout = layoutSelectionDialog.Layout.Identifier;
				hasDefaultLayout = true;
				SaveDefaultLayout();
				Log("Default layout set to: " + layoutSelectionDialog.Layout.Name + " (0x" + defaultLayout.ToString("X04") + ")");
			}
		}

		private void openLogToolStripMenuItem_Click(object sender, EventArgs e) {
			string logPath = GetLogFilePath();
			if (File.Exists(logPath)) {
				Process.Start("notepad.exe", logPath);
			} else {
				MessageBox.Show("No log file found yet.\n\nLog location:\n" + logPath);
			}
		}

		private void exitToolStripMenuItem_Click(object sender, EventArgs e) {
			Close();
		}

		#region Logging

		private static string GetLogFilePath() {
			string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RightKeyboard");
			if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
			return Path.Combine(dir, "device_log.txt");
		}

		private void Log(string message) {
			try {
				string logPath = GetLogFilePath();
				using (StreamWriter sw = File.AppendText(logPath)) {
					sw.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message);
				}
			} catch { }
		}

		private void LogDeviceList() {
			Log("=== RightKeyboard started ===");
			Log("Detected " + devicesByName.Count + " keyboard device(s):");
			int i = 1;
			foreach (KeyValuePair<string, IntPtr> entry in devicesByName) {
				ushort layout;
				string layoutInfo = languageMappings.TryGetValue(entry.Value, out layout)
					? "mapped to 0x" + layout.ToString("X04")
					: "no mapping";
				Log("  [" + i + "] " + entry.Key + " (" + layoutInfo + ")");
				i++;
			}
			if (hasDefaultLayout) {
				Log("Default layout: 0x" + defaultLayout.ToString("X04"));
			} else {
				Log("No default layout set (will prompt for unknown devices)");
			}
		}

		#endregion

		#region Default Layout Config

		private static string GetDefaultLayoutFilePath() {
			string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RightKeyboard");
			if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
			return Path.Combine(dir, "default_layout.txt");
		}

		private void SaveDefaultLayout() {
			try {
				File.WriteAllText(GetDefaultLayoutFilePath(), defaultLayout.ToString("X04"));
			} catch (Exception err) {
				MessageBox.Show("Could not save default layout. Reason: " + err.Message);
			}
		}

		private void LoadDefaultLayout() {
			try {
				string path = GetDefaultLayoutFilePath();
				if (File.Exists(path)) {
					string content = File.ReadAllText(path).Trim();
					if (content.Length > 0) {
						defaultLayout = ushort.Parse(content, NumberStyles.HexNumber);
						hasDefaultLayout = true;
					}
				}
			} catch { }
		}

		#endregion

		#region Instant Switch Mode

		/// <summary>
		/// After a layout switch, delete the wrongly-typed character and retype it
		/// using ToUnicodeEx to get the correct character, sent as Unicode directly.
		/// </summary>
		private void CorrectLastKey(API.RawKeyboardData kbData, ushort targetLayout) {
			// Skip modifier keys — they don't produce visible characters
			ushort vk = kbData.vKey;
			if (IsModifierKey(vk)) return;

			// Use ToUnicodeEx to find what character this key produces under the TARGET layout
			IntPtr targetHkl = FindSystemHKL(targetLayout);
			byte[] keyState = new byte[256];
			API.GetKeyboardState(keyState);
			System.Text.StringBuilder charBuffer = new System.Text.StringBuilder(8);
			int charCount = API.ToUnicodeEx(vk, kbData.makeCode, keyState, charBuffer, charBuffer.Capacity, 0, targetHkl);

			if (charCount <= 0) return;

			char correctChar = charBuffer[0];

			// Send Backspace to delete the wrong character
			API.INPUT bsDown = new API.INPUT();
			bsDown.type = API.INPUT_KEYBOARD;
			bsDown.u.ki.wVk = 0x08; // VK_BACK
			bsDown.u.ki.dwExtraInfo = REINJECT_MARKER;

			API.INPUT bsUp = new API.INPUT();
			bsUp.type = API.INPUT_KEYBOARD;
			bsUp.u.ki.wVk = 0x08;
			bsUp.u.ki.dwFlags = API.KEYEVENTF_KEYUP;
			bsUp.u.ki.dwExtraInfo = REINJECT_MARKER;

			// Send the correct Unicode character directly (bypasses layout translation)
			API.INPUT charDown = new API.INPUT();
			charDown.type = API.INPUT_KEYBOARD;
			charDown.u.ki.wVk = 0;
			charDown.u.ki.wScan = (ushort)correctChar;
			charDown.u.ki.dwFlags = API.KEYEVENTF_UNICODE;
			charDown.u.ki.dwExtraInfo = REINJECT_MARKER;

			API.INPUT charUp = new API.INPUT();
			charUp.type = API.INPUT_KEYBOARD;
			charUp.u.ki.wVk = 0;
			charUp.u.ki.wScan = (ushort)correctChar;
			charUp.u.ki.dwFlags = API.KEYEVENTF_UNICODE | API.KEYEVENTF_KEYUP;
			charUp.u.ki.dwExtraInfo = REINJECT_MARKER;

			API.INPUT[] inputs = new API.INPUT[] { bsDown, bsUp, charDown, charUp };
			API.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(API.INPUT)));
		}

		private static bool IsModifierKey(ushort vk) {
			return vk == 0x10 || vk == 0x11 || vk == 0x12  // Shift, Ctrl, Alt
				|| vk == 0xA0 || vk == 0xA1  // L/R Shift
				|| vk == 0xA2 || vk == 0xA3  // L/R Ctrl
				|| vk == 0xA4 || vk == 0xA5  // L/R Alt
				|| vk == 0x5B || vk == 0x5C  // L/R Win
				|| vk == 0x14 || vk == 0x90  // CapsLock, NumLock
				|| vk == 0x91;               // ScrollLock
		}

		private void instantSwitchToolStripMenuItem_Click(object sender, EventArgs e) {
			instantSwitchEnabled = instantSwitchToolStripMenuItem.Checked;
			SaveInstantSwitchSetting();
			Log("Instant Switch " + (instantSwitchEnabled ? "enabled" : "disabled") + " by user");
		}

		private static string GetInstantSwitchFilePath() {
			string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RightKeyboard");
			if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
			return Path.Combine(dir, "instant_switch.txt");
		}

		private void SaveInstantSwitchSetting() {
			try {
				File.WriteAllText(GetInstantSwitchFilePath(), instantSwitchEnabled ? "1" : "0");
			} catch { }
		}

		private void LoadInstantSwitchSetting() {
			try {
				string path = GetInstantSwitchFilePath();
				if (File.Exists(path)) {
					string content = File.ReadAllText(path).Trim();
					if (content == "1") {
						instantSwitchEnabled = true;
						instantSwitchToolStripMenuItem.Checked = true;
					}
				}
			} catch { }
		}

		#endregion
	}
}