using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Diagnostics;
using FAFramework.Utility;

namespace FAFramework.Manager
{
    public enum SendReceiveKind
    {
        Send, Receive
    }

    public class SystemLogInfo
    {
        public string Message { get; set; }

        public SystemLogInfo()
        {
        }

        public SystemLogInfo(string message)
        {
            Message = message;
        }

        public override string ToString()
        {
            return Message;
        }
    }

    public class TraceLogInfo
    {
        public string Message { get; set; }

        public TraceLogInfo()
        {
        }

        public TraceLogInfo(string message)
        {
            Message = message;
        }

        public override string ToString()
        {
            return Message;
        }
    }

    public class IMarkLogInfo
    {
        public string ModuleName { get; set; }
        public string ProductID { get; set; }
        public string SequenceName { get; set; }
        public string Step { get; set; }
        public string UseFrontIMark { get; set; }
        public string FrontIMarkArmed { get; set; }
        public string SensorStatus { get; set; }
        public string ServoRunFlag { get; set; }
        public string ActualPos { get; set; }
        public string FastTargetPos { get; set; }
        public string SlowTargetPos { get; set; }
        public string SensorOffset { get; set; }
        public string OffsetTargetPos { get; set; }
        public string TimeoutMs { get; set; }
        public string ElapsedMs { get; set; }
        public string Message { get; set; }

        public string[] GetHeaders()
        {
            return new string[]
            {
                "Module",
                "ProductID",
                "Sequence",
                "Step",
                "UseFrontIMark",
                "FrontIMarkArmed",
                "SensorStatus",
                "ServoRunFlag",
                "ActualPos",
                "FastTargetPos",
                "SlowTargetPos",
                "SensorOffset",
                "OffsetTargetPos",
                "TimeoutMs",
                "ElapsedMs",
                "Message"
            };
        }

        public override string ToString()
        {
            return string.Join("\t", new string[]
            {
                Clean(ModuleName),
                Clean(ProductID),
                Clean(SequenceName),
                Clean(Step),
                Clean(UseFrontIMark),
                Clean(FrontIMarkArmed),
                Clean(SensorStatus),
                Clean(ServoRunFlag),
                Clean(ActualPos),
                Clean(FastTargetPos),
                Clean(SlowTargetPos),
                Clean(SensorOffset),
                Clean(OffsetTargetPos),
                Clean(TimeoutMs),
                Clean(ElapsedMs),
                Clean(Message)
            });
        }

        private string Clean(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }
    }

    public class AlarmLogInfo
    {
        public FALibrary.Alarm.FAAlarmEventArgs Alarm { get; set; }
        public bool RankingData { get; set; }
        public bool AutoRunning { get; set; }
    }

    public class ECLogInfo
    {
        public SendReceiveKind SendReceive { get; set; }
        public string Message { get; set; }
    }

    public class SimaxLogInfo
    {
        public SendReceiveKind SendReceive { get; set; }
        public string Message { get; set; }
    }

    public class ProductLogInfo
    {
        public FAProductInfo Product { get; set; }
    }

    public class MachineStateLog
    {
        public enum EState
        {
            NONE, START, STOP, ALARM, RELEASE_ALARM, RUNDOWN
        }

        public DateTime Date { get; set; }
        public EState State { get; set; }
    }

    public class LogEventArgs : EventArgs
    {
        public Equipment.EquipmentBase Equipment { get; set; }
        public DateTime Date { get; set; }
        public object Log { get; set; }
    }

    public static class LogRetentionSettings
    {
        public const int DEFAULT_RETENTION_DAYS = 7;
        private const string CONFIG_FILE_NAME = "log_retention.xml";
        private static readonly object syncRoot = new object();
        private static DateTime _lastLoadTime = DateTime.MinValue;
        private static Dictionary<string, int> _retentionDays = CreateDefaultMap();

        public static string ConfigFilePath
        {
            get { return Path.Combine(FAFramework.ConfigClasses.GlobalConst.CONFIG_PATH, CONFIG_FILE_NAME); }
        }

        public static int DefaultDays { get { return GetDays("DefaultDays"); } }
        public static int SystemLogDays { get { return GetDays("SystemLogDays"); } }
        public static int TraceLogDays { get { return GetDays("TraceLogDays"); } }
        public static int IMarkLogDays { get { return GetDays("IMarkLogDays"); } }
        public static int AlarmLogDays { get { return GetDays("AlarmLogDays"); } }
        public static int ECLogDays { get { return GetDays("ECLogDays"); } }
        public static int ECParsingLogDays { get { return GetDays("ECParsingLogDays"); } }
        public static int ProductLogDays { get { return GetDays("ProductLogDays"); } }
        public static int SimaxLogDays { get { return GetDays("SimaxLogDays"); } }
        public static int StateLogDays { get { return GetDays("StateLogDays"); } }
        public static int DebugLogDays { get { return GetDays("DebugLogDays"); } }
        public static int MTBILogDays { get { return GetDays("MTBILogDays"); } }
        public static int TPLogDays { get { return GetDays("TPLogDays"); } }
        public static int PackingLogDays { get { return GetDays("PackingLogDays"); } }
        public static int ConfigBackupDays { get { return GetDays("ConfigBackupDays"); } }

        public static int GetDays(string key)
        {
            EnsureLoaded();

            int days;
            if (_retentionDays.TryGetValue(key, out days) && days > 0)
                return days;

            if (_retentionDays.TryGetValue("DefaultDays", out days) && days > 0)
                return days;

            return DEFAULT_RETENTION_DAYS;
        }

        public static Dictionary<string, int> GetAllDays()
        {
            EnsureLoaded();

            lock (syncRoot)
            {
                return new Dictionary<string, int>(_retentionDays, StringComparer.OrdinalIgnoreCase);
            }
        }

        public static void SaveDays(IDictionary<string, int> retentionDays)
        {
            if (retentionDays == null)
                return;

            lock (syncRoot)
            {
                var map = CreateDefaultMap();

                foreach (var item in retentionDays)
                {
                    if (map.ContainsKey(item.Key) && item.Value > 0)
                        map[item.Key] = item.Value;
                }

                if (Directory.Exists(FAFramework.ConfigClasses.GlobalConst.CONFIG_PATH) == false)
                    Directory.CreateDirectory(FAFramework.ConfigClasses.GlobalConst.CONFIG_PATH);

                var root = new XElement("LogRetentionSettings",
                    new XComment("Unit: days. Invalid or missing values fall back to DefaultDays."),
                    map.Select(item => new XElement(item.Key, item.Value)));

                root.Save(ConfigFilePath);
                _retentionDays = map;
                _lastLoadTime = DateTime.Now;
            }
        }

        public static void DeleteOldFiles(string rootPath, int retentionDays, bool includeSubDirectories, bool useCreationTime = false)
        {
            try
            {
                if (string.IsNullOrEmpty(rootPath) || Directory.Exists(rootPath) == false)
                    return;

                if (retentionDays <= 0)
                    retentionDays = DEFAULT_RETENTION_DAYS;

                var now = DateTime.Now;
                var option = includeSubDirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

                foreach (var file in Directory.GetFiles(rootPath, "*", option))
                {
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        var fileTime = useCreationTime ? fileInfo.CreationTime : fileInfo.LastWriteTime;
                        if (now - fileTime > new TimeSpan(retentionDays, 0, 0, 0))
                            fileInfo.Delete();
                    }
                    catch (Exception e)
                    {
                        Trace.WriteLine(DateTime.Now + "," + e.ToString());
                    }
                }

                if (includeSubDirectories)
                    DeleteEmptyDirectories(rootPath);
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        private static void EnsureLoaded()
        {
            lock (syncRoot)
            {
                if (DateTime.Now - _lastLoadTime < new TimeSpan(0, 0, 10))
                    return;

                _retentionDays = Load();
                _lastLoadTime = DateTime.Now;
            }
        }

        private static Dictionary<string, int> Load()
        {
            var map = CreateDefaultMap();
            var path = ConfigFilePath;

            if (File.Exists(path) == false)
                return map;

            try
            {
                var root = XElement.Load(path);
                foreach (var item in root.Elements())
                {
                    int days;
                    if (int.TryParse(item.Value, out days) && days > 0)
                        map[item.Name.LocalName] = days;
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }

            return map;
        }

        private static Dictionary<string, int> CreateDefaultMap()
        {
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "DefaultDays", DEFAULT_RETENTION_DAYS },
                { "SystemLogDays", DEFAULT_RETENTION_DAYS },
                { "TraceLogDays", DEFAULT_RETENTION_DAYS },
                { "IMarkLogDays", DEFAULT_RETENTION_DAYS },
                { "AlarmLogDays", DEFAULT_RETENTION_DAYS },
                { "ECLogDays", DEFAULT_RETENTION_DAYS },
                { "ECParsingLogDays", DEFAULT_RETENTION_DAYS },
                { "ProductLogDays", DEFAULT_RETENTION_DAYS },
                { "SimaxLogDays", DEFAULT_RETENTION_DAYS },
                { "StateLogDays", DEFAULT_RETENTION_DAYS },
                { "DebugLogDays", DEFAULT_RETENTION_DAYS },
                { "MTBILogDays", DEFAULT_RETENTION_DAYS },
                { "TPLogDays", DEFAULT_RETENTION_DAYS },
                { "PackingLogDays", DEFAULT_RETENTION_DAYS },
                { "ConfigBackupDays", DEFAULT_RETENTION_DAYS }
            };
        }

        private static void DeleteEmptyDirectories(string rootPath)
        {
            foreach (var directory in Directory.GetDirectories(rootPath))
            {
                DeleteEmptyDirectories(directory);

                try
                {
                    if (Directory.GetFiles(directory).Length == 0 &&
                        Directory.GetDirectories(directory).Length == 0)
                    {
                        Directory.Delete(directory);
                    }
                }
                catch (Exception e)
                {
                    Trace.WriteLine(DateTime.Now + "," + e.ToString());
                }
            }
        }
    }

    public class LogManager
    {
        public static readonly string LOG_ROOT_PATH = Path.Combine(FAFramework.ConfigClasses.GlobalConst.ROOT_PATH, "Log");
        public static readonly string SYSTEM_LOG_PATH = AppDomain.CurrentDomain.BaseDirectory + @"Log\SystemLog\";
        public static readonly string TRACELOG_PATH = @"TraceLog\";
        public static readonly string ALARMLOG_PATH = @"AlarmLog\";
        public static readonly string ECLOG_PATH = @"ECLog\";
        public static readonly string PRODUCT_PATH = @"ProductLog\";
        public static readonly string SIMAXLOG_PATH = @"SimaxLog\";
        public static readonly string EC_PARSING_LOG_PATH = @"ECLog\ParsingDataLog\";
        public static readonly string STATE_LOG_PATH = @"StateLog\";
        public static readonly string DEBUG_LOG_PATH = @"DebugLog\";
        public static readonly string MTBILOG_PATH = @"MTBI\";
        public static readonly string IMARKLOG_PATH = @"IMarkLog\";

        private static volatile LogManager _instance = null;
        private static object syncRoot = new Object();
        private static object threadRoot = new Object();

        private Queue<Action> _logQueue = new Queue<Action>();

        private Thread _thread;

        public event EventHandler<LogEventArgs> OnWriteSystemLog = null;
        public event EventHandler<LogEventArgs> OnWriteTraceLog = null;
        public event EventHandler<LogEventArgs> OnWriteAlarmLog = null;
        public event EventHandler<LogEventArgs> OnWriteECLog = null;
        public event EventHandler<LogEventArgs> OnWriteProductLog = null;
        public event EventHandler<LogEventArgs> OnWriteSimaxLog = null;
        public event EventHandler<LogEventArgs> OnWriteECParsingLog = null;
        public event EventHandler<LogEventArgs> OnWriteStateLog = null;

        public bool IsEnabledTraceLog { get; set; }

        public bool Run { get; set; }

        private LogManager()
        {
            Run = true;

            IsEnabledTraceLog = true;

            _thread = new Thread(
                    delegate ()
                    {
                        while (Run)
                        {
                            Action log;

                            if (_logQueue.Count > 0)
                            {
                                lock (threadRoot)
                                {
                                    log = _logQueue.Dequeue();
                                }

                                log();
                            }

                            Thread.Sleep(10);
                        }
                    });

            _thread.Start();
        }

        public static LogManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (syncRoot)
                    {
                        if (_instance == null)
                            _instance = new LogManager();
                    }
                }

                return _instance;
            }
        }

        public void WriteSystemLog(string log)
        {
            WriteSystemLog(new SystemLogInfo(log));
        }

        public void WriteSystemLog(object log)
        {
            try
            {

                DateTime date = WriteLog(SYSTEM_LOG_PATH, string.Empty, log, false, LogRetentionSettings.SystemLogDays);

                if (OnWriteSystemLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Date = date;
                    e.Log = log;
                    OnWriteSystemLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteTraceLog(Equipment.EquipmentBase equipment, string log)
        {
            WriteTraceLog(equipment, new TraceLogInfo(log));
        }

        public void WriteTraceLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                if (IsEnabledTraceLog == false) return;

                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, TRACELOG_PATH);
                DateTime date = WriteCSVLog(path, string.Empty, log, "\t", false, LogRetentionSettings.TraceLogDays);

                if (OnWriteTraceLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteTraceLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteIMarkLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                if (equipment == null)
                {
                    WriteSystemLog(log);
                    return;
                }

                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, IMARKLOG_PATH);
                WriteCSVLog(path, string.Empty, log, "\t", false, LogRetentionSettings.IMarkLogDays);
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteAlarmLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, ALARMLOG_PATH);
                DateTime date = WriteLog(path, string.Empty, log, false, LogRetentionSettings.AlarmLogDays);

                if (OnWriteAlarmLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteAlarmLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteECCommLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, ECLOG_PATH);
                DateTime date = WriteCSVLog(path, string.Empty, log, "\t", false, LogRetentionSettings.ECLogDays);

                if (OnWriteECLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteECLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteECParsingLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, EC_PARSING_LOG_PATH);
                DateTime date = WriteCSVLog(path, string.Empty, log, "\t", false, LogRetentionSettings.ECParsingLogDays);

                if (OnWriteECParsingLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteECParsingLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteProductLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string operatorID = "";
                try
                {
                    //if (Equipment.EquipmentManager.Instance.MainEquip.OperatorID != null)
                    //    operatorID = Equipment.EquipmentManager.Instance.MainEquip.OperatorID;
                }
                catch
                {
                }

                string line = operatorID + ", " + log;
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, PRODUCT_PATH);
                DateTime date = WriteCSVLog(path, string.Empty, log, "\t", false, LogRetentionSettings.ProductLogDays);

                if (OnWriteProductLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteProductLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteSimaxLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, SIMAXLOG_PATH);
                DateTime date = WriteLog(path, string.Empty, log, false, LogRetentionSettings.SimaxLogDays);

                if (OnWriteSimaxLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteSimaxLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteStateLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, STATE_LOG_PATH);
                DateTime date = WriteLog(path, string.Empty, log, false, LogRetentionSettings.StateLogDays);

                if (OnWriteStateLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteStateLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public void WriteDebugLog(Equipment.EquipmentBase equipment, object log)
        {
            try
            {
                string path = Path.Combine(LOG_ROOT_PATH, equipment.Name, DEBUG_LOG_PATH);
                DateTime date = WriteLog(path, string.Empty, log, false, LogRetentionSettings.DebugLogDays);

                if (OnWriteStateLog != null)
                {
                    LogEventArgs e = new LogEventArgs();
                    e.Equipment = equipment;
                    e.Date = date;
                    e.Log = log;
                    OnWriteStateLog(this, e);
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now + "," + e.ToString());
            }
        }

        public DateTime WriteLog(string logRootPath, string filename_prefix, object log, bool useShiftTime = false, int? retentionDays = null)
        {
            DateTime date = DateTime.Now;
            var saveDate = date;
            if (useShiftTime)
            {
                var shift = Equipment.MainEquipment.GetShift(saveDate.TimeOfDay);
                if (shift == Equipment.MainEquipment.ShiftType.GY &&
                    saveDate.TimeOfDay > Equipment.MainEquipment.GY_SHIFT_START_TIME)
                {
                    saveDate = saveDate.AddDays(1);
                }
            }

            string path = Path.Combine(logRootPath, saveDate.ToString("yyyy"), saveDate.ToString("MM"));
            string pathAndFileName = Path.Combine(path, filename_prefix + saveDate.ToString(@"yyyy-MM-dd") + ".log");

            lock (threadRoot)
            {
                _logQueue.Enqueue(
                    delegate ()
                    {
                        LogRetentionSettings.DeleteOldFiles(logRootPath, retentionDays ?? LogRetentionSettings.DefaultDays, true);

                        if (Directory.Exists(path) == false)
                            Directory.CreateDirectory(path);

                        XElement root = new XElement("Logs");

                        try
                        {
                            if (File.Exists(pathAndFileName) == true)
                                root = XElement.Load(pathAndFileName);

                            var sub = new XElement("Log");

                            sub.Add(new XElement("Date", date));
                            sub.Add(log.ToXElement());
                            root.AddFirst(sub);
                            root.Save(pathAndFileName);

                            if (log is Utility.SamsungTPLog.LogBase)
                            {

                            }
                        }
                        catch (Exception e)
                        {
                            Trace.WriteLine(DateTime.Now + "," + e.ToString());
                        }
                    });
            }

            return date;
        }

        public DateTime WriteNotAppedLog(string logRootPath, string filename_prefix, object log, string seperator, bool useShiftTime = false, int? retentionDays = null)
        {
            DateTime date = DateTime.Now;
            var saveDate = date;
            if (useShiftTime)
            {
                var shift = Equipment.MainEquipment.GetShift(saveDate.TimeOfDay);
                if (shift == Equipment.MainEquipment.ShiftType.GY &&
                    saveDate.TimeOfDay > Equipment.MainEquipment.GY_SHIFT_START_TIME)
                {
                    saveDate = saveDate.AddDays(1);
                }
            }

            string path = Path.Combine(logRootPath, saveDate.ToString("yyyy"), saveDate.ToString("MM"));
            string pathAndFileName = Path.Combine(path, filename_prefix + saveDate.ToString(@"yyyy-MM-dd") + ".log");

            lock (threadRoot)
            {
                _logQueue.Enqueue(
                    delegate ()
                    {
                        LogRetentionSettings.DeleteOldFiles(logRootPath, retentionDays ?? LogRetentionSettings.DefaultDays, true);

                        if (Directory.Exists(path) == false)
                            Directory.CreateDirectory(path);

                        XElement root = new XElement("Logs");

                        try
                        {
                            var sub = new XElement("Log");

                            sub.Add(new XElement("Date", date));
                            sub.Add(log.ToXElement());
                            root.AddFirst(sub);
                            root.Save(pathAndFileName);
                        }
                        catch (Exception e)
                        {
                            Trace.WriteLine(DateTime.Now + "," + e.ToString());
                        }
                    });
            }

            return date;
        }

        public DateTime WriteCSVLog(string logRootPath, string filename, object log, string seperator, bool useShiftTime = false, int? retentionDays = null)
        {
            DateTime date = DateTime.Now;
            var saveDate = date;
            if (useShiftTime)
            {
                var shift = Equipment.MainEquipment.GetShift(saveDate.TimeOfDay);
                if (shift == Equipment.MainEquipment.ShiftType.GY &&
                    saveDate.TimeOfDay > Equipment.MainEquipment.GY_SHIFT_START_TIME)
                {
                    saveDate = saveDate.AddDays(1);
                }
            }

            string path = Path.Combine(logRootPath, saveDate.ToString("yyyy"), saveDate.ToString("MM"));
            string pathAndFileName = Path.Combine(path, filename + saveDate.ToString(@"yyyy-MM-dd") + ".log");

            lock (threadRoot)
            {
                _logQueue.Enqueue(
                    delegate ()
                    {
                        LogRetentionSettings.DeleteOldFiles(logRootPath, retentionDays ?? LogRetentionSettings.DefaultDays, true);
                        LogRetentionSettings.DeleteOldFiles(FAFramework.ConfigClasses.GlobalConst.CONFIG_BACKUP_PATH, LogRetentionSettings.ConfigBackupDays, true, true);

                        if (Directory.Exists(path) == false)
                            Directory.CreateDirectory(path);

                        StreamWriter sw = null;
                        try
                        {
                            if (!File.Exists(pathAndFileName))
                            {
                                var method = log.GetType().GetMethod("GetHeaders");
                                if (method != null)
                                {
                                    var headers = new List<string>(method.Invoke(log, null) as string[]);
                                    headers.Insert(0, "DateTime");
                                    using (var s = new StreamWriter(pathAndFileName, true))
                                        s.WriteLine(string.Join(seperator, headers));
                                }
                            }

                            using (sw = new StreamWriter(pathAndFileName, true))
                            {
                                sw.WriteLine(date.ToString("yyyy-MM-dd HH:mm:ss.fff") + seperator + log);
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            if (sw != null)
                            {
                                sw.Close();
                                sw.Dispose();
                            }
                        }
                    });
            }

            return date;
        }
    }
}
