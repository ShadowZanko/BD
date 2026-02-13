using Dapper;
using Npgsql;

namespace code
{
    class Program
    {
        private const string WorkplaceFilePath = "workplaces.csv";
        private const string PositionFilePath = "positions3.csv";
        private const string BigExcelFilePath = "Список работников на 2026.csv";
        private const string ConnectionString = "Host=localhost;Port=5535;Username=postgres;Password=password;Database=mydatabase";

        static void Main(string[] args)
        {
            IReadOnlyList<Workplace> defaultWorkplaces = ReadWorkplaces(WorkplaceFilePath);
            IReadOnlyList<Position> defaultPositions = ReadPositions(PositionFilePath);
            
            using NpgsqlDataSource dataSource = BuildDataSource();
            NpgsqlConnection connection = dataSource.OpenConnection();
            using NpgsqlTransaction transaction = connection.BeginTransaction();

            AddPgTrgmExtension(connection, transaction).Wait();
            Create_Workplaces_Table(connection, transaction).Wait();
            Insert_Workplaces(defaultWorkplaces, connection, transaction).Wait();
            Create_Positions_Table(connection, transaction).Wait();
            Insert_Positions(defaultPositions, connection, transaction).Wait();

            transaction.Commit();

            IReadOnlyList<string> workplaceNames = ReadWorkplaceNamesFromBigExcel(BigExcelFilePath);
            IReadOnlyList<string> parameters = [.. workplaceNames.Select(n => $"'{n}'").Distinct()];
            string rawString = string.Join(", ", parameters);

            IReadOnlyList<string> positionsFromBigExcel = GetPositionNamesFromBigExcel(BigExcelFilePath);
            string rawPositionsString = string.Join(", ", positionsFromBigExcel.Select(p => $"'{p}'").Distinct());


            (IReadOnlyList<int> ids, IReadOnlyList<string> names, IReadOnlyList<string> surnames, IReadOnlyList<string> patronymics, IReadOnlyList<string> workplaceNames2, IReadOnlyList<string> positionNames, IReadOnlyList<string> rates) = ReadBigExcelEntries(BigExcelFilePath);
            
            string employemenentsIdString = string.Join(", ", ids.Select(i => $"'{i}'"));
            string namesString = string.Join(", ", names.Select(n => $"'{n}'"));
            string surnameString = string.Join(", ", surnames.Select(s => $"'{s}'"));
            string patronymicString = string.Join(", ", patronymics.Select(p => $"'{p}'"));
            string workplaceNamesString = string.Join(", ", workplaceNames2.Select(w => $"'{w}'"));
            string positionNamesString = string.Join(", ", positionNames.Select(p => $"'{p}'"));
            string ratesString = string.Join(", ", rates.Select(r => $"'{r}'"));            
        }

        private static (IReadOnlyList<int> ids, IReadOnlyList<string> names, IReadOnlyList<string> surnames, IReadOnlyList<string> patronymics, IReadOnlyList<string> workplaceNames, IReadOnlyList<string> positionNames, IReadOnlyList<string> rates) ReadBigExcelEntries(string filePath)
        {
            List<int> ids = [];
            List<string> names = [];
            List<string> surnames = [];
            List<string> patronymics = [];
            List<string> workplaceNames = [];
            List<string> positionNames = [];
            List<string> rates = [];

            foreach (string line in ReadFileLines(filePath))
            {
                string[] parts = line.Split(';');

                string idString = parts[0];
                string nameString = parts[1];
                string surnameString = parts[2];
                string patronymicString = parts[3];
                string workplaceNameString = parts[4];
                string positionNameString = parts[5];
                string rateString = parts[6];

                if (string.IsNullOrWhiteSpace(positionNameString))
                {
                    break;
                }


                int id = int.TryParse(idString, out int parsedId) ? parsedId : 0;
                ids.Add(id);
                names.Add(nameString);
                surnames.Add(surnameString);
                patronymics.Add(patronymicString);
                workplaceNames.Add(workplaceNameString);
                positionNames.Add(positionNameString);
                rates.Add(rateString);
            }

            return (ids, names, surnames, patronymics, workplaceNames, positionNames, rates);
        }

        private static IReadOnlyList<string> GetPositionNamesFromBigExcel(string filePath)
        {
            List<string> positions = [];            
            foreach (string line in ReadFileLines(filePath))
            {
                string[] parts = line.Split(';');
                string position = parts[5];                
                if (string.IsNullOrWhiteSpace(position))
                {
                    break;
                }

                positions.Add(position);
            }

            return positions;
        }

        private static NpgsqlDataSource BuildDataSource()
        {
            NpgsqlDataSourceBuilder builder = new(ConnectionString);
            return builder.Build();
        }

        private static async Task AddPgTrgmExtension(NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            const string sql = "CREATE EXTENSION IF NOT EXISTS pg_trgm;";
            CommandDefinition command = new(sql, transaction: transaction);
            await connection.ExecuteAsync(command);
        }        

        private static string CleanStringFromQuotes(string s)
        {
            // убираем кавычки, пробелы и \r (Windows переносы)
            return s.Replace("\"", "").Trim();
        }

        private static IEnumerable<string> ReadFileLines(string filePath)
        {
            using var reader = new StreamReader(filePath);
            string? line;
            bool headerSkipped = false;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                
                if (!headerSkipped)
                {
                    headerSkipped = true;
                    continue;
                }

                yield return CleanStringFromQuotes(line);
            }
        }

        private static IReadOnlyList<Position> ReadPositions(string filePath)
        {
            List<Position> positions = [];
            foreach (string line in ReadFileLines(filePath))
            {
                string[] parts = line.Split(',');

                if (parts.Length != 2)
                {
                    continue;
                }

                int id = int.TryParse(parts[0], out int parsedId) ? parsedId : 0;
                string name = parts[1];
                positions.Add(new Position { Id = id, Name = name });
            }

            return positions;
        }

        private static IReadOnlyList<string> ReadWorkplaceNamesFromBigExcel(string filePath)
        {
            List<string> lines = [];
            foreach (string line in ReadFileLines(filePath))
            {
                string[] parts = line.Split(';');
                string workplaceName = parts[4];                
                if (string.IsNullOrWhiteSpace(workplaceName))
                {
                    continue;
                }

                lines.Add(workplaceName);
            }

            return lines;
        }

        private static IReadOnlyList<Workplace> ReadWorkplaces(string filePath)
        {
            List<Workplace> workplaces = [];
            foreach (string line in ReadFileLines(filePath))
            {
                string[] parts = line.Split(',');

                if (parts.Length != 3)
                {
                    continue;
                }

                int id = int.TryParse(parts[0], out int parsedId) ? parsedId : 0;
                string name = parts[1];
                string type = parts[2];
                workplaces.Add(new Workplace { Id = id, Name = name, Type = type });
            }

            return workplaces;
        }

        private static async Task Create_Positions_Table(NpgsqlConnection connection, NpgsqlTransaction transaction)
        {            
            const string sql = 
            """
            CREATE TABLE IF NOT EXISTS positions (
                id SERIAL PRIMARY KEY,
                name TEXT NOT NULL
            );
            """;
            CommandDefinition command = new(sql, transaction: transaction);
            await connection.ExecuteAsync(command);
        }

        private static async Task Insert_Positions(IReadOnlyList<Position> positions, NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            const string sql = 
            """
            INSERT INTO positions (id, name) VALUES (@id, @name) ON CONFLICT DO NOTHING;
            """;
            
            var parameters = positions.Select(p => new
            {
                id = p.Id,
                name = p.Name
            });

            CommandDefinition command = new(sql, parameters, transaction: transaction);
            await connection.ExecuteAsync(command);
        }

        private static async Task Create_Workplaces_Table(NpgsqlConnection connection, NpgsqlTransaction transaction)
        {            
            const string sql = 
            """
            CREATE TABLE IF NOT EXISTS workplaces (
                id SERIAL PRIMARY KEY,
                name TEXT NOT NULL,
                type TEXT NOT NULL
            );
            """;
            CommandDefinition command = new(sql, transaction: transaction);
            await connection.ExecuteAsync(command);
        }

        private static async Task Insert_Workplaces(IReadOnlyList<Workplace> workplaces, NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            const string sql = 
            """
            INSERT INTO workplaces (id, name, type) VALUES (@id, @name, @type) ON CONFLICT DO NOTHING;
            """;
            
            var parameters = workplaces.Select(w => new
            {
                id = w.Id,
                name = w.Name,
                type = w.Type 
            });

            CommandDefinition command = new(sql, parameters, transaction: transaction);
            await connection.ExecuteAsync(command);
        }

        public sealed class Workplace
        {
            public int Id { get; set; }
            public required string Name { get; set; }
            public required string Type { get; set; }
        }

        public sealed class Position
        {
            public int Id { get; set; }
            public required string Name { get; set; }
        }
    }
}