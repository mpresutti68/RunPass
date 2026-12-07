using System.Collections.Generic;

namespace RunPass
{
    public class MyConfig
    {
        public int Testmode { get; set; } = 0;
        public string RTT_ID { get; set; }
        public int CodificaStampante { get; set; } = 850;
        public List<int> RvcCourseMng { get; set; } = new List<int>();
        public List<int> RvcMenu { get; set; } = new List<int>();
        public List<long> CambioCorsa { get; set; } = new List<long>();
        public long TM_SendOrder { get; set; }
        public long TM_SendOrderNoClose { get; set; }
        public int SubLevelNoPrice { get; set; } = 8;
        public List<long> Suite { get; set; } = new List<long>();
        public int VisualizzaMarciato { get; set; }
        public long Marciato { get; set; }
        public int ChiudiContoDopoMarcia { get; set; } = 0;
        public int VerbosityDisplay { get; set; } = 0;
        public int VerbosityLog { get; set; }
        public int DaysLog { get; set; } = 30;
        public int CorsaIniziale { get; set; } = 1;
        public int CorsaLimite { get; set; } = 5;
        public long OverPrintClass { get; set; }
        public Dictionary<int, string> AltreCorse { get; set; } = new Dictionary<int, string>();
        public Dictionary<int, long> PrintClass { get; set; } = new Dictionary<int, long>();
        public string Lbl_Marcia { get; set; }
        public int LunghNomeArticoli { get; set; } = 19;
        public int Riga_Intestazione_1 { get; set; } = 1;
        public int Riga_Intestazione_2 { get; set; } = 1;
        public int Riga_Intestazione_3 { get; set; } = 2;
        public int PrintVoid { get; set; } = 0;
        public int SequenceMode { get; set; } = 1;
        public int BloccaCorseChiuse { get; set; } = 1;
        public int PrimaCorsaMarciata { get; set; } = 1;

        public bool SeOrdineMarcia(long objnum)
        {
            return objnum == Marciato;
        }
    }
}
