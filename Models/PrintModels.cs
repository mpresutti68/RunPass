using System.Collections.Generic;

namespace RunPass
{
    public class PrinterStatus
    {
        public bool IsOnline { get; set; }
        public bool HasPaper { get; set; }
        public bool IsCoverOpen { get; set; }
        public bool IsReady => IsOnline && HasPaper && !IsCoverOpen;
    }

    public class CondimentPrint
    {
        public string Quant { get; set; }
        public string Nome { get; set; }
        public string Reference { get; set; }
        public string Prezzo { get; set; }
        public string Peso { get; set; }
    }

    public class MenuItemPrint
    {
        public long Miobjnum { get; set; }
        public string Quant { get; set; }
        public string Nome { get; set; }
        public string Reference { get; set; }
        public string Prezzo { get; set; }
        public string Peso { get; set; }
        public int Numcorsa { get; set; }
        public string Corsa { get; set; }
        public string Seat { get; set; }
        public int ODIndex { get; set; }
        public List<int> OrderDevices { get; set; }
        public bool IsVoid { get; set; }
        public bool Primario { get; set; } = true;
        public List<CondimentPrint> Condiments { get; set; }
        public bool Inviato { get; set; }
    }

    public class DatiComanda
    {
        public string Tavolo { get; set; }
        public string CheckNumber { get; set; }
        public string Utente { get; set; }
        public string CheckID { get; set; }
        public string Rvc_name { get; set; }
        public int MarciaCorrente { get; set; }
        public int NumbGuest { get; set; }
        public string WSName { get; set; }
    }
}
