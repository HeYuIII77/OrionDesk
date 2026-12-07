using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace OrionDesk.DAL
{
    /// <summary>
    /// 配置仓库 - JSON 文件读写（线程安全，带重试）
    /// </summary>
    public class ConfigRepository
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly object _saveLock = new object();

        /// <summary>
        /// 读取配置。仅当主文件存在但内容损坏时才用 .bak 恢复，.bak 也损坏时用 .gold 恢复。
        /// 主文件不存在视为首次使用或用户主动重置，不从备份复活；
        /// 瞬时 IO 错误（文件被占用/无权限）不当作损坏，绝不用旧备份覆盖主文件。
        /// </summary>
        public T? Load<T>(string filePath)
        {
            if (!File.Exists(filePath))
                return default;

            var result = TryRead<T>(filePath, out var data);
            if (result == ReadResult.Ok) return data;
            if (result != ReadResult.Corrupted) return default;

            // 主文件存在但已损坏：依次用 .bak、.gold 恢复
            foreach (var backupPath in new[] { filePath + ".bak", filePath + ".gold" })
            {
                if (TryRead<T>(backupPath, out var backup) != ReadResult.Ok) continue;
                try { File.Copy(backupPath, filePath, overwrite: true); }
                catch (Exception ex) { Debug.WriteLine($"[配置] 备份恢复复制失败: {ex.Message}"); }
                return backup;
            }

            return default;
        }

        /// <summary>
        /// 保存配置。原子写入 + 写之前备份 + 线程安全 + 重试。
        /// </summary>
        public void Save<T>(string filePath, T data)
        {
            lock (_saveLock)
            {
                var dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                var json = JsonSerializer.Serialize(data, JsonOpts);

                // 写之前备份：只有当前主文件有效时才备份（防止覆盖好的 .bak）
                if (TryRead<T>(filePath, out _) == ReadResult.Ok)
                {
                    try { File.Copy(filePath, filePath + ".bak", overwrite: true); }
                    catch (Exception ex) { Debug.WriteLine($"[配置] .bak 备份失败: {ex.Message}"); }
                }

                // 原子写入：tmp → rename，带重试（防杀毒软件/索引服务占用）
                var tmp = filePath + ".tmp";
                for (int i = 0; i < 3; i++)
                {
                    try
                    {
                        File.WriteAllText(tmp, json);
                        File.Move(tmp, filePath, overwrite: true);
                        return;
                    }
                    catch (IOException) when (i < 2)
                    {
                        Thread.Sleep(100 * (i + 1));
                    }
                }
            }
        }

        /// <summary>
        /// 首次加载成功后调用，创建 .gold 只读快照。
        /// 如果 .gold 已存在则跳过（保留最初的完好配置）。
        /// 快照前先验证主文件可解析，防止把损坏文件写成黄金备份。
        /// </summary>
        public void CreateGoldSnapshot(string filePath)
        {
            var gold = filePath + ".gold";
            if (File.Exists(gold) || !File.Exists(filePath)) return;

            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(filePath));
                File.Copy(filePath, gold);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[配置] .gold 快照跳过（文件不可解析或复制失败）: {ex.Message}");
            }
        }

        private enum ReadResult
        {
            /// <summary>读取并解析成功</summary>
            Ok,
            /// <summary>文件不存在</summary>
            Missing,
            /// <summary>内容为空或 JSON 损坏</summary>
            Corrupted,
            /// <summary>瞬时 IO 错误（占用/无权限），不代表文件损坏</summary>
            IoError
        }

        private ReadResult TryRead<T>(string filePath, out T? data)
        {
            data = default;
            if (!File.Exists(filePath)) return ReadResult.Missing;

            string json;
            try
            {
                json = File.ReadAllText(filePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return ReadResult.IoError;
            }

            if (string.IsNullOrWhiteSpace(json)) return ReadResult.Corrupted;
            try
            {
                data = JsonSerializer.Deserialize<T>(json, JsonOpts);
                return data != null ? ReadResult.Ok : ReadResult.Corrupted;
            }
            catch
            {
                return ReadResult.Corrupted;
            }
        }
    }
}
