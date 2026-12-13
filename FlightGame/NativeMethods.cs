using System.Runtime.InteropServices;

namespace FlightGame;

//tiesioginiai Windows (user32.dll) funkcijų iškvietimai, kurių WinForms neturi.
//DllImport - .NET pats suranda funkciją DLL faile ir perduoda parametrus (kaip extern "C" funkcija C++)
internal static class NativeMethods
{
	//Windows žinutė (MSG struktūra iš C). Laukų tvarka ir dydžiai turi sutapti su C struktūra
	[StructLayout(LayoutKind.Sequential)]
	internal struct Message
	{
		public IntPtr Window;
		public uint Id;        //kas nutiko: WM_KEYDOWN, WM_PAINT, WM_MOUSEMOVE...
		public IntPtr WParam;  //papildomi duomenys, pvz., kuris klavišas
		public IntPtr LParam;
		public uint Time;
		public int X;          //pelės vieta žinutės metu
		public int Y;
		public uint Private;
	}

	//pažiūri, ar eilėje laukia žinutė. Su remove = 0 žinutės iš eilės nepaima - tik patikrina.
	//grąžina true, jei žinutė yra
	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool PeekMessage(out Message message, IntPtr window, uint filterMin, uint filterMax, uint remove);

	//prijungia programą prie jau atidaryto konsolės lango (terminalo). AttachParentProcess - prie to, iš kurio programa paleista
	internal const int AttachParentProcess = -1;

	[DllImport("kernel32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool AttachConsole(int processId);
}
