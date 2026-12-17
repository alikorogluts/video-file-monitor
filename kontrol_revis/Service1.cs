using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;
using System.Timers;

namespace kontrol_revis
{
    public partial class Service1 : ServiceBase
    {
        Timer timer = new Timer();
        private int scanning;

        public Service1()
        {
            InitializeComponent();
        }

        protected override void OnStart(string[] args)
        {
            timer.Elapsed += new ElapsedEventHandler(OnElapsedTime);
            timer.Interval = 10000; // 300000
            timer.Enabled = true;

            WriteLog("Servis başlatıldı.");
        }

        protected override void OnStop()
        {
            timer.Enabled = false;
            WriteLog("Servis durduruldu.");
        }

        private void OnElapsedTime(object source, ElapsedEventArgs e)
        {
            if (System.Threading.Interlocked.Exchange(ref scanning, 1) != 0) return;
            try
            {
                var directory = Environment.GetEnvironmentVariable("VIDEO_DIRECTORY");
                var connectionString = Environment.GetEnvironmentVariable("VIDEO_DB_CONNECTION");
                if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(connectionString))
                {
                    WriteLog("VIDEO_DIRECTORY and VIDEO_DB_CONNECTION must be configured.");
                    return;
                }

                bool write = Environment.GetEnvironmentVariable("VIDEO_INSERT_MISSING") == "1";
                var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var db = new MySqlConnection(connectionString))
                {
                    db.Open();
                    using (var select = new MySqlCommand("SELECT video_yolu FROM data", db))
                    using (var rows = select.ExecuteReader())
                    {
                        while (rows.Read())
                            if (!rows.IsDBNull(0)) known.Add(rows.GetString(0));
                    }

                    var missing = Directory.EnumerateFiles(directory)
                        .Select(file => @"videolar\" + Path.GetFileName(file))
                        .Where(file => !known.Contains(file)).ToList();
                    if (missing.Count == 0) return;
                    LogEksikDosyalar(missing);
                    if (!write) return;

                    using (var transaction = db.BeginTransaction())
                    using (var insert = new MySqlCommand(
                        "INSERT INTO data (video_yolu) VALUES (@path)", db, transaction))
                    {
                        var path = insert.Parameters.Add("@path", MySqlDbType.VarChar);
                        foreach (string file in missing)
                        {
                            path.Value = file;
                            insert.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog("Video scan failed: " + ex.GetType().Name);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref scanning, 0);
            }
        }

        private void LogEksikDosyalar(List<string> eksikDosyalar)
        {
            string logDosyasi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DbControlServices", "missing.log");

            // Log dizini yoksa oluştur
            string logDizin = Path.GetDirectoryName(logDosyasi);
            if (!Directory.Exists(logDizin))
            {
                Directory.CreateDirectory(logDizin);
            }

            try
            {
                using (StreamWriter writer = new StreamWriter(logDosyasi, true))
                {
                    writer.WriteLine($"Eksik dosyalar ({DateTime.Now}):");

                    foreach (string dosya in eksikDosyalar)
                    {
                        writer.WriteLine(dosya);
                    }

                    writer.WriteLine();
                }
            }
            catch (Exception e)
            {
                // Hata yönetimi
                WriteLog($"Log dosyasına yazarken hata: {e.Message}");
            }
        }

        private void WriteLog(string message)
        {
            string log = "WindowsServiceLog";

            if (!EventLog.SourceExists(log))
            {
                EventLog.CreateEventSource(log, "Application");
            }
            EventLog.WriteEntry(log, message);
        }
    }
}
