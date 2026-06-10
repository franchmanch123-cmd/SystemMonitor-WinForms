using System;
using System.Collections.Generic;
using System.Text;
using System;
using System.Data.SQLite;

namespace Practic_IS_21.AnnaMedkova
{
    public class DatabaseHelper
    {
        private readonly string connectionString = "Data Source=monitor_db.sqlite;Version=3;";

        public DatabaseHelper()
        {
            CreateTables();
        }

        public void CreateTables()
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                string createTableQuery = @"
                    CREATE TABLE IF NOT EXISTS ResourceLog (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        LogDate TEXT NOT NULL,
                        CPU_Usage REAL NOT NULL,
                        RAM_Usage_MB INTEGER NOT NULL,
                        TotalProcesses INTEGER NOT NULL
                    );";

                using (var command = new SQLiteCommand(createTableQuery, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public void SaveSnapshot(double cpu, long ram, int processes)
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                string insertQuery = @"
                    INSERT INTO ResourceLog (LogDate, CPU_Usage, RAM_Usage_MB, TotalProcesses) 
                    VALUES (@date, @cpu, @ram, @processes);";

                using (var command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    command.Parameters.AddWithValue("@cpu", cpu);
                    command.Parameters.AddWithValue("@ram", ram);
                    command.Parameters.AddWithValue("@processes", processes);

                    command.ExecuteNonQuery();
                }
            }
        }
    }
}