using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Reflection;
using System.Text;
using Micros.Ops;
using Micros.Ops.Extensibility;
using Micros.PosCore.Extensibility;
using Micros.PosCore.Extensibility.Ops;
using Newtonsoft.Json;

namespace RunPass
{
    [Export(typeof(OpsExtensibilityApplication))]
    public partial class Application : OpsExtensibilityApplication
    {
        private RunPassLogic rpl;
        private readonly Ambiente ambiente = new Ambiente();
        private MyConfig _config;
        private List<MenuTemplate> _listaMenu;
        private OrderDeviceCache _device;
        private GestioneCorse _gestioneCorse;
        private Encoding _codificaStampante;

        [ImportingConstructor]
        public Application(IExecutionContext context)
            : base(context)
        {
            this.OpsSignInEvent += GestSignIn;
            this.OpsBeginCheckEvent += GestNewCheck;
            this.OpsPickUpCheckEvent += GestPickupCheck;
            this.OpsMiEvent += GestNewItem;
            this.OpsCustomOrderDeviceEventArgs += GestOpsCustomOrderDeviceEventArgs;
            this.OpsInitEvent += GestInitEvent;
            this.OpsMiVoidPreviewEvent += GestVoidItem;
            this.OpsFinalTenderEvent += GestFinalTender;
            this.OpsChangeServingPeriodEvent += GestChangeServingPeriodEvent;
        }

        internal void DisposeResources()
        {
            rpl?.Dispose();
            rpl = null;
        }

        private string LeggiLaMiaVariabile(string chiaveDaCercare)
        {
            if (OpsContext.Check == null) return null;

            var risultati = OpsContext.Check.ExtensibilityDetail.Find(this.ApplicationName, chiaveDaCercare);
            if (risultati != null && risultati.Count > 0)
            {
                try
                {
                    dynamic miaVariabile = risultati[0];
                    return miaVariabile.StringData;
                }
                catch (Exception)
                {
                    return null;
                }
            }
            return null;
        }

        private bool VerExtension()
        {
            if (!ambiente.Ee)
            {
                OpsContext.ShowMessage(MessageSow("Estensione Disabilitata"));
                MyLog.Warn("6AE16586 - Estensione Disabilitata");
            }
            return ambiente.Ee;
        }

        private bool VerCourseMng()
        {
            if (!ambiente.Ce)
            {
                MyLog.Debug("B995B0B1 - Course Management non Attiva");
            }
            return ambiente.Ce;
        }

        private bool VerMenuItem()
        {
            if (!ambiente.Me)
            {
                MyLog.Debug("FC569513 - Gestione Menu non Attiva");
            }
            return ambiente.Me;
        }

        private bool VerSequenceMode()
        {
            if (_config.SequenceMode == 0)
            {
                MyLog.Debug("FC567713 - Gestione Sequenziale non Attiva");
            }
            return _config.SequenceMode != 0;
        }

        private EventProcessingInstruction GestFinalTender(object sender, OpsTmedEventArgs args)
        {
            if (!VerExtension()) return EventProcessingInstruction.Continue;
            if (!VerCourseMng()) return EventProcessingInstruction.Continue;

            MyLog.Debug("OpsFinalTenderEvent");
            EseguiSalvaCheck(0);
            return EventProcessingInstruction.Continue;
        }

        private EventProcessingInstruction GestChangeServingPeriodEvent(object sender, OpsChangeServingPeriodEventArgs args)
        {
            if (!VerExtension()) return EventProcessingInstruction.Continue;

            MyLog.Debug("EventChangeServingPeriod");
            if (ambiente.ActualRvc != OpsContext.RvcID)
            {
                ambiente.Ce = _config.RvcCourseMng.Contains(OpsContext.RvcNumber);
                ambiente.Me = _config.RvcMenu.Contains(OpsContext.RvcNumber) && _config.Suite.Count > 0;
                if (ambiente.Ce) LoadDevice();
                ambiente.ActualRvc = OpsContext.RvcID;
            }
            return EventProcessingInstruction.Continue;
        }

        private EventProcessingInstruction GestVoidItem(object sender, OpsMenuItemEventArgs args)
        {
            if (!VerExtension()) return EventProcessingInstruction.Continue;

            MyLog.Debug("OpsMiCancelledVoidEvent");
            if (args.VoidReason == OpsVoidReason.CancelTransaction) return EventProcessingInstruction.Continue;
            if (args.VoidReason == OpsVoidReason.VoidCheck) return EventProcessingInstruction.Continue;

            var rigaTrovata = OpsContext.CheckDetail.FirstOrDefault(r => r.DetailLink == args.VoidDetailLink);
            if (rigaTrovata == null) return EventProcessingInstruction.Continue;

            bool seLblMarciato = _config.SeOrdineMarcia(args.MiMaster.ObjectNumber);
            bool seInviato = rigaTrovata.DetailPostingTime.Year > 1;
            int corsaArticolo = ((OpsMenuItemDetail)rigaTrovata).KdsCourseNum;
            if (seLblMarciato)
            {
                if (seInviato)
                {
                    OpsContext.ShowMessage("Marciato già inviato");
                    return EventProcessingInstruction.AbortEvent;
                }
                _gestioneCorse.RemoveMarciata(corsaArticolo);
            }
            _gestioneCorse.AggiornaCorse(OpsContext.CheckDetail);
            AggiornaTitoli();
            return EventProcessingInstruction.Continue;
        }

        private EventProcessingInstruction GestInitEvent(object sender, OpsInitEventArgs args)
        {
            MyLog.Info("Estensione RunPass avviata con successo.");

            if (_config is null)
            {
                string json = DataStore.ReadExtensionApplicationContentTextByNameKey(OpsContext.RvcID, ApplicationName, "Config");
                _config = JsonConvert.DeserializeObject<MyConfig>(json);
                MyLog.UpdateVerbosity(_config.VerbosityLog);
                MyLog.PurgeOldLogs(_config.DaysLog);
            }

            _codificaStampante = Encoding.GetEncoding(_config.CodificaStampante);

            MyLog.Debug("OpsInitEvent");
            MyLog.Debug($"Versione Assembly {Assembly.GetExecutingAssembly().GetName().Version}");

            rpl?.Dispose();
            rpl = new RunPassLogic(_config.RTT_ID.ToString(), OpsContext.PropHierStrucID);
            ambiente.MeseScadenza = rpl.MeseScadenza();
            ambiente.AnnoScadenza = rpl.AnnoScadenza();
            ambiente.Ee = true;

            if (ambiente.MeseScadenza == -1 || ambiente.AnnoScadenza == -1)
            {
                ambiente.Ee = false;
                OpsContext.ShowMessage("Run Pass Disabilitata. Codice licenza non valido");
                MyLog.Error("Run Pass Disabilitata. Codice licenza non valido");
            }
            else if (IsTodayAfterMonthAndYear(ambiente.AnnoScadenza, ambiente.MeseScadenza))
            {
                ambiente.Ee = false;
                OpsContext.ShowMessage("Run Pass Disabilitata. Licenza scaduta");
                MyLog.Error("Run Pass Disabilitata. Licenza scaduta");
            }
            return EventProcessingInstruction.Continue;
        }

        private DatiComanda PreparaDatiComanda()
        {
            return new DatiComanda
            {
                CheckNumber = OpsContext.CheckNumber.ToString(),
                CheckID = OpsContext.CheckName,
                Tavolo = OpsContext.CheckTableName,
                Utente = OpsContext.TransEmployeeCheckName,
                Rvc_name = OpsContext.RvcName,
                NumbGuest = OpsContext.Check.Covers,
                WSName = OpsContext.WorkstationName
            };
        }

        private DatiComanda PreparaDatiComadaTest()
        {
            return new DatiComanda
            {
                CheckNumber = "00900",
                CheckID = "check di test",
                Tavolo = "100",
                Utente = "Teststampa",
                Rvc_name = "Ristorante Test",
                MarciaCorrente = 1,
                NumbGuest = 2
            };
        }

        private Dictionary<int, Dictionary<int, List<MenuItemPrint>>> PreparaListaArticoliComandaTest(Dictionary<int, string> corse, int device)
        {
            var listaArticoli = new Dictionary<int, Dictionary<int, List<MenuItemPrint>>>
            {
                [device] = new Dictionary<int, List<MenuItemPrint>>()
            };
            try
            {
                var cond1 = new CondimentPrint
                {
                    Nome = "Condimento 1 di 1",
                    Prezzo = "1.0",
                    Quant = "1",
                    Reference = "refer cond 1 di 1",
                    Peso = string.Empty
                };
                var art1 = new MenuItemPrint
                {
                    Quant = "1",
                    Nome = "Articolo 1",
                    Prezzo = "11.00",
                    Corsa = corse.TryGetValue(0, out string c1) ? c1 : "Corsa 1",
                    Condiments = new List<CondimentPrint> { cond1 },
                    Numcorsa = 1,
                    Reference = "refer Articolo 1",
                    Peso = "1.100",
                    Seat = "1"
                };
                listaArticoli[device][1] = new List<MenuItemPrint> { art1 };

                var cond2 = new CondimentPrint
                {
                    Nome = "Condimento 1 di 2",
                    Prezzo = "2.0",
                    Quant = "1",
                    Reference = "refer cond 1 di 2",
                    Peso = string.Empty
                };
                var art2 = new MenuItemPrint
                {
                    Quant = "1",
                    Nome = "Articolo 2",
                    Prezzo = "12.00",
                    Corsa = corse.TryGetValue(1, out string c2) ? c2 : "Corsa 2",
                    Condiments = new List<CondimentPrint> { cond2 },
                    Numcorsa = 2,
                    Reference = "refer Articolo 2",
                    Peso = string.Empty,
                    Seat = "1"
                };
                listaArticoli[device][2] = new List<MenuItemPrint> { art2 };
            }
            catch (Exception ex)
            {
                OpsContext.ShowMessage(MessageSow("Errore Preparazione Articoli Comanda"));
                OpsContext.ShowMessage(MessageSow(ex.Message));
                MyLog.Error("551BA846 - Errore Preparazione Articoli Comanda", ex);
            }
            return listaArticoli;
        }

        private string MessageSow(string origMessage)
        {
            return $"RunPass:\r\n{origMessage}";
        }

        public static bool IsTodayAfterMonthAndYear(int pyear, int month)
        {
            var today = DateTime.Today;
            int year = 2000 + pyear;

            if (today.Year > year) return true;
            if (today.Year == year && today.Month > month) return true;
            return false;
        }

        private EventProcessingInstruction GestOpsCustomOrderDeviceEventArgs(object sender, OpsCustomOrderDeviceEventArgs args)
        {
            return EventProcessingInstruction.Continue;
        }

        private ComandaFormatter CreateFormatter()
        {
            return new ComandaFormatter(_config, _codificaStampante, _device);
        }

        private void StampaComande(int odxtest = 0)
        {
            bool istest = odxtest > 0;
            Dictionary<int, Dictionary<int, List<MenuItemPrint>>> articolidastampare = istest
                ? PreparaListaArticoliComandaTest(LeggiNomiCorse(), odxtest)
                : PreparaListaArticoliComanda();

            if (_gestioneCorse == null)
            {
                _gestioneCorse = new GestioneCorse(1, 5, _config.AltreCorse, rpl);
            }

            Dictionary<int, string> corse = LeggiNomiCorse();
            ComandaFormatter formatter = CreateFormatter();

            foreach (OrderDeviceCache.OrderDeviceInfo device in _device)
            {
                int od = int.TryParse(device.OrdDvcIndex, out int parsed) ? parsed : 0;
                if (articolidastampare != null && articolidastampare.ContainsKey(od))
                {
                    for (int i = 0; i < device.NumeroCopie; i++)
                    {
                        byte[] payload = PreparaComanda(formatter, device, articolidastampare[od], corse, i + 1, istest);
                        TcpPrinterService.StampaChit(payload, device, msg => OpsContext.ShowMessage(msg), istest);
                    }
                }
            }
        }

        private byte[] PreparaComanda(
            ComandaFormatter formatter,
            OrderDeviceCache.OrderDeviceInfo device,
            Dictionary<int, List<MenuItemPrint>> listaArticoli,
            Dictionary<int, string> corse,
            int copia,
            bool test)
        {
            DatiComanda datiComanda = test ? PreparaDatiComadaTest() : PreparaDatiComanda();

            switch (device.CustomName)
            {
                case "OD_100_00":
                    return formatter.Comanda_OD_100_00(device, datiComanda, listaArticoli, corse, _gestioneCorse, copia).ToArray();
                default:
                    MyLog.Warn($"Dispositivo {device.CustomName} non gestito.");
                    return Array.Empty<byte>();
            }
        }

        public static Dictionary<int, Dictionary<int, List<MenuItemPrint>>> RaggruppaArticoliComanda(
            IEnumerable<MenuItemPrint> items)
        {
            return ComandaFormatter.RaggruppaArticoliComanda(items);
        }

        public bool TestConnessioneStampante(string ip, int porta, bool test = false, bool primotent = false, int timeoutMillisecondi = 3000)
        {
            return TcpPrinterService.TestConnessioneStampante(ip, porta, msg => OpsContext.ShowMessage(msg), test, primotent, timeoutMillisecondi);
        }

        public Dictionary<int, string> LeggiNomiCorse()
        {
            var corse = new Dictionary<int, string> { { 0, "No Corsa" } };
            var allCorse = DataStore.ReadAllDiningCourses().OrderBy(c => c.ObjectNumber);
            foreach (var corsa in allCorse)
            {
                corse[corsa.ObjectNumber] = corsa.Name.ToString();
            }
            return corse;
        }

        private Dictionary<int, List<MenuItemPrint>> PreparaListeArticoliMarcia(int corsacorr)
        {
            var dizionarioArticoli = new Dictionary<int, List<MenuItemPrint>>();

            foreach (CheckDetailItem riga in OpsContext.CheckDetail)
            {
                if (riga is MenuItemDetail item && item.KdsCourseNum == corsacorr)
                {
                    string nomeArt = item.Name?.ToString() ?? string.Empty;
                    string quant = item.SalesCount.ToString();
                    string printopt = item.PrintOptionBits ?? string.Empty;
                    string referenceArt = item.ReferenceEntries.Count > 0 ? item.ReferenceEntries[0].Descriptor : string.Empty;

                    var listaCondiment = item.Condiments.Select(cond => new CondimentPrint
                    {
                        Nome = cond.Name,
                        Quant = cond.SalesCount.ToString(),
                        Reference = cond.ReferenceEntries.Count > 0 ? cond.ReferenceEntries[0].Descriptor : string.Empty,
                        Peso = string.Empty
                    }).ToList();

                    foreach (OrderDeviceCache.OrderDeviceInfo device in _device)
                    {
                        if (int.TryParse(device.OrdDvcIndex, out int od))
                        {
                            int targetIndex = 7 + od;
                            if (printopt.Length > targetIndex && printopt[targetIndex] == '1')
                            {
                                var articolo = new MenuItemPrint
                                {
                                    Quant = quant,
                                    Nome = nomeArt,
                                    Condiments = listaCondiment,
                                    Numcorsa = item.KdsCourseNum,
                                    Reference = referenceArt,
                                    Peso = string.Empty,
                                    ODIndex = od
                                };

                                if (!dizionarioArticoli.TryGetValue(od, out var list))
                                {
                                    list = new List<MenuItemPrint>();
                                    dizionarioArticoli[od] = list;
                                }
                                list.Add(articolo);
                            }
                        }
                    }
                }
            }

            return dizionarioArticoli;
        }

        private Dictionary<int, Dictionary<int, List<MenuItemPrint>>> PreparaListaArticoliComanda()
        {
            var listaArticoli = new List<MenuItemPrint>();

            foreach (CheckDetailItem riga in OpsContext.CheckDetail)
            {
                if (riga is MenuItemDetail item)
                {
                    bool inviato = item.DetailPostingTime.Year > 1;
                    string nomeArt = item.Name?.ToString() ?? string.Empty;
                    string quant = item.SalesCount.ToString();
                    string printopt = item.PrintOptionBits ?? string.Empty;
                    string referenceArt = item.ReferenceEntries.Count > 0 ? item.ReferenceEntries[0].Descriptor : string.Empty;
                    string pesoart = item.WeighedItem ? item.ItemWeight.ToString() : string.Empty;

                    var listaCondiment = item.Condiments.Select(cond => new CondimentPrint
                    {
                        Nome = cond.Name,
                        Quant = cond.SalesCount.ToString(),
                        Reference = cond.ReferenceEntries.Count > 0 ? cond.ReferenceEntries[0].Descriptor : string.Empty,
                        Peso = string.Empty
                    }).ToList();

                    var ods = new List<int>();
                    foreach (OrderDeviceCache.OrderDeviceInfo device in _device)
                    {
                        if (int.TryParse(device.OrdDvcIndex, out int od))
                        {
                            int targetIndex = 7 + od;
                            if (printopt.Length > targetIndex && printopt[targetIndex] == '1')
                            {
                                ods.Add(od);
                            }
                        }
                    }

                    listaArticoli.Add(new MenuItemPrint
                    {
                        Quant = quant,
                        Nome = nomeArt,
                        Condiments = listaCondiment,
                        Numcorsa = item.KdsCourseNum,
                        Reference = referenceArt,
                        Peso = pesoart,
                        OrderDevices = ods,
                        Inviato = inviato
                    });
                }
            }
            return ComandaFormatter.RaggruppaArticoliComanda(listaArticoli);
        }

        private void CaricaMenuDaDataStore()
        {
            var allContentData = DataStore.ReadAllContent(OpsContext.RvcID);
            var elementoCercato = allContentData.FirstOrDefault(c => c.Name == "RunPass_Menu")
                               ?? allContentData.FirstOrDefault(c => c.Name == "CorseMng_Menu");

            if (elementoCercato != null)
            {
                string menu = Encoding.Unicode.GetString(elementoCercato.ContentData.DataBlob);
                MenuRoot radice = JsonConvert.DeserializeObject<MenuRoot>(menu);
                _listaMenu = radice?.ListaMenu;
            }
            else
            {
                ambiente.Me = false;
            }
        }

        private EventProcessingInstruction GestSignIn(object sender, OpsSignInPreviewEventArgs args)
        {
            MyLog.Debug("EventSignIn");

            if (!VerExtension()) return EventProcessingInstruction.Continue;
            ambiente.Ce = _config.RvcCourseMng.Contains(OpsContext.RvcNumber);
            ambiente.Me = _config.RvcMenu.Contains(OpsContext.RvcNumber) && _config.Suite.Count > 0;

            if ((_device is null || ambiente.ActualRvc != OpsContext.RvcID) && ambiente.Ee) LoadDevice();

            if (ambiente.Me && (_listaMenu is null || ambiente.ActualRvc != OpsContext.RvcID))
            {
                CaricaMenuDaDataStore();
            }
            ambiente.ActualRvc = OpsContext.RvcID;
            return EventProcessingInstruction.Continue;
        }

        private void LoadDevice()
        {
            _device = new OrderDeviceCache();
            var allDevices = DataStore.ReadOrderDevices(OpsContext.RvcID);
            var allPrinter = DataStore.ReadPrinters();
            var thisWks = DataStore.ReadWorkstationByID(OpsContext.WorkstationID);
            Micros.PosCore.Extensibility.DataStore.DbRecords.OrderDevices odWks = thisWks.OrderDevices;
            var odAttive = new HashSet<int>();

            if (odWks != null)
            {
                Type tipo = odWks.GetType();
                FieldInfo fieldInfo = tipo.GetField("m_Data", BindingFlags.NonPublic | BindingFlags.Instance);
                if (fieldInfo != null)
                {
                    object mDataValue = fieldInfo.GetValue(odWks);
                    if (mDataValue != null)
                    {
                        odAttive = EstraiPosizioniAttive(mDataValue.ToString());
                    }
                }
            }
            _device.Load(allPrinter, allDevices, odAttive);
        }

        private HashSet<int> EstraiPosizioniAttive(string mDataValue)
        {
            var posizioni = new HashSet<int>();
            string cleanString = mDataValue.Trim('{', '}');

            for (int i = 0; i < cleanString.Length; i++)
            {
                if (cleanString[i] == '1')
                {
                    posizioni.Add(i + 1);
                }
            }
            return posizioni;
        }

        private EventProcessingInstruction GestPickupCheck(object sender, OpsPickUpCheckEventArgs args)
        {
            MyLog.Debug("EventPickupCheck");
            if (!VerExtension()) return EventProcessingInstruction.Continue;
            VerificaExtension(false);
            return EventProcessingInstruction.Continue;
        }

        private void PreparaGestioneCorse(bool aggDatiComanda)
        {
            string stringaDati = LeggiLaMiaVariabile("Titolo");
            _gestioneCorse.SetCorseMarciate(stringaDati, aggDatiComanda);
        }

        private void VerificaExtension(bool newCheck = true)
        {
            _gestioneCorse = new GestioneCorse(_config.CorsaIniziale, _config.CorsaLimite, _config.AltreCorse, rpl);
            _gestioneCorse.AggiornaDatiComanda += GestAggiornaCorsa;
            _gestioneCorse.AggiungMarciato += GestEseguiMarcia;

            if (ambiente.Ce)
            {
                if (!newCheck)
                {
                    PreparaGestioneCorse(false);
                    _gestioneCorse.AggiornaCorse(OpsContext.CheckDetail);
                }
                AggiornaTitoli();
            }

            if (OpsContext.Check != null && ambiente.Me && (_listaMenu is null || ambiente.ActualRvc != OpsContext.RvcID))
            {
                CaricaMenuDaDataStore();
            }
        }

        private EventProcessingInstruction GestNewCheck(object sender, OpsBeginCheckEventArgs args)
        {
            MyLog.Debug("EventNewCheck");
            if (!VerExtension()) return EventProcessingInstruction.Continue;
            VerificaExtension(true);
            return EventProcessingInstruction.Continue;
        }

        private EventProcessingInstruction GestNewItem(object sender, OpsMenuItemEventArgs args)
        {
            if (!VerExtension()) return EventProcessingInstruction.Continue;
            if (args.MiClass.OptionBits.CheckBit(2)) return EventProcessingInstruction.Continue;

            if (args.MiClass.OptionBits.CheckBit(45) && VerCourseMng())
            {
                try
                {
                    int valoreCorsa = _gestioneCorse.CorsaAttuale();
                    dynamic articolo = OpsContext.CheckContext.CheckDetail[OpsContext.CheckContext.CheckDetail.Count - 1];

                    if (articolo != null)
                    {
                        int valore = articolo.KdsCourseNum;
                        bool seCorsaAggiunta = _gestioneCorse.SeCorsaAggiuntaAComandaFinita(valore);
                        bool sePrimaCorsaMarciata = _gestioneCorse.SePrimaCorsaMarciabile() && _config.PrimaCorsaMarciata == 1;

                        if (valore == 0)
                        {
                            CmdCambioCorsa(valoreCorsa);
                        }
                        else
                        {
                            valoreCorsa = valore;
                        }

                        if (sePrimaCorsaMarciata)
                        {
                            _gestioneCorse.AddMarciata(valoreCorsa);
                        }

                        if (seCorsaAggiunta)
                        {
                            bool risposta = OpsContext.AskQuestion("Tutte le altre corse sono marciate. Procedo anche con questa?");
                            if (risposta)
                            {
                                _gestioneCorse.AddMarciata(valoreCorsa);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    OpsContext.ShowMessage(MessageSow("Errore!! "));
                    MyLog.Error("9B426026 Errore aggiunta articolo", ex);
                }
            }

            if (ambiente.Me && _listaMenu != null)
            {
                try
                {
                    MenuTemplate menuTrovato = _listaMenu.FirstOrDefault(menu => menu.MenuID == args.MiMaster.ObjectNumber);
                    if (menuTrovato != null)
                    {
                        if (ambiente.Ce)
                            InserisciMenuWithCourse(menuTrovato);
                        else
                            InserisciMenuNoCourse(menuTrovato);
                    }
                }
                catch (Exception ex)
                {
                    OpsContext.ShowMessage(MessageSow("Errore3!! "));
                    MyLog.Error("CFEDA03B - Errore aggiunta articolo", ex);
                }
            }

            _gestioneCorse?.AggiornaCorse(OpsContext.CheckDetail);
            return EventProcessingInstruction.Continue;
        }

        private void InserisciMenuNoCourse(MenuTemplate menuTrovato)
        {
            for (int c = 1; c <= 10; c++)
            {
                if (menuTrovato.AllCourses.TryGetValue(c, out List<int> courseList))
                {
                    ImpostaCorsa(c);
                    foreach (int articolo in courseList)
                    {
                        InsertArticolo(articolo, true, true);
                    }
                }
            }
        }

        private void InserisciMenuWithCourse(MenuTemplate menuTrovato)
        {
            for (int c = 1; c < 21; c++)
            {
                if (menuTrovato.AllCourses.TryGetValue(c, out List<int> courseList))
                {
                    ImpostaCorsa(c);
                    foreach (int articolo in courseList)
                    {
                        InsertArticolo(articolo, true, true);
                    }
                }
            }
        }

        private void InsertArticolo(int idArticolo, bool noPrice = false, bool noPrint = false, object newPrice = null)
        {
            var cmdArticolo = new OpsCommand(OpsCommandType.MenuItem) { Number = idArticolo };
            var cmdSublevelNP = new OpsCommand(OpsCommandType.SubMenuLevel) { Number = _config.SubLevelNoPrice };

            if (noPrice)
            {
                OpsContext.ProcessCommand(cmdSublevelNP);
            }

            if (newPrice != null)
            {
                decimal dprice = (decimal)newPrice;
                var cmdPrezzo = new OpsCommand(OpsCommandType.AsciiData) { Text = ((int)(dprice * 100)).ToString() };
                OpsContext.ProcessCommand(cmdPrezzo);
            }

            OpsContext.ProcessCommand(cmdArticolo);

            if (noPrint)
            {
                var cmdNoPrint = new OpsCommand(OpsCommandType.MenuItem) { Number = CondNoPrint() };
                if (cmdNoPrint.Number != 0)
                {
                    OpsContext.ProcessCommand(cmdNoPrint);
                }
            }
        }

        private long CondNoPrint()
        {
            int ultimoItemLink = OpsContext.CurrentChildsParentItem;
            var targetItem = OpsContext.CheckDetail.OfType<MenuItemDetail>()
                .FirstOrDefault(item => item.DetailLink == ultimoItemLink);
            if (targetItem == null) return 0;

            int printClassObjNumb = DataStore.ReadMenuItemDefinitionByID(targetItem.MenuItemDefID).PrintClassObjNum;
            return _config.PrintClass.TryGetValue(printClassObjNumb, out long objcond) ? objcond : 0;
        }

        public void ImpostaCorsa(object numCorsa = null)
        {
            if (!VerExtension()) return;
            if (!VerCourseMng()) return;
            if (OpsContext.Check == null) return;

            if (numCorsa != null)
                _gestioneCorse.SetCorsa((int)numCorsa);
        }

        private void GestAggiornaCorsa(object sender, EventArgs e)
        {
            AggiornaTitoli();
        }

        private void AggiornaTitoli()
        {
            if (!VerExtension()) return;
            if (!VerCourseMng()) return;
            if (OpsContext.Check == null) return;

            OpsContext.Check.ExtensibilityDetail.RemoveAll(this.ApplicationName);
            List<(string Tipo, string Testo)> intestazione = _gestioneCorse.Intestazione();

            string testdati = _gestioneCorse.DatiIntestazione();
            var titolo = new ExtensibilityDataInfo("######      RunPass     ######", "Titolo", testdati);
            titolo.SetPrintOnDisplayOnly();
            OpsContext.Check.AddExtensibilityData(titolo);

            if (_config.Riga_Intestazione_1 == 1)
            {
                var corsaCorrente = new ExtensibilityDataInfo(intestazione[0].Testo, "CorsaCorrente", "");
                corsaCorrente.SetPrintOnDisplayOnly();
                OpsContext.Check.AddExtensibilityData(corsaCorrente);
            }

            if (_config.Riga_Intestazione_2 == 1)
            {
                var corseMarciate = new ExtensibilityDataInfo(intestazione[1].Testo, "CorseMarciate", "");
                corseMarciate.SetPrintOnDisplayOnly();
                OpsContext.Check.AddExtensibilityData(corseMarciate);
            }

            string tipiint = intestazione[2].Tipo;
            if (_config.Riga_Intestazione_3 == 1
                || (_config.Riga_Intestazione_3 == 2 && tipiint == "2")
                || (_config.Riga_Intestazione_3 == 3 && tipiint == "3"))
            {
                var infoAseguire = new ExtensibilityDataInfo(intestazione[2].Testo, "NoteCorsa", "");
                infoAseguire.SetPrintOnDisplayOnly();
                OpsContext.Check.AddExtensibilityData(infoAseguire);
            }

            OpsContext.ProcessCommand(new OpsCommand(OpsCommandType.Refresh));
        }

        private void GestEseguiMarcia(object sender, EventArgs e)
        {
            if (_config.VisualizzaMarciato == 1)
            {
                var cmdMarciato = new OpsCommand(OpsCommandType.MenuItem)
                {
                    Number = _config.Marciato
                };
                OpsContext.ProcessCommand(cmdMarciato);
                CmdCambioCorsa(((AggiungiMarciatoArgs)e).Corsadamarciare);
            }
        }

        private void EseguiMarcia(int numCorsa, bool forzarepeat = false)
        {
            try
            {
                if (!_gestioneCorse.SeCorsaUsata(numCorsa)) return;
                if (_gestioneCorse.SeCorsaMarciata(numCorsa) && !forzarepeat)
                {
                    bool risposta = OpsContext.AskQuestion($"Corsa {numCorsa} già marciata. La Re-invio?");
                    if (!risposta) return;
                }

                _gestioneCorse.AddMarciata(numCorsa);

                if (_config.Testmode == 0)
                {
                    DatiComanda datiComanda = PreparaDatiComanda();
                    Dictionary<int, List<MenuItemPrint>> listeArticoli = PreparaListeArticoliMarcia(numCorsa);
                    ComandaFormatter formatter = CreateFormatter();

                    foreach (int odNumb in listeArticoli.Keys)
                    {
                        OrderDeviceCache.OrderDeviceInfo device = _device.GetDevice(odNumb);
                        if (device != null && device.TypeOD != "M" && device.TypeOD != "N")
                        {
                            byte[] payload = formatter.Comanda_MA_100_00(odNumb, datiComanda, listeArticoli).ToArray();
                            TcpPrinterService.StampaChit(payload, device, msg => OpsContext.ShowMessage(msg));
                        }
                    }
                }
                else
                {
                    MyLog.Debug("Test Mode, no stampa");
                    return;
                }

                AggiornaHold();

                OpsContext.ProcessCommand(new OpsCommand(OpsCommandType.SaveOrder));
                if (_config.ChiudiContoDopoMarcia == 1)
                {
                    var chiudiConto = new OpsCommand(OpsCommandType.TenderMedia)
                    {
                        Number = _config.TM_SendOrder
                    };
                    OpsContext.ProcessCommand(chiudiConto);
                }
            }
            catch (Exception ex)
            {
                OpsContext.ShowMessage(MessageSow("Errore Marcia"));
                MyLog.Error("FF47CC19 - Errore Marcia", ex);
            }
        }

        private void CmdCambioCorsa(int numCorsa)
        {
            if (!_gestioneCorse.SeCorsaUsabile(numCorsa)) return;

            var cmdCondimento = new OpsCommand(OpsCommandType.MenuItem);
            if (_gestioneCorse.SeCorsaMarciabile(numCorsa))
            {
                cmdCondimento.Number = _config.CambioCorsa[numCorsa - 1];
            }

            if (cmdCondimento.Number != 0)
            {
                OpsContext.ProcessCommand(cmdCondimento);
                OpsContext.ProcessCommand(new OpsCommand(OpsCommandType.Void));
            }
        }

        public void CambiaStatoArticolo(int chkdet)
        {
            var itemSelected = new OpsCommand(OpsCommandType.DetailSelected) { Number = chkdet };
            var result = OpsContext.ProcessCommand(itemSelected);
            if (result != null && result.IsSuccess)
            {
                OpsContext.ProcessCommand(new OpsCommand(OpsCommandType.HoldMenuItemSelected));
            }
        }

        private void AggiornaHold()
        {
            List<OpsMenuItemDetail> menuItems = OpsContext.CheckDetail?
                .OfType<OpsMenuItemDetail>()
                .ToList() ?? new List<OpsMenuItemDetail>();

            foreach (OpsMenuItemDetail item in menuItems)
            {
                bool seGiaInviato = item.DetailPostingTime.Year > 1;
                bool seMarciato = _gestioneCorse.Corsemarciate.Contains(item.KdsCourseNum);
                if ((seMarciato && item.MiHold) || (!seMarciato && !item.MiHold && !seGiaInviato))
                {
                    CambiaStatoArticolo(item.DetailLink);
                }
            }
        }

        private void EseguiSalvaCheck(long tenderMediaNumber)
        {
            AggiornaHold();

            if (_config.Testmode == 1)
                MyLog.Debug("Test Mode no stampa");
            else
                StampaComande();

            if (tenderMediaNumber != 0)
            {
                var chiudiConto = new OpsCommand(OpsCommandType.TenderMedia)
                {
                    Number = tenderMediaNumber
                };
                OpsContext.ProcessCommand(chiudiConto);
            }
        }

        private void VerificaParametriDett()
        {
            _ = DataStore.ReadMenuItemMasterByNum(Convert.ToInt32(_config.Marciato));
        }

        public class ApplicationFactory : IExtensibilityAssemblyFactory
        {
            public ExtensibilityAssemblyBase Create(IExecutionContext context)
            {
                return new Application(context);
            }

            public void Destroy(ExtensibilityAssemblyBase app)
            {
                if (app is Application runPassApp)
                {
                    runPassApp.DisposeResources();
                }
                app.Destroy();
            }
        }
    }
}
