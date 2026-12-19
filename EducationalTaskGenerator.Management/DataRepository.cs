using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System.Text.Json;

namespace EducationalTaskGenerator.Management
{
    public class DataRepository : IDataRepository
    {
        //путь к папке с данными (data)
        private readonly string _basePath;

        private static readonly string[] ReservedFileNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        // Конструктор для тестов
        public DataRepository(string basePath)
        {
            _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
        }

        public DataRepository() : this(ResolveDefaultDataPath())
        {
        }

        private static string ResolveDefaultDataPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string projectDataPath = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\data"));

            return Directory.Exists(projectDataPath)
                ? projectDataPath
                : Path.Combine(baseDir, "data");
        }

        //вычисляет, в какой файл сохранять тему: сначала ищет существующий, иначе подбирает новое имя
        private string GetTopicFilePath(Topic topic)
        {
            string folderPath = Path.Combine(_basePath, $"{topic.Grade}_class", topic.Subject);

            string? existingFile = FindExistingTopicFile(folderPath, topic.Name);
            if (existingFile != null)
                return existingFile;

            return BuildUniqueFilePath(folderPath, topic.Name);
        }

        private string? FindExistingTopicFile(string folderPath, string topicName)
        {
            if (!Directory.Exists(folderPath))
                return null;

            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    Topic? parsed = JsonSerializer.Deserialize<Topic>(json, JsonSettings.DefaultOptions);

                    if (parsed != null && string.Equals(parsed.Name, topicName, StringComparison.OrdinalIgnoreCase))
                        return file;
                }
                catch { }
            }

            return null;
        }

        private string BuildUniqueFilePath(string folderPath, string topicName)
        {
            string name = SanitizeFileName(topicName);

            bool isReserved = Array.Exists(
                ReservedFileNames,
                r => string.Equals(r, name, StringComparison.OrdinalIgnoreCase));

            if (string.IsNullOrWhiteSpace(name) || isReserved)
                name = "topic_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            string candidatePath = Path.Combine(folderPath, name + ".json");
            int suffix = 2;
            while (File.Exists(candidatePath))
            {
                candidatePath = Path.Combine(folderPath, $"{name}_{suffix}.json");
                suffix++;
            }

            return candidatePath;
        }

        private static string SanitizeFileName(string? rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return string.Empty;

            char[] badChars = Path.GetInvalidFileNameChars();
            char[] nameChars = rawName.ToCharArray();

            for (int i = 0; i < nameChars.Length; i++)
            {
                if (Array.IndexOf(badChars, nameChars[i]) >= 0)
                    nameChars[i] = '_';
            }

            return new string(nameChars).Trim().TrimEnd('.');
        }

        //метод для удаления темы
        public void DeleteTopic(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Grade <= 0 || string.IsNullOrWhiteSpace(topic.Subject))
                throw new InvalidDataException("Некорректные данные темы (Grade или Subject)");

            string expectedPath = GetTopicFilePath(topic);
            if (File.Exists(expectedPath))
            {
                File.Delete(expectedPath);
                return;
            }

            throw new FileNotFoundException(
                $"Тема '{topic.Name}' не найдена для удаления в папке {topic.Grade}_class/{topic.Subject}");
        }

        //метод получения списка предметов для класса
        public List<string> GetSubjects(int grade)
        {
            var subjects = new List<string>();
            string gradeFolder = Path.Combine(_basePath, $"{grade}_class");
            //если папки класса нет, возвращаем пустой список
            if (!Directory.Exists(gradeFolder))
                return subjects;
            //из папки класса берем все названия найденных предметов
            foreach (string subjectDir in Directory.GetDirectories(gradeFolder))
            {
                subjects.Add(Path.GetFileName(subjectDir));
            }
            return subjects;
        }

        //метод получения одной темы по ее названию
        public Topic? GetTopic(int grade, string subject, string topicName)
        {
            if (string.IsNullOrWhiteSpace(topicName))
                return null;
            //получаем через метод GetTopics все темы
            //зачем ищем совпадения с названием
            return GetTopics(grade, subject)
                .FirstOrDefault(t => string.Equals(t.Name, topicName, StringComparison.OrdinalIgnoreCase));
        }

        //метод получения всех тем по предмету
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
                    Topic? topic = JsonSerializer.Deserialize<Topic>(json, JsonSettings.DefaultOptions);

                    if (topic != null)
                    {
                        //если в JSON не было имени, берем его из названия файла
                        if (string.IsNullOrWhiteSpace(topic.Name))
                            topic.Name = Path.GetFileNameWithoutExtension(file);

                        topic.Grade = grade;
                        if (string.IsNullOrWhiteSpace(topic.Subject))
                            topic.Subject = subject;

                        topics.Add(topic);
                    }
                }
                catch { }
            }

            return topics;
        }

        //метод сохранения темы
        public void SaveTopic(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Grade <= 0)
                throw new InvalidDataException("Нельзя сохранить тему без Grade");

            if (string.IsNullOrWhiteSpace(topic.Subject))
                throw new InvalidDataException("Нельзя сохранить тему без Subject");

            //узнаем куда сохранять
            string fullPath = GetTopicFilePath(topic);
            //получаем путь к папке
            string? folderPath = Path.GetDirectoryName(fullPath);

            //если папки нет, создаем ее
            if (!string.IsNullOrEmpty(folderPath) && !Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            //преобразуем объекты темы в JSON и записываем в файл
            string json = JsonSerializer.Serialize(topic, JsonSettings.DefaultOptions);
            File.WriteAllText(fullPath, json);
        }
    }
}