using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System.Text.Json;

namespace EducationalTaskGenerator.Management
{
    public class DataRepository : IDataRepository
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private readonly string _basePath;

        // конструктор для пользовательского интерфейса
        public DataRepository() : this(ResolveDefaultDataPath())
        {
        }

        // конструктор для тестов
        public DataRepository(string basePath)
        {
            _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
        }

        private static string ResolveDefaultDataPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string projectDataPath = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\data"));

            return Directory.Exists(projectDataPath)
                ? projectDataPath
                : Path.Combine(baseDir, "data");
        }

        private string GetTopicFilePath(Topic topic)
        {
            string name = string.IsNullOrWhiteSpace(topic.Name)
                ? "topic_" + Guid.NewGuid().ToString("N").Substring(0, 8)
                : topic.Name;

            char[] badChars = Path.GetInvalidFileNameChars();
            char[] nameChars = name.ToCharArray();
            for (int i = 0; i < nameChars.Length; i++)
            {
                if (Array.IndexOf(badChars, nameChars[i]) >= 0)
                    nameChars[i] = '_';
            }
            name = new string(nameChars).Trim();

            string folderPath = Path.Combine(_basePath, $"{topic.Grade}_class", topic.Subject);
            return Path.Combine(folderPath, name + ".json");
        }

        public void DeleteTopic(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Grade <= 0 || string.IsNullOrWhiteSpace(topic.Subject))
                return;

            // сначала пробуем удалить по стандартному имени файла
            string expectedPath = GetTopicFilePath(topic);
            if (File.Exists(expectedPath))
            {
                File.Delete(expectedPath);
                return;
            }

            // если имя джсона отличалось от topic.Name, тогда ищем файл по содержимому
            string folderPath = Path.Combine(_basePath, $"{topic.Grade}_class", topic.Subject);
            if (!Directory.Exists(folderPath))
                return;

            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    Topic? parsed = JsonSerializer.Deserialize<Topic>(File.ReadAllText(file), JsonOpts);
                    if (parsed != null && string.Equals(parsed.Name, topic.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(file);
                        return;
                    }
                }
                catch
                {
                }
            }
        }

        public List<string> GetSubjects(int grade)
        {
            var subjects = new List<string>();
            string gradeFolder = Path.Combine(_basePath, $"{grade}_class");

            if (!Directory.Exists(gradeFolder))
                return subjects;

            foreach (string subjectDir in Directory.GetDirectories(gradeFolder))
            {
                subjects.Add(Path.GetFileName(subjectDir));
            }

            return subjects;
        }

        public Topic? GetTopic(int grade, string subject, string topicName)
        {
            if (string.IsNullOrWhiteSpace(topicName))
                return null;

            return GetTopics(grade, subject)
                .FirstOrDefault(t => string.Equals(t.Name, topicName, StringComparison.OrdinalIgnoreCase));
        }

        // Возвращаем темы класса и предмета
        public List<Topic> GetTopics(int grade, string subject)
        {
            var topics = new List<Topic>();
            string folderPath = Path.Combine(_basePath, $"{grade}_class", subject);

            if (!Directory.Exists(folderPath))
                return topics;

            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    Topic? topic = JsonSerializer.Deserialize<Topic>(json, JsonOpts);

                    if (topic != null)
                    {
                        // Если в JSON не указано имя темы — берём имя файла
                        if (string.IsNullOrWhiteSpace(topic.Name))
                            topic.Name = Path.GetFileNameWithoutExtension(file);

                        topic.Grade = grade;
                        if (string.IsNullOrWhiteSpace(topic.Subject))
                            topic.Subject = subject;

                        topics.Add(topic);
                    }
                }
                catch
                {
                    // Игнорируем ошибки конкретного файла
                }
            }

            return topics;
        }
        // Загружает одну тему по конкретному пути к файлу
        public Topic? LoadTopic(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу темы не задан", nameof(path));

            if (!File.Exists(path))
                throw new FileNotFoundException("Файл темы не найден", path);

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Topic>(json, JsonOpts);
        }

        // Сохраняет тему по пути
        // {_basePath}/{Grade}_class/{Subject}/{Name}.json
        public void SaveTopic(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            // Проверяем, что можно построить путь
            if (topic.Grade <= 0)
                throw new InvalidDataException("Нельзя сохранить тему без Grade");

            if (string.IsNullOrWhiteSpace(topic.Subject))
                throw new InvalidDataException("Нельзя сохранить тему без Subject");

            string name = topic.Name;
            if (string.IsNullOrWhiteSpace(name))
                name = "topic_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            char[] badChars = Path.GetInvalidFileNameChars();
            char[] nameChars = name.ToCharArray();
            for (int i = 0; i < nameChars.Length; i++)
            {
                if (Array.IndexOf(badChars, nameChars[i]) >= 0)
                    nameChars[i] = '_';
            }
            name = new string(nameChars).Trim();

            // Собираем полный путь
            string fileName = name + ".json";
            string folderPath = Path.Combine(_basePath, topic.Grade + "_class", topic.Subject);
            string fullPath = Path.Combine(folderPath, fileName);

            // Если папки нет — создаём
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            // Превращаем объект в JSON и записываем в файл
            string json = JsonSerializer.Serialize(topic, JsonOpts);
            File.WriteAllText(fullPath, json);
        }

        // Сохраняет тему по указанному пути
        public void SaveTopic(Topic topic, string path)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу темы не задан", nameof(path));

            string fullPath = GetTopicFilePath(topic);
            if (!Path.IsPathRooted(path))
                fullPath = Path.Combine(_basePath, path);

            string? folderPath = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(folderPath) && !Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string json = JsonSerializer.Serialize(topic, JsonOpts);
            File.WriteAllText(fullPath, json);
        }

    }
}