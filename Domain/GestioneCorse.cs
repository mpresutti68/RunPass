using System;
using System.Collections.Generic;
using System.Linq;
using Micros.PosCore.Extensibility.Ops;

namespace RunPass
{
    public class AggiornaDatiComandaEventArgs : EventArgs
    {
    }

    public class AggiungiMarciatoArgs : EventArgs
    {
        public int Corsadamarciare { get; }

        public AggiungiMarciatoArgs(int corsa)
        {
            Corsadamarciare = corsa;
        }
    }

    public class GestioneCorse
    {
        private readonly RunPassLogic corsaManager;
        public int Corsainiziale { get; private set; }
        public int Corsalimite { get; private set; }
        public int Corsaattuale { get; private set; }
        public HashSet<int> Corsemarciate { get; private set; }
        public Dictionary<int, (List<int> Articoli, bool InviataStampa)> Corseattuali { get; private set; }
        public Dictionary<int, string> Altrecorse { get; private set; }
        public event EventHandler AggiornaDatiComanda;
        public event EventHandler AggiungMarciato;
        public bool Inviatastampa { get; private set; } = false;
        public bool GestioneSequenziale { get; set; } = true;

        public GestioneCorse(int corsainiz, int corsalim, Dictionary<int, string> paraltrecorse, RunPassLogic rpl, bool gestsequen = true)
        {
            Altrecorse = paraltrecorse ?? new Dictionary<int, string>();
            Corsemarciate = new HashSet<int>();
            Corseattuali = new Dictionary<int, (List<int> Articoli, bool InviataStampa)>();
            Corsainiziale = corsainiz;
            Corsalimite = corsalim;
            Corsaattuale = corsainiz;
            corsaManager = rpl;
            GestioneSequenziale = gestsequen;
        }

        protected virtual void OnAggiornaDatiComanda()
        {
            AggiornaDatiComanda?.Invoke(this, EventArgs.Empty);
        }

        protected virtual void OnAggiungMarciato(AggiungiMarciatoArgs e)
        {
            AggiungMarciato?.Invoke(this, e);
        }

        private enum TipoCorsaEnum
        {
            NoCourse = 0,
            Base = 1,
            AltraCorsa = 2,
            NonGestita = 3
        }

        private TipoCorsaEnum TipoCorsa(int corsa)
        {
            if (corsa == 0) return TipoCorsaEnum.NoCourse;
            if (corsa >= Corsainiziale && corsa <= Corsalimite) return TipoCorsaEnum.Base;
            if ((corsa > 0 && corsa < Corsainiziale) || (corsa >= Corsalimite && corsa < 20)) return TipoCorsaEnum.AltraCorsa;
            return TipoCorsaEnum.NonGestita;
        }

        private bool SePrimaCorsa()
        {
            return !Corseattuali.Keys.Any(idCorsa => SeCorsaIterabile(idCorsa)) && !Corsemarciate.Any();
        }

        private void ImpostaCorsa(bool aggDatiComanda = true)
        {
            Corsaattuale = UltimaCorsaMarciata() > 0 ? UltimaCorsaMarciata() : Corsainiziale;
            if (aggDatiComanda) OnAggiornaDatiComanda();
        }

        public string OttieniStringaMarciate()
        {
            if (Corsemarciate == null || Corsemarciate.Count == 0)
            {
                return "Nessuna Marciata";
            }

            if (SeTutteMarciate() && SeCorsaUsata(Corsaattuale))
            {
                return "Tutte Marciate";
            }

            var valoriModificati = Corsemarciate.Select(v =>
            {
                if (TipoCorsa(v) == TipoCorsaEnum.AltraCorsa) return NomeAltraCorsa(v);
                return v.ToString();
            });

            return $"Marciate: {string.Join(", ", valoriModificati)}";
        }

        private string NomeAltraCorsa(int numeroCorsa)
        {
            return Altrecorse.TryGetValue(numeroCorsa, out string nome) ? nome : string.Empty;
        }

        public bool SeCorsaChiusa(int corsa)
        {
            if (!GestioneSequenziale) return false;
            var corseUsate = Corseattuali.Keys
                .Concat(Corsemarciate)
                .Distinct()
                .OrderBy(id => id)
                .ToList();
            int index = corseUsate.IndexOf(corsa);
            if (index == -1 || index == corseUsate.Count - 1) return false;
            int successivaUsata = corseUsate[index + 1];
            return Corsemarciate.Contains(corsa) && Corsemarciate.Contains(successivaUsata);
        }

        public bool SePrimaCorsaMarciabile()
        {
            return !Corseattuali.Keys.Any(idCorsa => SeCorsaMarciabile(idCorsa)) && !Corsemarciate.Any();
        }

        public bool SeTutteMarciate()
        {
            HashSet<int> corseusate = Corseattuali.Keys.Where(k => SeCorsaMarciabile(k)).ToHashSet();
            return corseusate.IsSubsetOf(Corsemarciate);
        }

        public bool SeCorsaMarciabile(int corsa)
        {
            return TipoCorsa(corsa) == TipoCorsaEnum.Base || TipoCorsa(corsa) == TipoCorsaEnum.AltraCorsa;
        }

        public bool SeCorsaIterabile(int corsa)
        {
            return TipoCorsa(corsa) == TipoCorsaEnum.Base;
        }

        public bool SeCorsaUsabile(int corsa)
        {
            return TipoCorsa(corsa) == TipoCorsaEnum.Base || TipoCorsa(corsa) == TipoCorsaEnum.AltraCorsa;
        }

        public bool SeCorsaNonGestita(int corsa)
        {
            return TipoCorsa(corsa) == TipoCorsaEnum.NonGestita;
        }

        public int UltimaCorsaMarciataGlobale()
        {
            if (!Corsemarciate.Any()) return 0;
            return Corsemarciate.Where(c => SeCorsaUsabile(c)).DefaultIfEmpty(0).Max();
        }

        public int UltimaCorsaMarciata()
        {
            var corseIterabili = Corsemarciate.Where(c => SeCorsaIterabile(c)).ToList();
            if (!corseIterabili.Any()) return 0;
            return corseIterabili.Max();
        }

        public bool SeCorsaUsata(int corsa) => Corseattuali.ContainsKey(corsa);
        public bool SeCorsaMarciata(int corsa) => Corsemarciate.Contains(corsa);
        public int CorsaAttuale() => Corsaattuale;

        public bool SeImmediata(int corsa)
        {
            return SeCorsaMarciata(corsa) || SePrimaCorsa() || SeCorsaNonGestita(corsa);
        }

        public bool SeCorsaAggiuntaAComandaFinita(int corsa)
        {
            return SeTutteMarciate() && SeCorsaMarciabile(corsa) && !SeCorsaUsata(corsa) && !SePrimaCorsa();
        }

        public int NextMarcia()
        {
            int[] chiaviFiltrate = Corseattuali
                .Where(kvp => SeCorsaMarciabile(kvp.Key))
                .Select(kvp => kvp.Key)
                .ToArray();
            return corsaManager.EseguiTPNM(Corsemarciate.ToArray(), chiaviFiltrate);
        }

        public List<(string Tipo, string Testo)> Intestazione()
        {
            var intestazione = new List<(string Tipo, string Testo)>
            {
                ("", TestoMessaggio($"Corsa {CorsaAttuale()}", 40)),
                ("", TestoMessaggio(OttieniStringaMarciate(), 40))
            };
            bool immediata = SeImmediata(CorsaAttuale());
            string tipo = immediata ? "3" : "2";
            string testo = immediata ? "Immediata" : "A Seguire";
            intestazione.Add((tipo, TestoMessaggio(testo, 40)));
            return intestazione;
        }

        public string DatiIntestazione()
        {
            return string.Join(",", Corsemarciate);
        }

        public bool SeCorsaInviata(int corsa)
        {
            if (Corseattuali.TryGetValue(corsa, out var datiCorsa))
            {
                return datiCorsa.InviataStampa;
            }
            return false;
        }

        public void AggiornaCorse(IEnumerable<CheckDetailItem> details)
        {
            Corseattuali.Clear();
            if (details == null) return;

            foreach (CheckDetailItem detail in details)
            {
                if (detail is OpsMenuItemDetail menuItem)
                {
                    int corsa = menuItem.KdsCourseNum;
                    int link = menuItem.DetailLink;
                    bool seInviato = menuItem.DetailPostingTime.Year > 1;

                    if (!Corseattuali.TryGetValue(corsa, out var datiCorsa))
                    {
                        datiCorsa = (new List<int>(), seInviato);
                        Corseattuali[corsa] = datiCorsa;
                    }
                    datiCorsa.Articoli.Add(link);
                }
            }
        }

        public void SetCorseMarciate(string stringaDati, bool aggDatiComanda = true)
        {
            var nuoveCorseMarciate = new HashSet<int>();
            if (!string.IsNullOrEmpty(stringaDati))
            {
                foreach (string token in stringaDati.Split(','))
                {
                    if (int.TryParse(token, out int val))
                    {
                        nuoveCorseMarciate.Add(val);
                    }
                }
            }
            Corsemarciate = nuoveCorseMarciate;
            Corsemarciate.RemoveWhere(c => !SeCorsaMarciabile(c));
            ImpostaCorsa(aggDatiComanda);
        }

        public void SetCorsa(int corsa)
        {
            if (SeCorsaIterabile(corsa))
            {
                Corsaattuale = corsa;
                OnAggiornaDatiComanda();
            }
        }

        public void NextCorsa()
        {
            int[] chiaviFiltrate = Corseattuali
                .Where(kvp => SeCorsaMarciabile(kvp.Key))
                .Select(kvp => kvp.Key)
                .ToArray();
            Corsaattuale = corsaManager.EseguiCCS(Corsainiziale, Corsalimite, Corsaattuale, Corsemarciate.ToArray(), chiaviFiltrate);
            OnAggiornaDatiComanda();
        }

        public void AddMarciata(int corsa)
        {
            if (SeCorsaMarciabile(corsa))
            {
                Corsemarciate.Add(corsa);
                OnAggiungMarciato(new AggiungiMarciatoArgs(corsa));
                OnAggiornaDatiComanda();
            }
        }

        public void RemoveMarciata(int corsa)
        {
            Corsemarciate.Remove(corsa);
        }

        public void Stampata()
        {
            Inviatastampa = true;
        }

        private string TestoMessaggio(string input, int lunghezzaTotale)
        {
            string safeInput = input ?? string.Empty;
            int lunglati = (lunghezzaTotale - safeInput.Length) / 2;
            int padding = Math.Max(0, lunglati - 1);
            string spazi = new string(' ', padding);
            return $"-{spazi}{safeInput}{spazi}-";
        }
    }
}
