using System.Collections.Generic;

namespace RunPass
{
    public static class EscPos
    {
        // --- STILE TESTO ---
        public static readonly byte[] TextNormal = { 0x1D, 0x21, 0x00 };
        public static readonly byte[] TextDoubleSize = { 0x1D, 0x21, 0x11 };
        public static readonly byte[] TextDoubleHeight = { 0x1D, 0x21, 0x01 };
        public static readonly byte[] TextDoubleWidth = { 0x1D, 0x21, 0x10 };
        public static readonly byte[] TextTripleSize = { 0x1D, 0x21, 0x22 };

        public static readonly byte[] AlignLeft = { 0x1B, 0x61, 0x00 };
        public static readonly byte[] AlignCenter = { 0x1B, 0x61, 0x01 };
        public static readonly byte[] AlignRight = { 0x1B, 0x61, 0x02 };

        public static readonly byte[] NoUnderline = { 0x1B, 0x2D, 0x00 };
        public static readonly byte[] Underline1 = { 0x1B, 0x2D, 0x01 };
        public static readonly byte[] Underline2 = { 0x1B, 0x2D, 0x02 };

        public static readonly byte[] NoColorInv = { 0x1D, 0x42, 0x00 };
        public static readonly byte[] ColorInv = { 0x1D, 0x42, 0x01 };

        public static readonly byte[] TextBoldOff = { 0x1B, 0x45, 0x00 };
        public static readonly byte[] TextBoldOn = { 0x1B, 0x45, 0x01 };

        // ----- TABULAZIONI ------
        public static readonly byte[] Tab = { 0x09 };

        public static byte[] SetTabs(params byte[] columns)
        {
            var command = new List<byte> { 0x1B, 0x44 };
            command.AddRange(columns);
            command.Add(0x00);
            return command.ToArray();
        }

        // --- AZIONI ---
        public static readonly byte[] Initialize = { 0x1B, 0x40 };
        public static readonly byte[] impostaCodePage850 = { 27, 116, 2 };
        public static readonly byte[] PartCutPaper = { 0x1D, 0x56, 0x31 };
        public static readonly byte[] LineFeed = { 0x1B, 0x64, 1 };
        public static readonly byte[] LineFeed2 = { 0x1B, 0x64, 2 };
        public static readonly byte[] LineFeed3 = { 0x1B, 0x64, 3 };
        public static readonly byte[] LineFeed4 = { 0x1B, 0x64, 4 };
        public static readonly byte[] LineFeed5 = { 0x1B, 0x64, 5 };

        // --- LOGHI ---
        public static readonly byte[] PrintLogo1 = { 0x1C, 0x70, 0x01, 0x00 };

        public static byte[] GetFeedLines(byte lines)
        {
            return new byte[] { 0x1B, 0x64, lines };
        }
    }
}
