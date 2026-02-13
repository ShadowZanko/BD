using System.Runtime.InteropServices;

namespace code
{
    class Program
    {
        static void Main(string[] args)
        {
            Dictionary<string, int> positions = Readwork("positions3.csv");
            Console.WriteLine();
            Dictionary<string, int> workplaces = Readwork("workplaces.csv");
            Console.WriteLine();


            using StreamReader employementsReading = File.OpenText("Список работников на 2026.csv");
            int positionIndex = 5;
            int workplaceIndex = 4;

            int notFoundPositions = 0;
            int notFoundWorkplaces = 0;

            bool isFirst = true;

            while (!employementsReading.EndOfStream)
            {
                string? line = employementsReading.ReadLine();
                // if (isFirst)
                // {
                //     isFirst = false;
                //     continue;
                // }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] parts = line.Split(';');

                string positionName = Clean(parts[positionIndex]);
                string workplaceName = Clean(parts[workplaceIndex]);

                if (!positions.ContainsKey(positionName))
                {
                    notFoundPositions++;
                    Console.WriteLine(positionName);
                }

                if (!workplaces.ContainsKey(workplaceName))
                {
                    notFoundWorkplaces++;
                    Console.WriteLine(workplaceName);
                }
            }

            Console.WriteLine($"Not found positions: {notFoundPositions}");
            Console.WriteLine($"Workplace '{notFoundWorkplaces}' not found in workplaces dictionary.");
        }
        private static Dictionary<string, int> Readwork(string filePath)
        {
            var work = new Dictionary<string, int>();

            using var reader = new StreamReader(filePath);

            // 1) Явно читаем и выбрасываем заголовок
            reader.ReadLine();

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(',');

                if (parts.Length < 2)
                    continue;

                string idRaw = Clean(parts[0]);
                string name = Clean(parts[1]);
                

                // 2) Защита от заголовков
                if (idRaw.Equals("id", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("title", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!int.TryParse(idRaw, out int id))
                    continue;

                if (!work.ContainsKey(name))
                    work.Add(name, id);
            }

            return work;
        }

        private static string Clean(string s)
        {
            // убираем кавычки, пробелы и \r (Windows переносы)
            return s.Replace("\"", "").Trim();
        }
    }
}