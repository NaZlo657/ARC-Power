using System.IO.MemoryMappedFiles;
using System.Text;

namespace ArcPower;

sealed class HwReading
{
    public string Key = "", Group = "", Label = "", Unit = "";
    /// <summary>0 нет, 1 температура, 2 напряжение, 3 вентилятор, 4 ток, 5 мощность, 6 частота, 7 нагрузка, 8 прочее</summary>
    public int Type;
    public double Value;
}

/// <summary>Чтение датчиков HWiNFO через Shared Memory (Settings → Shared Memory Support). Только чтение.</summary>
static class HwInfo
{
    const string MapName = @"Global\HWiNFO_SENS_SM2";

    static string Str(byte[] b, int off, int max)
    {
        int end = off;
        while (end < off + max && end < b.Length && b[end] != 0) end++;
        return Encoding.UTF8.GetString(b, off, end - off);
    }

    public static List<HwReading>? Read()
    {
        try
        {
            using var mmf = MemoryMappedFile.OpenExisting(MapName, MemoryMappedFileRights.Read);
            using var v = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
            var b = new byte[v.Capacity];
            v.ReadArray(0, b, 0, b.Length);
            if (BitConverter.ToUInt32(b, 0) != 0x53695748) return null; // 'HWiS'

            uint sOff = BitConverter.ToUInt32(b, 20), sSize = BitConverter.ToUInt32(b, 24), sNum = BitConverter.ToUInt32(b, 28);
            uint rOff = BitConverter.ToUInt32(b, 32), rSize = BitConverter.ToUInt32(b, 36), rNum = BitConverter.ToUInt32(b, 40);
            if (rSize < 300 || sSize < 136) return null;

            var sensors = new List<(string Orig, string User)>();
            for (uint i = 0; i < sNum; i++)
            {
                int o = (int)(sOff + i * sSize);
                if (o + 264 > b.Length) break;
                sensors.Add((Str(b, o + 8, 128), Str(b, o + 136, 128)));
            }

            var list = new List<HwReading>();
            for (uint i = 0; i < rNum; i++)
            {
                int o = (int)(rOff + i * rSize);
                if (o + 292 > b.Length) break;
                int si = BitConverter.ToInt32(b, o + 4);
                string label = Str(b, o + 12, 128);
                string orig = si >= 0 && si < sensors.Count ? sensors[si].Orig : "";
                string group = si >= 0 && si < sensors.Count && sensors[si].User != "" ? sensors[si].User : orig;
                list.Add(new HwReading
                {
                    Type = BitConverter.ToInt32(b, o),
                    Label = label,
                    Group = group,
                    Unit = Str(b, o + 268, 16),
                    Value = BitConverter.ToDouble(b, o + 284),
                    Key = orig + "|" + label
                });
            }
            return list;
        }
        catch { return null; }
    }
}
