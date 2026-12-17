using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace WebBanNongSanXML.Services;

public class DatabaseInitializer
{
    private readonly string _connectionString;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IConfiguration config, IWebHostEnvironment env, ILogger<DatabaseInitializer> logger)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? "Server=.;Database=DB_BanNongSanXML;Trusted_Connection=True;TrustServerCertificate=True;";
        _env = env;
        _logger = logger;
    }

    public void EnsureDatabaseInitialized()
    {
        try
        {
            var builder = new SqlConnectionStringBuilder(_connectionString);
            var targetDb = string.IsNullOrWhiteSpace(builder.InitialCatalog)
                ? "DB_BanNongSanXML"
                : builder.InitialCatalog;

            builder.InitialCatalog = "master";
            using (var masterConn = new SqlConnection(builder.ConnectionString))
            {
                masterConn.Open();
                using var checkCmd = new SqlCommand(
                    "IF DB_ID(@db) IS NULL BEGIN DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@db); EXEC(@sql); END",
                    masterConn);
                checkCmd.Parameters.AddWithValue("@db", targetDb);
                checkCmd.ExecuteNonQuery();
            }

            var scriptPath = Path.Combine(_env.ContentRootPath, "database.sql");
            if (!File.Exists(scriptPath))
            {
                _logger.LogWarning("Không tìm thấy file database.sql tại {Path}", scriptPath);
                return;
            }

            var scriptContent = File.ReadAllText(scriptPath);
            var batches = Regex.Split(scriptContent, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            foreach (var rawBatch in batches)
            {
                var batch = rawBatch.Trim();
                if (string.IsNullOrWhiteSpace(batch)) continue;
                if (batch.Contains("CREATE DATABASE", StringComparison.OrdinalIgnoreCase) &&
                    batch.Contains("sys.databases", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                using var cmd = new SqlCommand(batch, conn);
                cmd.CommandTimeout = 60;
                cmd.ExecuteNonQuery();
            }

            _logger.LogInformation("Đã kiểm tra và khởi tạo thành công CSDL {DbName}.", targetDb);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tự động khởi tạo CSDL SQL Server.");
        }
    }
}
