using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace RunPass
{
    public static class TcpPrinterService
    {
        public static void StampaChit(byte[] data, OrderDeviceCache.OrderDeviceInfo device, Action<string> onUiMessage, bool test = false)
        {
            if (device == null || data == null || data.Length == 0) return;

            bool hasBackup = !string.IsNullOrEmpty(device.IPBackup);
            if (!string.IsNullOrEmpty(device.IPPrinter) &&
                TestConnessioneStampante(device.IPPrinter, device.PortaPrinter, onUiMessage, test, hasBackup))
            {
                EseguiStampa(data, device.IPPrinter, device.PortaPrinter, test);
            }
            else if (hasBackup &&
                TestConnessioneStampante(device.IPBackup, device.PortaBackup, onUiMessage, test, false))
            {
                EseguiStampa(data, device.IPBackup, device.PortaBackup, test);
            }
        }

        public static void EseguiStampa(byte[] data, string ipPrinter, int portaPrinter, bool test)
        {
            using (var client = new TcpClient())
            {
                try
                {
                    client.Connect(ipPrinter, portaPrinter);
                    using (NetworkStream stream = client.GetStream())
                    {
                        stream.Write(data, 0, data.Length);
                        stream.Flush();
                    }

                    if (test)
                    {
                        MyLog.Debug("Comanda Stampata");
                    }
                }
                catch (SocketException ex)
                {
                    MyLog.Error($"9E11D85E - Errore stampante: {ipPrinter}:{portaPrinter}", ex);
                }
                catch (Exception ex)
                {
                    MyLog.Error($"C2DF02C8 - Errore stampa: {ipPrinter}:{portaPrinter}", ex);
                }
            }
        }

        public static bool TestConnessioneStampante(string ip, int porta, Action<string> onUiMessage = null, bool test = false, bool primotent = false, int timeoutMillisecondi = 3000)
        {
            if (string.IsNullOrWhiteSpace(ip) || porta <= 0) return false;

            using (var client = new TcpClient())
            {
                try
                {
                    Task connectTask = client.ConnectAsync(ip, porta);
                    bool completato = connectTask.Wait(timeoutMillisecondi);

                    if (!completato)
                    {
                        if (!primotent)
                        {
                            onUiMessage?.Invoke($"Errore di rete durante la connessione alla stampante: {ip}:{porta}");
                            MyLog.Error($"F2AA9C53 - Errore stampante: {ip}:{porta}");
                        }
                        else
                        {
                            MyLog.Info("Stampante primaria non disponibile, invio backup");
                        }
                        return false;
                    }

                    if (test)
                    {
                        onUiMessage?.Invoke($"Connessione stampante: {ip}:{porta} OK");
                    }
                    return client.Connected;
                }
                catch (AggregateException ex)
                {
                    if (!primotent)
                        MyLog.Error($"68CCC233 - Errore stampante: {ip}:{porta}", ex);
                    else
                        MyLog.Info("Stampante primaria non disponibile, invio backup");
                    return false;
                }
                catch (Exception ex)
                {
                    if (!primotent)
                        MyLog.Error($"2F89FCC5 - Errore impreviso: {ip}:{porta}", ex);
                    else
                        MyLog.Info("Stampante primaria non disponibile, invio backup");
                    return false;
                }
            }
        }
    }
}
