using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Micros.PosCore.Extensibility.DataStore.DbRecords;

namespace RunPass
{
    public class OrderDeviceCache : IEnumerable<OrderDeviceCache.OrderDeviceInfo>
    {
        private readonly Dictionary<string, OrderDeviceInfo> _items;

        public OrderDeviceCache()
        {
            _items = new Dictionary<string, OrderDeviceInfo>();
        }

        public void Load(IList<DbPrinter> printers, DbOrderDevices devices, HashSet<int> odattive)
        {
            _items.Clear();
            if (devices == null || printers == null || odattive == null) return;

            foreach (var device in devices)
            {
                if (device.Value.RedirectOrderDeviceID == 0) continue;
                if (string.IsNullOrWhiteSpace(device.Value.CustomName)) continue;
                if (device.Value.PrimaryID == 0 && device.Value.SecondaryBackupID == 0) continue;
                if (!odattive.Contains(device.Value.OrdDvcIndex)) continue;

                string optionBits = device.Value.OptionBits?.ToString() ?? string.Empty;
                string customNameRaw = device.Value.CustomName;

                var item = new OrderDeviceInfo
                {
                    OrdDvcIndex = device.Value.OrdDvcIndex.ToString(),
                    NomeOrderDevice = device.Value.Header.ToString(),
                    OptionBits = optionBits,
                    BackupID = (int)device.Value.SecondaryBackupID,
                    PrimaryID = (int)device.Value.PrimaryID,
                    TypeOD = customNameRaw.StartsWith("MA") ? "M" : customNameRaw.StartsWith("OD") ? "O" : "N",
                    PrintSecondaryItems = optionBits.Length > 15 && optionBits[15] == '1',
                    SendSencodaryItems = optionBits.Length > 16 && optionBits[16] == '1',
                    CustomName = EstraiCustomName(customNameRaw),
                    NumeroCopie = EstraiNumeroCopie(customNameRaw)
                };

                var primaryPrinter = printers.FirstOrDefault(p => p.PrinterID == device.Value.PrimaryID);
                if (primaryPrinter != null && (primaryPrinter.ServiceHost.ServiceHostID.Valid || !string.IsNullOrEmpty(primaryPrinter.ConfigurationString)))
                {
                    item.IPPrinter = primaryPrinter.ConfigurationString.Split(',')[0];
                    item.PrinterName = primaryPrinter.Name.ToString();
                    item.PortaPrinter = 9100;
                }

                var backPrinter = printers.FirstOrDefault(p => p.PrinterID == device.Value.SecondaryBackupID);
                if (backPrinter != null && (backPrinter.ServiceHost.ServiceHostID.Valid || !string.IsNullOrEmpty(backPrinter.ConfigurationString)))
                {
                    item.IPBackup = backPrinter.ConfigurationString.Split(',')[0];
                    item.BackupName = backPrinter.Name.ToString();
                    item.PortaBackup = 9100;
                }

                if (!string.IsNullOrEmpty(item.OrdDvcIndex) && !_items.ContainsKey(item.OrdDvcIndex))
                {
                    _items.Add(item.OrdDvcIndex, item);
                }
            }
        }

        private string EstraiCustomName(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            int index = input.IndexOf('@');
            return index == -1 ? input : input.Substring(0, index);
        }

        private int EstraiNumeroCopie(string input)
        {
            if (string.IsNullOrEmpty(input)) return 1;
            int index = input.IndexOf('@');
            if (index == -1) return 1;
            string parteDestra = input.Substring(index + 1);
            return int.TryParse(parteDestra, out int risultato) ? risultato : 1;
        }

        public OrderDeviceInfo GetDevice(int ordDvcIndex)
        {
            return _items.TryGetValue(ordDvcIndex.ToString(), out OrderDeviceInfo device) ? device : null;
        }

        public int Count() => _items.Count;

        public IEnumerator<OrderDeviceInfo> GetEnumerator() => _items.Values.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public class OrderDeviceInfo
        {
            public string OrdDvcIndex { get; set; }
            public string NomeOrderDevice { get; set; }
            public string OptionBits { get; set; }
            public int PrimaryID { get; set; }
            public int BackupID { get; set; }
            public string IPPrinter { get; set; }
            public int PortaPrinter { get; set; }
            public string PrinterName { get; set; }
            public string IPBackup { get; set; }
            public int PortaBackup { get; set; }
            public int RvcID { get; set; }
            public string BackupName { get; set; }
            public string TypeOD { get; set; }
            public bool SendSencodaryItems { get; set; }
            public bool PrintSecondaryItems { get; set; }
            public string CustomName { get; set; }
            public int NumeroCopie { get; set; } = 1;
        }
    }
}
