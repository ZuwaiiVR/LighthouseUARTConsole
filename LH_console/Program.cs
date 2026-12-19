using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HidLibrary;
using System.Globalization;

namespace LH_console
{
    internal class Program
    {
        static List<HidDevice> enum_devices;
        static List<HidDevice> LH_devices = new List<HidDevice>();
        static HidDevice _device = null;
        static bool debugconsole_active = false;
        static bool ReadReport_Active = false;
        static bool ConsoleAvailable = false;
        static bool disconnected = false;
        static string ver = "v1.03";

        static void Main(string[] args)
        {
            bool Exit = false;
            int cindex = 0;
            while (!Exit)
            {
                Thread.Sleep(100);
         
                
                ListDevices();
                Console.Write($"(hit Enter to refresh)\r\nSelect Device idx= ");
                try
                {
                    cindex = int.Parse(Console.ReadLine());
                    //Console.WriteLine($"Selected idx = {cindex.ToString()}");
                }
                catch
                {
                    Console.WriteLine("Refreshing USB devices..");
                    continue;
                }
                try
                {
                    if (_device != null) _device.CloseDevice();
                    _device = HidDevices.GetDevice(LH_devices[cindex].DevicePath);
                    
                    _device.OpenDevice();
                 //   _device.Inserted += Device_Inserted;
                    _device.Removed += Device_Removed;
                    _device.MonitorDeviceEvents = true;
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Connected to " + _device.DevicePath);
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.Write(String.Format("\r\n" +
                        "UsagePage  {0}\r\n" +
                        "Input      {1}\r\n" +
                        "Output     {2}\r\n" +
                        "Feature    {3}\r\n" +
                        "Caps       {4}\r\n" +
                        "\r\n ",
                        _device.Capabilities.UsagePage.ToString(),
                        _device.Capabilities.InputReportByteLength.ToString(),
                        _device.Capabilities.OutputReportByteLength.ToString(),
                        _device.Capabilities.FeatureReportByteLength.ToString(),
                        _device.Capabilities.NumberOutputValueCaps.ToString()));
                }
                catch (Exception e)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"Something happened and cannot proceed.\r\n {e.Message} \r\n");
                    Console.ForegroundColor = ConsoleColor.White;
                    continue;
                }

                Console.ForegroundColor = ConsoleColor.White;
                disconnected = false;
                RunFunctions(0);
            }      
        }
        private static void RunFunctions(int function)
        {
            if(disconnected == true) { return; }
            Console.WriteLine("----------------------------------------------------------------------------------------");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  I'm not responsible for any damaged/ bricked devices using my tool, please use on your own risk!");
            Console.WriteLine("  In anycase, backup the JSON config through Lighthouse_console.exe, though there's nothing much to break in here.");
            Console.WriteLine("  However running \"reset\" command doesn't reboots the tracker instead it clears out the JSON configuration!! ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("----------------------------------------------------------------------------------------\r\n");
            
            Console.WriteLine(" Functions: \r\n");
            Console.WriteLine(" [0] Debug Console");
            Console.WriteLine(" [1] Dump HID report (hit any key to return)");
            Console.WriteLine(" [2] Dump RAW Accel & Gyro (Wired only) (hit any key to return)");
            Console.WriteLine(" [3] Return to device selection");
            Console.WriteLine(" \r\n");
            Console.Write("(default : 0) > ");
            try
            {
                function = int.Parse(Console.ReadLine());
            }
            catch
            {
                function = 0;
            }
            
            switch (function)
            {
                case 0:
                    debugconsole_active = true;
                    debugconsole();
                    Thread.Sleep(100);
                   if(disconnected == false) RunFunctions(0);
                    break;
                case 1:
                    Console.WriteLine("If nothing is happening press a key to return.");
                    ReadHIDreport();
                    Thread.Sleep(100);
                    RunFunctions(0);
                    break;

                case 2:
                    Console.WriteLine("If nothing is happening press a key enter to return.");
                    DumpIMU();
                    Thread.Sleep(100);
                    RunFunctions(0);
                    break;
            }
        }
      
        private static void DumpIMU()
        {
            ReadReport_Active = true;
            _device.ReadReport(receive_report_IMU);
            Console.ReadKey();
            ReadReport_Active = false;
        }
        private static void receive_report_IMU(HidReport report)
        {
            if (report.ReportId == 0x20)
            {
                int[] multiplier = { 0, 17, 34 };
                for (int i = 0; i < 3; i++)
                {
                    Int16 x = (short)(report.Data[0+ multiplier[i]] | report.Data[1 + multiplier[i]] << 8);
                    Int16 y = (short)(report.Data[2 + multiplier[i]] | report.Data[3 + multiplier[i]] << 8);
                    Int16 z = (short)(report.Data[4 + multiplier[i]] | report.Data[5 + multiplier[i]] << 8);
                    Int16 gx = (short)(report.Data[6 + multiplier[i]] | report.Data[7 + multiplier[i]] << 8);
                    Int16 gy = (short)(report.Data[8 + multiplier[i]] | report.Data[9 + multiplier[i]] << 8);
                    Int16 gz = (short)(report.Data[10 + multiplier[i]] | report.Data[11 + multiplier[i]] << 8);
                    short seq = (short)(report.Data[12 + multiplier[i]]);
                    Int32 value = (report.Data[16 + multiplier[i]] << 24) | (report.Data[15 + multiplier[i]] << 16) | (report.Data[14 + multiplier[i]] << 8) | report.Data[13 + multiplier[i]];
                    Console.WriteLine($"{x}\t {y}\t {z}\t {gx}\t {gy}\t {gz} | {seq} | {value} ");
                }
            }
            if (ReadReport_Active) _device.ReadReport(receive_report_IMU);
        }
        private static void ReadHIDreport()
        {
            ReadReport_Active = true;
            _device.ReadReport(receive_report);
            Console.ReadKey();
            ReadReport_Active = false;
        }
        private static void receive_report(HidReport report)
        {
            Console.Write($"[{report.ReportId}] {report.ReportId.ToString("X2")} ");
            foreach(var a in report.Data) {
                Console.Write($"{a.ToString("X2")} ");
            }
            Console.WriteLine("");
            if(ReadReport_Active) _device.ReadReport(receive_report);
        }
        private static void ListDevices()
        {
            if(enum_devices != null) enum_devices.Clear();
            if(LH_devices != null) LH_devices.Clear();
            if (_device != null) _device.CloseDevice();
            
            var devices = HidDevices.Enumerate();
            enum_devices = devices.ToList();
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"Lighthouse Internal Serial Debugger V{ver} by ");
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine("@Zuwaii_ 2024.\r\n");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write("  Debug console may only available to ");
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write("\"IMU\"");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(" devices or Dongles with tracker/controller paired, ");
            Console.WriteLine("  wireless debugging tends to be a bit slower and buggy some how.");
            Console.WriteLine("  Dumping RAW IMU Data is only available through wired." +
                "\r\n  Vive Tracker 2.0 doesnt look like it has debug console enabled.\r\n\r\n");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("          [Wired]");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write(" [NRF52840 Dongle]");
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.Write(" [NRF24LU1 Dongle]");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(" [Other]\r\n\r\n");

            Console.WriteLine("Listing only 0x28DE USB devices..\r\n");
            foreach (var a in enum_devices) //Only Valve devices.
            {
                if (a.Attributes.VendorHexId == "0x28DE") LH_devices.Add(a);
            }
            int index = 0;
            foreach (var b in LH_devices)
            {
                string _t = b.Attributes.VendorHexId + " " + b.Attributes.ProductHexId + " | ";
                if (b.ReadSerialNumber(out byte[] serial))
                {
                    _t += System.Text.Encoding.Unicode.GetString(serial).Trim('\0');
                }
                _t += " | ";
                if (b.ReadProduct(out byte[] prod))
                {
                    _t += System.Text.Encoding.Unicode.GetString(prod).Trim('\0');
                }
                else
                {
                    _t += "Unknown";
                }
                Console.ForegroundColor = b.Attributes.ProductHexId.Contains("0x2102") == true ? ConsoleColor.Yellow : ConsoleColor.White;
                Console.ForegroundColor = b.Attributes.ProductHexId.Contains("0x2101") == true ? ConsoleColor.DarkYellow : Console.ForegroundColor;
                if (_t.Contains("IMU")) Console.ForegroundColor = ConsoleColor.Green;
                if (_t.Contains("Controller")) Console.ForegroundColor = ConsoleColor.Green;
                if (_t.Contains("Optical")) Console.ForegroundColor = ConsoleColor.Green;
                if (b.Attributes.VendorHexId == "0x28DE") Console.WriteLine($"[{index}] \t| {_t}");
                index++;

            }
            Console.ForegroundColor = ConsoleColor.White;
        }

        private static void Device_Removed()
        {
            debugconsole_active = false;
            ReadReport_Active = false;
            Console.WriteLine("Device got disconnected..\r\n Hit enter to continue.");
            _device.Removed -= Device_Removed;
       
            _device = null;
            disconnected = true;
        }

        private static void Device_Inserted()
        {
        
        }

        public static DeviceLog ParseLog(string[] lines)
        {
            var log = new DeviceLog();

            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();

                if (line.StartsWith("mp2667", StringComparison.OrdinalIgnoreCase))
                {
                    log.Device = "mp2667";
                }
                else if (line.Contains("Chg"))
                {
                    var status = line.Substring(line.IndexOf("Chg")); // get from "Chg" onwards
                    log.ChargingStatus = status.Trim();
                }
                else if (line.Contains("Battery Level"))
                {
                    // Example: "3:09:24.978  Battery Level = 100, VBATT = 4.107V"
                    var parts = line.Split(new[] { '=', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 3)
                    {
                        if (int.TryParse(parts[1].Trim(), out int level))
                            log.Battery.Level = level;

                        string voltagePart = parts[3].Replace("VBATT", "").Replace("V", "").Trim();
                
                        if (double.TryParse(voltagePart, NumberStyles.Any, CultureInfo.InvariantCulture, out double voltage))
                            log.Battery.Voltage = voltage;
                    }
                }
                else if (line.Contains("0x"))
                {
                    // Example: "3:09:24.978 0x00: 4f"
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"0x([0-9a-fA-F]{2}):\s*([0-9a-fA-F]+)");
                    if (match.Success)
                    {
                        string reg = $"0x{match.Groups[1].Value.ToLower()}";
                        string val = match.Groups[2].Value.PadLeft(2, '0').ToLower();
                        //var a = StringToByteArray(val);
                         log.RegisterMap[reg] = val;
                         
                        
                    }
                }
            }

            return log;
        }
        public static byte[] StringToByteArray(string hex)
        {
            return Enumerable.Range(0, hex.Length)
                             .Where(x => x % 2 == 0)
                             .Select(x => Convert.ToByte(hex.Substring(x, 2), 16))
                             .ToArray();
        }
        static void debugconsole()
        {
            List<string> strdbg = new List<string>();
            void ConsoleDebugRead()
            {
                Console.WriteLine("\r\nDebug console active, try sending \"help\", or \"exit\" to return.\r\n");
                byte[] dat;
                bool rett = false;
                int rettry = 0;
                int sleeptime = 20;
                StringBuilder sb = new StringBuilder();
                StringBuilder sbl = new StringBuilder();
                bool prepare_newline = false;
                bool prepare_carriage = false;
                bool Parse_MP2667 = false;
                int mp2667_idx = 0;
                int mp2667_idx_end = 0;

                while (debugconsole_active)
                {
                    if (!debugconsole_active) break;
                    rett = _device.ReadFeatureData(out dat, 0x21);
                    if (rett)
                    { 
                        if (dat[5] != 0x00) // if theres a difference print it.
                        {
                            dat[0] = 0x00; // HID ID
                            dat[1] = 0x00; // 0x00
                            var lengthofmessage = dat[2];
                            dat[2] = 0x00; // Length of message per payload
                            var outputstr = Encoding.ASCII.GetString(dat).Trim((char)0x00);
                            var cstr = outputstr.ToCharArray();
                            for(int i = 0; i < lengthofmessage; i++)
                            {
                                sb.Append(cstr[i]);
                                sbl.Append(cstr[i]);
                                if (cstr[i] == 0x0A) prepare_newline = true;
                                if(cstr[i] == 0x0D) prepare_carriage=true;
                                if(prepare_carriage && prepare_newline)
                                {
                                    prepare_newline = false;
                                    prepare_carriage = false;
                                    sbl.Remove(sbl.Length - 2, 2); //remove newline/carriagereturn
                                    strdbg.Add(sbl.ToString()); // add to list
                                    if (sbl.ToString().Contains("mp2667"))
                                    {
                                        mp2667_idx = strdbg.Count;
                                        //Console.WriteLine("[LH_Console] Waiting To Parse MP2667");
                                    }
                                    if (sbl.ToString().Contains("0x08:"))
                                    {
                                        mp2667_idx_end = strdbg.Count;
                                        Parse_MP2667 = true;
                                       // Console.WriteLine("[LH_Console] Trying To Parse MP2667");
                                    }

                                    sbl.Clear();
                                }
                            }
                            //Console.Write($"{outputstr}");
                            Console.Write($"{sb.ToString()}");
                            if (Parse_MP2667)
                            {
                                Parse_MP2667 = false;
                                Console.WriteLine($"\r\n[LH_Console] Parsing MP2667 : {mp2667_idx} {mp2667_idx_end}");
                               
                                string[] subArray = strdbg.Skip(mp2667_idx-1).Take((mp2667_idx_end-mp2667_idx)+1).ToArray();
                                DeviceLog parsedLog = ParseLog(subArray);

                             
                               // Console.WriteLine($"[LH_Console] Charging: {parsedLog.ChargingStatus}");
                                Console.WriteLine($"[LH_Console] Battery: {parsedLog.Battery.Level}% @ {parsedLog.Battery.Voltage.ToString("0.000")}V");
                                
                              
                                foreach (var reg in parsedLog.RegisterMap)
                                {
                                    var a = StringToByteArray(reg.Value);

                                    if (reg.Key == "0x00")
                                    {
                                        string[] inlim = { "77mA","118mA","345mA","470mA","540mA", "635mA", "734mA","993mA" };
                                        
                                        
                                        bool EN_HIZ = (a[0] & (1 << 7)) != 0;
                                        double[] Vin_MIN_table = { 0.08,0.160,0.320,0.640 };
                                        double Vin_MIN_Total = 3.88; //mA
                                        byte Vin_MIN = (byte)((a[0] & 0b0111_1000) >> 3);
                                        for (int i = 0; i < 5; i++)
                                        {
                                            if ((Vin_MIN & (1 << i)) != 0)
                                            {
                                                Vin_MIN_Total += Vin_MIN_table[i];
                                            }
                                        }

                                        double[] Iin_lim_table = { 77,118,345,470,540,635,734,993 };
                                        byte Iin_lim = (byte)((a[0] & 0b0000_0111) >> 0);
                                        
                                        Console.WriteLine("0x00 --- Input Source Control ---");
                                        Console.WriteLine($"\tEN_HIZ:\t{EN_HIZ}");
                                        Console.WriteLine($"\tInput Minimum Voltage:\t {Vin_MIN_Total}V");                                       
                                        Console.WriteLine($"\tInput Current Limit:\t {Iin_lim_table[Iin_lim]}mA ");
                                    }
                                    if(reg.Key == "0x01")
                                    {
                                        
                                        bool REGISTER_RESET = (a[0] & (1 << 7)) != 0;
                                        bool I2C_WATCHDOG_TIMER_RESET = (a[0] & (1 << 6)) != 0;
                                        bool RESV = (a[0] & (1 << 5)) != 0;
                                        bool RESV2 = (a[0] & (1 << 4)) != 0;
                                        bool CEB = (a[0] & (1 << 3)) != 0;
                                        bool VBatt_ULVO2 = (a[0] & (1 << 2)) != 0;
                                        bool VBatt_ULVO1 = (a[0] & (1 << 1)) != 0;
                                        bool VBatt_ULVO0 = (a[0] & (1 << 0)) != 0;
                                        double[] VBatt_ULVO_table = { 0.1,0.2,0.4 };
                                        double VBatt_ULVO_Total = 2.4; //mA
                                        byte VBatt_ULVO = (byte)((a[0] & 0b0000_0111) >> 0);
                                        for (int i = 0; i < 3; i++)
                                        {
                                            if ((VBatt_ULVO & (1 << i)) != 0)
                                            {
                                                VBatt_ULVO_Total += VBatt_ULVO_table[i];
                                            }
                                        }
                                        Console.WriteLine("0x01 --- Power-On Configuration ---");
                                        Console.WriteLine($"\tRegister Reset:\t\t{(REGISTER_RESET == true ? "Reset" : "Keep Current Setting")}");
                                        Console.WriteLine($"\ti2c Watchdog timer reset:\t{(I2C_WATCHDOG_TIMER_RESET == true ? "Reset" : "Normal")}");
                                        Console.WriteLine($"\tCharger Configuration:\t\t{(CEB == true ? "Charge Disabled" : "Charge Enabled")}");
                                        Console.WriteLine($"\tBattery UVLO Threshold:\t\t{VBatt_ULVO_Total}V");
                                        
                                    }
                                    if(reg.Key == "0x02")
                                    {
                                        Console.WriteLine("0x02 --- Charge Current Control ---");
                                        int[] Icc_table = { 33, 66, 132, 264, 528 };
                                        int Icc_Total = 26; //mA
                                        byte Icc = (byte)((a[0] & 0b0001_1111) >> 0);
                                        for(int i = 0;i < 5; i++) {
                                            if ((Icc & (1 << i)) != 0)
                                            {
                                                Icc_Total += Icc_table[i];
                                            }
                                        }
                                        Console.WriteLine($"\tFast Charge Current Setting:\t {Icc_Total}mA");
                                        
                                    }
                                    if (reg.Key == "0x03")
                                    {
                                        Console.WriteLine("0x03 --- Discharge / Termination Current ---");
                                        int Idschg_total = 100; //ooffset
                                        int[] Idschg_table = { 100, 200, 400, 800 };
                                        byte Idschg = (byte)((a[0] & 0b0011_1100) >> 2);
                                        for (int i = 0; i < 4; i++)
                                        {
                                            if ((Idschg & (1 << i)) != 0)
                                            {
                                                Idschg_total += Idschg_table[i];
                                            }
                                        }
                                        byte Iterm = (byte)((a[0] & 0b0000_0011));
                                        int Iterm_total = 24;
                                        int[] Iterm_table = {28,56};
                                        Console.WriteLine($"\tBATT to SYS Discharge Current Limit:\t{Idschg_total}mA");
                                        for (int i = 0; i < 2; i++)
                                        {
                                            if ((Iterm & (1 << i)) != 0)
                                            {
                                                Iterm_total += Iterm_table[i];
                                            }
                                        }
                                        Console.WriteLine($"\tTerminal Current:\t\t\t{Iterm_total}mA");
                                    }
                                    if(reg.Key == "0x04")
                                    {
                                        Console.WriteLine("0x04 --- Charge Voltage Control Register ---");
                                        byte VBatt_REG = (byte)((a[0] & 0b1111_1100) >> 2);
                                        bool VBATT_PRE = (a[0] & (1 << 1)) != 0;
                                        bool VRECH = (a[0] & (1 << 0)) != 0;
                                        int[] vbreg = { 15,30,60,120,240,480 };
                              
                                        int VBAT_REG_TOTAL = 3600;
                                        for(int i = 0; i < 6; i++)
                                        {
                                            if ((VBatt_REG & (1 << i)) != 0)
                                            {
                                                VBAT_REG_TOTAL += vbreg[i];
                                            }
                                        }
                                        Console.WriteLine($"\tBattery Regulation Voltage:\t{VBAT_REG_TOTAL}mV");
                                    }
                                    if(reg.Key == "0x05")
                                    {
                                        Console.WriteLine("0x05 --- Charge Termination / Timer Control Register");
                                        Console.WriteLine($"\tTermination Setting EN_TERM:\t{( ((a[0] & (1 << 6)) != 0) == true ? "Enabled" : "Disabled" )}");
                                        string[] WATCHDOG_table = { "Disable Timer", "40s", "80s", "160s" };
                                        byte WATCHDOG = (byte)((a[0] & 0b0011_0000) >> 4);
                                        Console.WriteLine($"\tWatchdog Timer Limit:\t\t{WATCHDOG_table[WATCHDOG]}");
                                        Console.WriteLine($"\tSafety Timer:\t\t\t{(((a[0] & (1 << 3)) != 0) == true ? "Enabled" : "Disabled")}");
                                        string[] CHG_TMR_table = { "20hrs", "5hrs", "8hrs", "12hrs" };
                                        byte CHG_TMR = (byte)((a[0] & 0b000_0110) >> 1);
                                        Console.WriteLine($"\tSafety Timer for Fast Charging Cycle:\t{CHG_TMR_table[CHG_TMR]}");
                                        Console.WriteLine($"\tTermination Timer Control:\t\t{(((a[0] & (1 << 0)) != 0) == true ? "Enabled" : "Disabled")}");
                                    }
                                    if(reg.Key == "0x06")
                                    {
                                        Console.WriteLine("0x06 --- Miscellaneous Operation Control Register");
                                        Console.WriteLine($"\tTMR2X_EN:\t {(((a[0] & (1 << 6)) != 0) == true ? "Enabled" : "Disabled")}");
                                        Console.WriteLine($"\tFET_DIS:\t {(((a[0] & (1 << 5)) != 0) == true ? "Turn off" : "Enabled")}");
                                        Console.WriteLine($"\tEN_NTC:\t\t {(((a[0] & (1 << 3)) != 0) == true ? "Enabled": "Disabled")}");
                                        string[] Tj_reg_table = { "60'c", "80'c", "100'c", "120'c" };
                                        byte Tj_reg = (byte)((a[0] & 0b0000_0011));
                                        Console.WriteLine($"\tThermal Regulation Threshold:\t{Tj_reg_table[Tj_reg]}");
                                    }
                                    if(reg.Key == "0x07")
                                    {
                                        Console.WriteLine("0x07 --- System Status Register");
                                        Console.WriteLine($"\t Revision {(((a[0] & (1 << 6)) != 0) == true ? "1" : "0")}{(((a[0] & (1 << 5)) != 0) == true ? "1" : "0")}");
                                        string[] CHG_STAT_table = { "Not Charging", "Pre-Charge", "Charging", "Charging Done" };
                                        byte CHG_STAT = (byte)((a[0] & 0b001_1000) >> 3);
                                        Console.WriteLine($"\tCharge State:\t\t{CHG_STAT_table[CHG_STAT]}");
                                        Console.WriteLine($"\tPPM State:\t\t{(((a[0] & (1 << 2)) != 0) == true ? "In PPM" : "No PPM")}");
                                        Console.WriteLine($"\tPower Good State:\t{(((a[0] & (1 << 1)) != 0) == true ? "Good" : "Fail")}");
                                        Console.WriteLine($"\tThermal State:\t\t{(((a[0] & (1 << 0)) != 0) == true ? "In thermal regulation" : "No thermal regulation")}");
                                    }
                                    Console.WriteLine("");
                                    if (reg.Key == "0x08")
                                    {
                                        Console.WriteLine("0x08 --- Fault Register ---");
                                        Console.WriteLine($"\tWatchdag Fault:\t\t{(((a[0] & (1 << 6)) != 0) == true ? "Watchdog Timer Expiration" : "Normal")}");
                                        Console.WriteLine($"\tV input Fault:\t\t{(((a[0] & (1 << 5)) != 0) == true ? "Fault, Bad Source or OVP" : "Normal")}");
                                        Console.WriteLine($"\tThermal Shutdown:\t{(((a[0] & (1 << 4)) != 0) == true ? "Shutdown" : "Normal")}");
                                        Console.WriteLine($"\tBattery Fault:\t\t{(((a[0] & (1 << 3)) != 0) == true ? "Over Volt Protection" : "Normal")}");
                                        Console.WriteLine($"\tSafety Timer Fault:\t{(((a[0] & (1 << 2)) != 0) == true ? "Safety Timer Expiration" : "Normal")}");
                                        Console.WriteLine("\r\n End of Parsing.");
                                        Console.Write("# ");
                                    }
                                }
                            }
                            sb.Clear();
                            rettry = 0;
                        }
                    }
                    rettry++;
                    if (rettry > 100) //polling is bad.
                    {       
                       rettry = 1000;
                       Thread.Sleep(sleeptime);
                    }
                }
            }


            Thread thread = new Thread(new ThreadStart(ConsoleDebugRead));
            thread.Start();
            while (debugconsole_active)
            {
                var data = Console.ReadLine();
                if (data == "exit")
                {
                    debugconsole_active = false;
                    //_device.CloseDevice();
                    break;
                }
                if(data == "LIST1")
                {
                    foreach(var a in strdbg)
                    {
                        Console.WriteLine(a);
                    }
                    continue;
                }
                if (!debugconsole_active) break;
                data += "\n"; //send newline
                byte[] byteArray = Encoding.ASCII.GetBytes(data);
                byte[] sendArray = new byte[byteArray.Length+3];
                sendArray[0] = 0x21; // Report ID
                sendArray[1] = 0x00; // null
                sendArray[2] = (byte)data.Length;//0x2D; // something above 0x2
                Array.Copy(byteArray,0,sendArray, 3, byteArray.Length);
                _device.WriteFeatureData(sendArray);
            }
        }

        public class BatteryInfo
        {
            public int Level { get; set; }
            public double Voltage { get; set; }
        }

        public class DeviceLog
        {
            public string Device { get; set; }
            public string ChargingStatus { get; set; }
            public BatteryInfo Battery { get; set; } = new BatteryInfo();
            public Dictionary<string, string> RegisterMap { get; set; } = new Dictionary<string, string>();
        }
    }
}
