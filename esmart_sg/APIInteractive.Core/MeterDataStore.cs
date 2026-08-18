using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using NewLife.Log;
using APIInteractive.Core.Models;

namespace APIInteractive.Core
{
    /// <summary>
    /// 水表基本信息本地存储（SQLite .db 文件）
    /// </summary>
    public static class MeterDataStore
    {
        private static string _connectionString;
        private static readonly object _lock = new object();

        /// <summary>
        /// 初始化数据库连接和表结构
        /// </summary>
        public static void Init()
        {
            var cfg = APIISetting.Current;
            string dbPath = cfg.dbPath;

            // 确保目录存在
            string dir = Path.GetDirectoryName(dbPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            _connectionString = $"Data Source={dbPath};Version=3;";

            lock (_lock)
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string sql = @"
                        CREATE TABLE IF NOT EXISTS MeterInfo (
                            MeterNo TEXT,
                            MeterType TEXT,
                            IsUploaded INTEGER DEFAULT 0
                        );
                        CREATE INDEX IF NOT EXISTS idx_is_uploaded ON MeterInfo(IsUploaded);
                    ";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            XTrace.WriteLine("本地数据库初始化完成: {0}", dbPath);
        }

        /// <summary>
        /// 重新写入所有水表基本信息（先清空再写入）
        /// </summary>
        public static void SaveMeterInfo(List<BasicInfo> meters)
        {
            if (meters == null || meters.Count == 0)
                return;

            lock (_lock)
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        // 清空旧数据
                        using (var cmd = new SQLiteCommand("DELETE FROM MeterInfo", conn, transaction))
                        {
                            cmd.ExecuteNonQuery();
                        }

                        // 写入新数据
                        foreach (var meter in meters)
                        {
                            string sql = @"INSERT INTO MeterInfo (MeterNo, MeterType, IsUploaded)
                                VALUES (@MeterNo, @MeterType, 0)";
                            using (var cmd = new SQLiteCommand(sql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MeterNo", meter.meterNo);
                                cmd.Parameters.AddWithValue("@MeterType", meter.meterType ?? "");
                                cmd.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                }
            }

            XTrace.WriteLine("重新写入水表信息 {0} 条", meters.Count);
        }

        /// <summary>
        /// 批量标记水表为已上传
        /// </summary>
        public static void MarkAsUploaded(List<string> meterNos)
        {
            if (meterNos == null || meterNos.Count == 0)
                return;

            lock (_lock)
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        foreach (var meterNo in meterNos)
                        {
                            string sql = "UPDATE MeterInfo SET IsUploaded = 1 WHERE MeterNo = @MeterNo";
                            using (var cmd = new SQLiteCommand(sql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@MeterNo", meterNo);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                }
            }
        }

        /// <summary>
        /// 获取未上传水表数量
        /// </summary>
        public static int GetUnuploadedCount()
        {
            lock (_lock)
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM MeterInfo WHERE IsUploaded = 0";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
        }

        /// <summary>
        /// 从本地数据库获取所有水表信息
        /// </summary>
        public static List<BasicInfo> GetAllMeterInfos()
        {
            var list = new List<BasicInfo>();

            lock (_lock)
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string sql = "SELECT MeterNo, MeterType FROM MeterInfo ORDER BY MeterNo";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new BasicInfo
                            {
                                meterNo = reader["MeterNo"]?.ToString() ?? "",
                                meterType = reader["MeterType"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }

            XTrace.WriteLine("从本地数据库读取水表信息 {0} 条", list.Count);
            return list;
        }
    }
}
