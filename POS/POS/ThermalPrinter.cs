using System;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace POS
{
    public class ThermalPrinter
    {
        // ESC/POS commands
        private const byte ESC = 0x1B;
        private const byte LF = 0x0A;
        private const byte CR = 0x0D;
        private const byte HT = 0x09;
        private const byte FS = 0x1C;
        private const byte GS = 0x1D;

        private string printerName;

        public ThermalPrinter(string printerName)
        {
            this.printerName = printerName;
        }

        public void PrintBill(string billContent)
        {
            try
            {
                // Convert bill content to ESC/POS formatted commands
                byte[] commands = Encoding.ASCII.GetBytes(billContent);

                // Send to printer
                SendToPrinter(commands);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error printing bill: {ex.Message}");
            }
        }

        public void PrintFormattedBill(string header, string tableInfo, DateTime dateTime,
                                     string[] items, decimal total)
        {
            using (var ms = new MemoryStream())
            {
                // Initialize printer
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'@');

                // Center header
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'a');
                ms.WriteByte(1); // Center alignment

                // Header
                WriteText(ms, header);
                WriteText(ms, "");

                // Left align for table info
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'a');
                ms.WriteByte(0); // Left alignment

                WriteText(ms, $"Table: {tableInfo}");
                WriteText(ms, $"Date: {dateTime:yyyy-MM-dd HH:mm:ss}");
                WriteText(ms, new string('-', 32));

                // Items
                foreach (string item in items)
                {
                    WriteText(ms, item);
                }

                WriteText(ms, new string('-', 32));

                // Total (emphasized)
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'!');
                ms.WriteByte(16); // Double height
                WriteText(ms, $"TOTAL: ${total:F2}");
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'!');
                ms.WriteByte(0); // Normal size
                WriteText(ms, new string('=', 32));

                // Footer
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'a');
                ms.WriteByte(1); // Center alignment
                WriteText(ms, "Thank you! Visit Again!");

                // Cut paper
                ms.WriteByte(GS);
                ms.WriteByte((byte)'V');
                ms.WriteByte(66);
                ms.WriteByte(3);

                // Feed paper
                ms.WriteByte(ESC);
                ms.WriteByte((byte)'d');
                ms.WriteByte(1);

                SendToPrinter(ms.ToArray());
            }
        }

        private void WriteText(MemoryStream ms, string text)
        {
            byte[] textBytes = Encoding.ASCII.GetBytes(text);
            ms.Write(textBytes, 0, textBytes.Length);
            ms.WriteByte(LF);
        }

        private void SendToPrinter(byte[] data)
        {
            // For demonstration purposes, we'll save to a file
            // In a real application, you would send directly to the printer
            File.WriteAllBytes("receipt.bin", data);

            // Alternative method using PrintDocument for Windows printers
            /*
            PrintDocument pd = new PrintDocument();
            pd.PrinterSettings.PrinterName = printerName;
            pd.PrintPage += (sender, args) =>
            {
                // This approach works for regular Windows printers
                // but may not work optimally for thermal printers
                args.Graphics.DrawString(
                    Encoding.ASCII.GetString(data),
                    new Font("Courier New", 8),
                    Brushes.Black,
                    new PointF(0, 0)
                );
            };
            pd.Print();
            */
        }

        // Advanced method for direct printer communication
        public static class RawPrinterHelper
        {
            [DllImport("winspool.Drv", EntryPoint = "OpenPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

            [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool ClosePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterA", SetLastError = true, CharSet = CharSet.Ansi, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool StartDocPrinter(IntPtr hPrinter, int level, ref DOCINFOA di);

            [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool EndDocPrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool StartPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool EndPagePrinter(IntPtr hPrinter);

            [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
            public static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
            public struct DOCINFOA
            {
                [MarshalAs(UnmanagedType.LPStr)]
                public string pDocName;
                [MarshalAs(UnmanagedType.LPStr)]
                public string pOutputFile;
                [MarshalAs(UnmanagedType.LPStr)]
                public string pDataType;
            }

            public static bool SendBytesToPrinter(string szPrinterName, IntPtr pBytes, int dwCount)
            {
                int dwError = 0, dwWritten = 0;
                IntPtr hPrinter = new IntPtr(0);

                DOCINFOA di = new DOCINFOA();
                di.pDocName = "My C#.NET RAW Document";
                di.pDataType = "RAW";

                // Open the printer.
                if (OpenPrinter(szPrinterName.Normalize(), out hPrinter, IntPtr.Zero))
                {
                    // Start a document.
                    if (StartDocPrinter(hPrinter, 1, ref di))
                    {
                        // Start a page.
                        if (StartPagePrinter(hPrinter))
                        {
                            // Write your bytes.
                            bool bSuccess = WritePrinter(hPrinter, pBytes, dwCount, out dwWritten);
                            EndPagePrinter(hPrinter);
                        }
                        EndDocPrinter(hPrinter);
                    }
                    ClosePrinter(hPrinter);
                }

                return true;
            }

            public static bool SendStringToPrinter(string szPrinterName, string szString)
            {
                IntPtr pBytes;
                int dwCount;

                // How many characters are in the string?
                dwCount = szString.Length;

                // Assume that the printer is expecting ANSI text and convert
                // the string to ANSI
                pBytes = Marshal.StringToCoTaskMemAnsi(szString);

                // Send the converted ANSI string to the printer.
                SendBytesToPrinter(szPrinterName, pBytes, dwCount);
                Marshal.FreeCoTaskMem(pBytes);
                return true;
            }
        }
    }
}