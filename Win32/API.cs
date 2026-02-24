using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;

namespace RightKeyboard.Win32 {
	/// <summary>
	/// Exposes the Win32 API functions
	/// </summary>
	public static class API {
		#region Constants
		public const uint RIDEV_REMOVE = 0x00000001;
		public const uint RIDEV_EXCLUDE = 0x00000010;
		public const uint RIDEV_PAGEONLY = 0x00000020;
		public const uint RIDEV_NOLEGACY = 0x00000030;
		public const uint RIDEV_INPUTSINK = 0x00000100;
		public const uint RIDEV_CAPTUREMOUSE = 0x00000200;  // effective when mouse nolegacy is specified, otherwise it would be an error
		public const uint RIDEV_NOHOTKEYS = 0x00000200;  // effective for keyboard.
		public const uint RIDEV_APPKEYS = 0x00000400;  // effective for keyboard.

		public const int WM_INPUT = 0x00FF;

		public const int RID_INPUT = 0x10000003;
		public const int RID_HEADER = 0x10000005;

		public const int WM_POWERBROADCAST = 0x0218;
		public const int WM_DEVICECHANGE = 0x0219;

		public const int PBT_APMQUERYSUSPEND = 0x0000;
		public const int PBT_APMQUERYSTANDBY = 0x0001;
		public const int PBT_APMQUERYSUSPENDFAILED = 0x0002;
		public const int PBT_APMQUERYSTANDBYFAILED = 0x0003;
		public const int PBT_APMSUSPEND = 0x0004;
		public const int PBT_APMSTANDBY = 0x0005;
		public const int PBT_APMRESUMECRITICAL = 0x0006;
		public const int PBT_APMRESUMESUSPEND = 0x0007;
		public const int PBT_APMRESUMESTANDBY = 0x0008;
		public const int PBTF_APMRESUMEFROMFAILURE = 0x00000001;
		public const int PBT_APMBATTERYLOW = 0x0009;
		public const int PBT_APMPOWERSTATUSCHANGE = 0x000A;
		public const int PBT_APMOEMEVENT = 0x000B;
		public const int PBT_APMRESUMEAUTOMATIC = 0x0012;
		#endregion

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool RegisterRawInputDevices(
			[MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] RAWINPUTDEVICE[] pRawInputDevices,
			int uiNumDevices,
			int cbSize
		);

		public static bool RegisterRawInputDevices(params RAWINPUTDEVICE[] rawInputDevices) {
			return RegisterRawInputDevices(
				rawInputDevices,
				rawInputDevices.Length,
				Marshal.SizeOf(typeof(RAWINPUTDEVICE))
			);
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct RAWINPUTDEVICELIST {
			public IntPtr hDevice;
			public int dwType;
		}

		[DllImport("user32.dll")]
		private static extern int GetRawInputDeviceList([Out] RAWINPUTDEVICELIST[] pRawInputDeviceList, ref uint puiNumDevices, int cbSize);

		public static RAWINPUTDEVICELIST[] GetRawInputDeviceList() {
			uint nDevices = 0;

			int res = GetRawInputDeviceList(null, ref nDevices, Marshal.SizeOf(typeof(RAWINPUTDEVICELIST)));
			Debug.Assert(res == 0);

			RAWINPUTDEVICELIST[] deviceList = new RAWINPUTDEVICELIST[nDevices];

			uint size = nDevices * (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICELIST));
			res = GetRawInputDeviceList(deviceList, ref size, Marshal.SizeOf(typeof(RAWINPUTDEVICELIST)));
			Debug.Assert(res == nDevices);
			return deviceList;
		}

		public const int RIM_TYPEKEYBOARD = 1;

		[DllImport("user32.dll")]
		private static extern int GetRawInputDeviceInfo(IntPtr deviceHandle, uint command, [Out] StringBuilder data, ref uint dataSize);

		public static string GetRawInputDeviceName(IntPtr deviceHandle) {
			uint dataSize = 0;
			int res = GetRawInputDeviceInfo(deviceHandle, RIDI_DEVICENAME, null, ref dataSize);
			Debug.Assert(res == 0);
			Debug.Assert(dataSize > 0);

			StringBuilder buffer = new StringBuilder((int)dataSize);
			res = GetRawInputDeviceInfo(deviceHandle, RIDI_DEVICENAME, buffer, ref dataSize);
			Debug.Assert(res > 0);

			return buffer.ToString();
		}

		public const uint RIDI_PREPARSEDDATA = 0x20000005;
		public const uint RIDI_DEVICENAME = 0x20000007;
		public const uint RIDI_DEVICEINFO = 0x2000000b;

		[DllImport("user32.dll", SetLastError = false)]
		private static extern uint GetRawInputData(
			IntPtr hRawInput,
			uint uiCommand,
			IntPtr pData,
			ref int pcbSize,
			int cbSizeHeader
		);

		public static uint GetRawInputData(IntPtr hRawInput, uint uiCommand, out RAWINPUTHEADER data) {
			data = new RAWINPUTHEADER();
			int headerSize = Marshal.SizeOf(typeof(RAWINPUTHEADER));
			int size = headerSize;
			IntPtr buffer = Marshal.AllocHGlobal(size);
			try {
				uint result = GetRawInputData(
					hRawInput,
					uiCommand,
					buffer,
					ref size,
					headerSize
				);

				data = (RAWINPUTHEADER)Marshal.PtrToStructure(buffer, typeof(RAWINPUTHEADER));
				return result;
			}
			finally {
				Marshal.FreeHGlobal(buffer);
			}
		}

		public struct RawKeyboardData {
			public IntPtr hDevice;
			public ushort vKey;
			public ushort makeCode;
			public ushort flags;
			public bool isKeyDown;
		}

		public static bool GetRawInputKeyboardData(IntPtr hRawInput, out RawKeyboardData data) {
			data = new RawKeyboardData();
			int headerSize = Marshal.SizeOf(typeof(RAWINPUTHEADER));

			// First call to get required buffer size
			int size = 0;
			GetRawInputData(hRawInput, RID_INPUT, IntPtr.Zero, ref size, headerSize);
			if (size == 0) return false;

			IntPtr buffer = Marshal.AllocHGlobal(size);
			try {
				uint result = GetRawInputData(hRawInput, RID_INPUT, buffer, ref size, headerSize);
				if (result == uint.MaxValue) return false;

				// Read header
				RAWINPUTHEADER header = (RAWINPUTHEADER)Marshal.PtrToStructure(buffer, typeof(RAWINPUTHEADER));
				data.hDevice = header.hDevice;

				// Read keyboard data (starts after the header)
				if (header.dwType != (uint)RIM_TYPEKEYBOARD) return false;

				IntPtr kbPtr = new IntPtr(buffer.ToInt64() + headerSize);
				// RAWKEYBOARD layout: MakeCode(ushort), Flags(ushort), Reserved(ushort), VKey(ushort), Message(uint), ExtraInfo(ulong)
				data.makeCode = (ushort)Marshal.ReadInt16(kbPtr, 0);
				data.flags = (ushort)Marshal.ReadInt16(kbPtr, 2);
				data.vKey = (ushort)Marshal.ReadInt16(kbPtr, 6);
				uint message = (uint)Marshal.ReadInt32(kbPtr, 8);
				data.isKeyDown = (message == (uint)WM_KEYDOWN || message == (uint)WM_SYSKEYDOWN);

				return true;
			}
			finally {
				Marshal.FreeHGlobal(buffer);
			}
		}


		public const uint BSM_ALLCOMPONENTS = 0x00000000;
		public const uint BSM_VXDS = 0x00000001;
		public const uint BSM_NETDRIVER = 0x00000002;
		public const uint BSM_INSTALLABLEDRIVERS = 0x00000004;
		public const uint BSM_APPLICATIONS = 0x00000008;
		public const uint BSM_ALLDESKTOPS = 0x00000010;

		public const uint BSF_QUERY = 0x00000001;
		public const uint BSF_IGNORECURRENTTASK = 0x00000002;
		public const uint BSF_FLUSHDISK = 0x00000004;
		public const uint BSF_NOHANG = 0x00000008;
		public const uint BSF_POSTMESSAGE = 0x00000010;
		public const uint BSF_FORCEIFHUNG = 0x00000020;
		public const uint BSF_NOTIMEOUTIFNOTHUNG = 0x00000040;
		public const uint BSF_ALLOWSFW = 0x00000080;
		public const uint BSF_SENDNOTIFYMESSAGE = 0x00000100;
		public const uint BSF_RETURNHDESK = 0x00000200;
		public const uint BSF_LUID = 0x00000400;

		public const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;

		[DllImport("user32", SetLastError = true)]
		public static extern int BroadcastSystemMessage(uint dwFlags, ref uint lpdwRecipients, uint uiMessage, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		public static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint flags);

		public const uint KLF_SETFORPROCESS = 0x00000100;

		[DllImport("user32.dll")]
		public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		private static extern uint GetKeyboardLayoutList(int nBuff, IntPtr[] lpList);

		[DllImport("user32.dll")]
		private static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		private static extern IntPtr GetWindowThreadProcessId(IntPtr hWnd, IntPtr lpdwProcessId);

		[DllImport("user32.dll")]
		private static extern IntPtr GetKeyboardLayout(uint thread);

		public static IntPtr[] GetKeyboardLayoutList() {
			int count = (int)GetKeyboardLayoutList(0, null);
			Debug.Assert(count > 0);

			IntPtr[] localeHandles = new IntPtr[count];
			int realCount = (int)GetKeyboardLayoutList(count, localeHandles);
			Debug.Assert(realCount == count);
			return localeHandles;
		}

		public static IntPtr GetForegroundWindowPublic() {
			return GetForegroundWindow();
		}

		public static IntPtr GetKeyboardLayout()
		{
			IntPtr WinThreadProcId = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
			return GetKeyboardLayout((uint)WinThreadProcId);
		}

		public const int SPI_SETDEFAULTINPUTLANG = 90;
		public const int SPIF_SENDCHANGE = 2;

		[DllImport("user32.dll", SetLastError = true)]
		private static extern IntPtr LoadKeyboardLayout([MarshalAs(UnmanagedType.LPTStr)] string pwszKLID, uint flags);

		public static IntPtr LoadKeyboardLayout(ushort layout, uint flags) {
			return LoadKeyboardLayout(string.Format("{0:X04}{0:X04}", layout), flags);
		}

		[DllImport("user32.dll")]
		public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr[] pvParam, uint fWinIni);

		[DllImport("user32.dll")]
		public static extern int ToUnicodeEx(
			uint wVirtKey, uint wScanCode, byte[] lpKeyState,
			[Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pwszBuff,
			int cchBuff, uint wFlags, IntPtr dwhkl);

		[DllImport("user32.dll")]
		public static extern bool GetKeyboardState(byte[] lpKeyState);

		public const uint KEYEVENTF_UNICODE = 0x0004;

		#region Low-Level Keyboard Hook

		public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll", SetLastError = true)]
		public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

		[DllImport("user32.dll")]
		public static extern bool UnhookWindowsHookEx(IntPtr hhk);

		[DllImport("user32.dll")]
		public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

		[DllImport("kernel32.dll")]
		public static extern IntPtr GetModuleHandle(string lpModuleName);

		public const int WH_KEYBOARD_LL = 13;
		public const int HC_ACTION = 0;
		public const int WM_KEYDOWN = 0x0100;
		public const int WM_KEYUP = 0x0101;
		public const int WM_SYSKEYDOWN = 0x0104;
		public const int WM_SYSKEYUP = 0x0105;

		[StructLayout(LayoutKind.Sequential)]
		public struct KBDLLHOOKSTRUCT {
			public uint vkCode;
			public uint scanCode;
			public uint flags;
			public uint time;
			public UIntPtr dwExtraInfo;
		}

		#endregion

		#region SendInput

		[DllImport("user32.dll", SetLastError = true)]
		public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

		[StructLayout(LayoutKind.Sequential)]
		public struct INPUT {
			public uint type;
			public INPUTUNION u;
		}

		[StructLayout(LayoutKind.Explicit)]
		public struct INPUTUNION {
			[FieldOffset(0)] public KEYBDINPUT ki;
		}

		[StructLayout(LayoutKind.Sequential)]
		public struct KEYBDINPUT {
			public ushort wVk;
			public ushort wScan;
			public uint dwFlags;
			public uint time;
			public UIntPtr dwExtraInfo;
		}

		public const uint INPUT_KEYBOARD = 1;
		public const uint KEYEVENTF_KEYUP = 0x0002;
		public const uint KEYEVENTF_SCANCODE = 0x0008;

		#endregion
	}
}