using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RunPass
{
    public class ComandaFormatter
    {
        private readonly MyConfig _config;
        private readonly Encoding _codificaStampante;
        private readonly OrderDeviceCache _deviceCache;

        public ComandaFormatter(MyConfig config, Encoding codificaStampante, OrderDeviceCache deviceCache)
        {
            _config = config;
            _codificaStampante = codificaStampante;
            _deviceCache = deviceCache;
        }

        public List<byte> Comanda_OD_100_00(
            OrderDeviceCache.OrderDeviceInfo device,
            DatiComanda datiComanda,
            Dictionary<int, List<MenuItemPrint>> listaArticoli,
            Dictionary<int, string> corse,
            GestioneCorse gestioneCorse,
            int copia = 1)
        {
            var payload = new List<byte>();
            payload.AddRange(EscPos.Initialize);
            payload.AddRange(EscPos.impostaCodePage850);
            payload.AddRange(EscPos.AlignCenter);

            payload.AddRange(Header_000(int.Parse(device.OrdDvcIndex), datiComanda, copia, device.NumeroCopie));
            payload.AddRange(Corpo_000(listaArticoli, device, corse, gestioneCorse));
            payload.AddRange(Footer_000(datiComanda));

            payload.AddRange(EscPos.LineFeed4);
            payload.AddRange(EscPos.PartCutPaper);

            return payload;
        }

        public List<byte> Comanda_MA_100_00(
            int odIndex,
            DatiComanda datiComanda,
            Dictionary<int, List<MenuItemPrint>> listeArticoli)
        {
            var payload = new List<byte>();
            payload.AddRange(EscPos.Initialize);
            payload.AddRange(EscPos.impostaCodePage850);
            payload.AddRange(EscPos.AlignCenter);

            payload.AddRange(Header_000(odIndex, datiComanda));
            payload.AddRange(Marcia_000(listeArticoli, odIndex));
            payload.AddRange(Footer_000(datiComanda));

            payload.AddRange(EscPos.LineFeed3);
            payload.AddRange(EscPos.PartCutPaper);

            return payload;
        }

        public List<byte> Header_000(int odIndex, DatiComanda datiComanda, int copia = 1, int numcopie = 1)
        {
            var intestazione = new List<byte>();
            string riga = string.Empty;

            intestazione.AddRange(EscPos.TextDoubleHeight);
            if (numcopie > 1)
            {
                riga = $"Copia {copia} di {numcopie}\r\n";
            }
            intestazione.AddRange(_codificaStampante.GetBytes(riga));

            var dev = _deviceCache.GetDevice(odIndex);
            string nomeDevice = dev != null ? dev.NomeOrderDevice : $"OD {odIndex}";
            intestazione.AddRange(EscPos.TextDoubleSize);
            riga = $"=== {nomeDevice} ===\r\n\r\n";
            intestazione.AddRange(_codificaStampante.GetBytes(riga));

            intestazione.AddRange(EscPos.TextDoubleSize);
            intestazione.AddRange(_codificaStampante.GetBytes(datiComanda.Rvc_name ?? string.Empty));

            intestazione.AddRange(EscPos.TextTripleSize);
            intestazione.AddRange(EscPos.TextBoldOn);
            riga = !string.IsNullOrEmpty(datiComanda.Tavolo)
                ? $"\r\nTav. {datiComanda.Tavolo}\r\n"
                : $"\r\nCheck {datiComanda.CheckNumber} \r\n";
            intestazione.AddRange(_codificaStampante.GetBytes(riga));

            intestazione.AddRange(EscPos.TextDoubleSize);
            if (!string.IsNullOrEmpty(datiComanda.CheckID))
            {
                intestazione.AddRange(_codificaStampante.GetBytes($"{datiComanda.CheckID}\r\n"));
            }

            intestazione.AddRange(EscPos.TextDoubleSize);
            intestazione.AddRange(EscPos.TextBoldOff);
            intestazione.AddRange(_codificaStampante.GetBytes($"Num.Guest {datiComanda.NumbGuest}\r\n"));

            intestazione.AddRange(EscPos.TextDoubleSize);
            intestazione.AddRange(EscPos.TextBoldOff);
            intestazione.AddRange(_codificaStampante.GetBytes("-------------------\r\n"));

            return intestazione;
        }

        public List<byte> Corpo_000(
            Dictionary<int, List<MenuItemPrint>> listaArticoli,
            OrderDeviceCache.OrderDeviceInfo device,
            Dictionary<int, string> corse,
            GestioneCorse gestioneCorse)
        {
            var corpo = new List<byte>();
            if (listaArticoli == null) return corpo;

            bool printSecond = device.PrintSecondaryItems;

            foreach (var kvp in listaArticoli.OrderBy(k => k.Key))
            {
                int numCorsa = kvp.Key;
                List<MenuItemPrint> articoliCorsa = kvp.Value;
                if (articoliCorsa == null || articoliCorsa.Count == 0) continue;

                int odsecondaria = 0;
                string nomeCorsa = corse != null && corse.TryGetValue(numCorsa, out string valCorsa)
                    ? valCorsa
                    : $"Corsa {numCorsa}";

                corpo.AddRange(EscPos.AlignCenter);
                if (gestioneCorse.SeImmediata(numCorsa))
                {
                    corpo.AddRange(EscPos.TextNormal);
                    corpo.AddRange(EscPos.NoColorInv);
                    corpo.AddRange(_codificaStampante.GetBytes($"\r\n{nomeCorsa}\r\n\r\n"));
                }
                else
                {
                    corpo.AddRange(EscPos.TextDoubleHeight);
                    corpo.AddRange(EscPos.ColorInv);
                    corpo.AddRange(_codificaStampante.GetBytes($"\r\nSegue {nomeCorsa}\r\n\r\n"));
                }

                foreach (MenuItemPrint articolo in articoliCorsa)
                {
                    if (articolo.Primario)
                    {
                        if (!articolo.IsVoid)
                        {
                            AppendArticoloPrimario(corpo, articolo, includeWeight: true, invertColors: false);
                            AppendCondimenti(corpo, articolo.Condiments, newlineBetweenNameAndRef: true);
                        }
                        else if (!ShouldSkipVoidPrint(numCorsa, gestioneCorse))
                        {
                            AppendArticoloPrimario(corpo, articolo, includeWeight: false, invertColors: true);
                        }
                    }
                    else
                    {
                        var secDev = _deviceCache.GetDevice(articolo.ODIndex);
                        if (printSecond && secDev != null && secDev.SendSencodaryItems)
                        {
                            if (articolo.ODIndex > odsecondaria)
                            {
                                AppendSecondaryHeader(corpo, secDev.NomeOrderDevice);
                                odsecondaria = articolo.ODIndex;
                            }
                            AppendArticoloSecondario(corpo, articolo);
                        }
                    }
                }
            }
            return corpo;
        }

        public List<byte> Marcia_000(Dictionary<int, List<MenuItemPrint>> listeArticoli, int odNumb)
        {
            var marcia = new List<byte>();
            if (listeArticoli == null || !listeArticoli.TryGetValue(odNumb, out var listaArticoli) || listaArticoli.Count == 0)
            {
                return marcia;
            }

            int corsaNum = listaArticoli[0].Numcorsa;
            string numcorsa = corsaNum > 14 && _config.AltreCorse.TryGetValue(corsaNum, out string altNome)
                ? altNome
                : corsaNum.ToString();

            marcia.AddRange(EscPos.AlignCenter);
            marcia.AddRange(EscPos.TextTripleSize);
            marcia.AddRange(EscPos.NoColorInv);
            marcia.AddRange(_codificaStampante.GetBytes($"\r\n{_config.Lbl_Marcia} {numcorsa}\r\n"));

            foreach (MenuItemPrint articolo in listaArticoli)
            {
                AppendArticoloPrimario(marcia, articolo, includeWeight: false, invertColors: false);
                AppendCondimenti(marcia, articolo.Condiments, newlineBetweenNameAndRef: false);
            }

            var mainDev = _deviceCache.GetDevice(odNumb);
            if (mainDev != null && mainDev.PrintSecondaryItems)
            {
                foreach (int odSecNum in listeArticoli.Keys)
                {
                    var secDev = _deviceCache.GetDevice(odSecNum);
                    if (odSecNum != odNumb && secDev != null && secDev.PrintSecondaryItems)
                    {
                        AppendSecondaryHeader(marcia, secDev.NomeOrderDevice);
                        foreach (MenuItemPrint articolo in listeArticoli[odSecNum])
                        {
                            AppendArticoloSecondario(marcia, articolo);
                        }
                    }
                }
            }
            return marcia;
        }

        public List<byte> Footer_000(DatiComanda datiComanda)
        {
            var footer = new List<byte>();
            footer.AddRange(EscPos.AlignCenter);
            footer.AddRange(EscPos.TextDoubleSize);
            footer.AddRange(EscPos.NoColorInv);
            footer.AddRange(_codificaStampante.GetBytes("-------------------\r\n"));

            footer.AddRange(EscPos.TextNormal);
            footer.AddRange(EscPos.AlignLeft);
            footer.AddRange(_codificaStampante.GetBytes($"{datiComanda.Utente} - {DateTime.Now} - {datiComanda.WSName}\r\n"));

            return footer;
        }

        private bool ShouldSkipVoidPrint(int numCorsa, GestioneCorse gestioneCorse)
        {
            return (_config.PrintVoid == 3)
                || (_config.PrintVoid == 2 && gestioneCorse.SeCorsaChiusa(numCorsa))
                || (_config.PrintVoid == 1 && !gestioneCorse.SeImmediata(numCorsa));
        }

        private string TroncaTesto(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return string.Empty;
            int maxLen = _config.LunghNomeArticoli;
            if (maxLen > 1 && testo.Length > maxLen)
            {
                return $"{testo.Substring(0, maxLen - 1)}.";
            }
            return testo;
        }

        private void AppendArticoloPrimario(List<byte> buffer, MenuItemPrint articolo, bool includeWeight, bool invertColors)
        {
            buffer.AddRange(EscPos.AlignLeft);
            buffer.AddRange(EscPos.TextDoubleSize);
            buffer.AddRange(invertColors ? EscPos.ColorInv : EscPos.NoColorInv);

            string nome = articolo.Nome ?? string.Empty;
            string reference = articolo.Reference ?? string.Empty;
            string artprint = TroncaTesto(nome);
            string refprint = TroncaTesto(reference);

            var art = new StringBuilder();
            art.Append(articolo.Quant);
            art.Append(" ");
            if ((nome == string.Empty || nome.StartsWith("#")) && reference != string.Empty)
                art.Append(refprint);
            else
                art.Append(artprint);
            art.Append("\r\n");

            if (nome != string.Empty && reference != string.Empty)
            {
                art.Append("  ");
                art.Append(reference);
                art.Append("\r\n");
            }
            if (includeWeight && !string.IsNullOrEmpty(articolo.Peso))
            {
                art.Append("  Peso: ");
                art.Append(articolo.Peso);
                art.Append("\r\n");
            }

            buffer.AddRange(_codificaStampante.GetBytes(art.ToString()));
        }

        private void AppendCondimenti(List<byte> buffer, List<CondimentPrint> condiments, bool newlineBetweenNameAndRef)
        {
            if (condiments == null) return;

            foreach (CondimentPrint condimento in condiments)
            {
                buffer.AddRange(EscPos.AlignLeft);
                buffer.AddRange(EscPos.TextDoubleHeight);

                string nome = condimento.Nome ?? string.Empty;
                string reference = condimento.Reference ?? string.Empty;
                var cond = new StringBuilder("     ");
                if (condimento.Quant != "1")
                {
                    cond.Append(condimento.Quant);
                    cond.Append(" ");
                }

                if ((nome == string.Empty || nome.StartsWith("#")) && reference != string.Empty)
                    cond.Append(reference);
                else
                    cond.Append(nome);

                if (!(nome == string.Empty || nome.StartsWith("#")) && reference != string.Empty)
                {
                    cond.Append(newlineBetweenNameAndRef ? "\r\n     " : "     ");
                    cond.Append(reference);
                }

                buffer.AddRange(_codificaStampante.GetBytes(cond.ToString()));
                buffer.AddRange(EscPos.NoUnderline);
                buffer.AddRange(_codificaStampante.GetBytes("\r\n"));
            }
        }

        private void AppendSecondaryHeader(List<byte> buffer, string nomeOrderDevice)
        {
            buffer.AddRange(EscPos.AlignLeft);
            buffer.AddRange(EscPos.TextNormal);
            buffer.AddRange(EscPos.TextBoldOn);
            buffer.AddRange(_codificaStampante.GetBytes($"\r\nDa {nomeOrderDevice}\r\n"));
        }

        private void AppendArticoloSecondario(List<byte> buffer, MenuItemPrint articolo)
        {
            buffer.AddRange(EscPos.TextNormal);
            buffer.AddRange(EscPos.TextBoldOff);

            string nome = articolo.Nome ?? string.Empty;
            string reference = articolo.Reference ?? string.Empty;
            string artprint = TroncaTesto(nome);
            string refprint = TroncaTesto(reference);

            var art = new StringBuilder();
            art.Append(articolo.Quant);
            art.Append(" ");
            if ((nome == string.Empty || nome.StartsWith("#")) && reference != string.Empty)
                art.Append(refprint);
            else
                art.Append(artprint);
            art.Append("\r\n");

            buffer.AddRange(_codificaStampante.GetBytes(art.ToString()));
        }

        public static Dictionary<int, Dictionary<int, List<MenuItemPrint>>> RaggruppaArticoliComanda(
            IEnumerable<MenuItemPrint> items)
        {
            var risultato = new Dictionary<int, Dictionary<int, List<MenuItemPrint>>>();
            if (items == null) return risultato;

            var espansiList = items
                .Where(x => x != null && !x.Inviato && x.OrderDevices != null && x.OrderDevices.Count > 0)
                .SelectMany(item => item.OrderDevices.Distinct().Select(od => new MenuItemPrint
                {
                    Miobjnum = item.Miobjnum,
                    Quant = item.Quant,
                    Nome = item.Nome,
                    Reference = item.Reference,
                    Prezzo = item.Prezzo,
                    Peso = item.Peso,
                    Numcorsa = item.Numcorsa,
                    Corsa = item.Corsa ?? string.Empty,
                    Seat = item.Seat,
                    ODIndex = od,
                    OrderDevices = item.OrderDevices,
                    IsVoid = item.IsVoid,
                    Primario = item.Primario,
                    Condiments = item.Condiments,
                    Inviato = item.Inviato
                }))
                .ToList();

            var tuttiOdIndex = espansiList
                .Select(x => x.ODIndex)
                .Distinct()
                .OrderBy(od => od);

            var gruppiPerCorsa = espansiList
                .GroupBy(x => x.Numcorsa)
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (int odIndex in tuttiOdIndex)
            {
                var dizionarioCorse = new Dictionary<int, List<MenuItemPrint>>();

                foreach (var kvpCorsa in gruppiPerCorsa)
                {
                    int numCorsa = kvpCorsa.Key;
                    List<MenuItemPrint> itemsDellaCorsa = kvpCorsa.Value;

                    if (!itemsDellaCorsa.Any(x => x.ODIndex == odIndex)) continue;

                    dizionarioCorse[numCorsa] = itemsDellaCorsa
                        .OrderBy(x => x.ODIndex == odIndex ? 0 : 1)
                        .ThenBy(x => x.ODIndex)
                        .Select(src => new MenuItemPrint
                        {
                            Miobjnum = src.Miobjnum,
                            Quant = src.Quant,
                            Nome = src.Nome,
                            Reference = src.Reference,
                            Prezzo = src.Prezzo,
                            Peso = src.Peso,
                            Numcorsa = src.Numcorsa,
                            Corsa = src.Corsa,
                            Seat = src.Seat,
                            ODIndex = src.ODIndex,
                            OrderDevices = src.OrderDevices,
                            IsVoid = src.IsVoid,
                            Primario = src.ODIndex == odIndex,
                            Condiments = src.Condiments,
                            Inviato = src.Inviato
                        })
                        .ToList();
                }

                risultato[odIndex] = dizionarioCorse;
            }

            return risultato;
        }
    }
}
