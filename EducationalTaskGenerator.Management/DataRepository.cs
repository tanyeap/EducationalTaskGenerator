using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System.Text.Json;

namespace EducationalTaskGenerator.Management
{
    public class DataRepository : IDataRepository
    {
        //путь к папке с данными (data)
        private readonly string _basePath;

        // Конструктор для пользовательского интерфейса
        public DataRepository() : this(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data"))
        {
        }

        // Конструктор для тестов
        public DataRepository(string basePath)
        {
            _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
        }

        //метод, вычисляет в какой файл сохранять тему
        //сначала ищет уже существующий файл, а не создает новый
        private string GetTopicFilePath(Topic topic)
        {
            //строим путь к папке
            string folderPath = Path.Combine(_basePath, $"{topic.Grade}_class", topic.Subject);

            //ищем существующий файл по содержимому, чтобы не создать дубликат
            if (Directory.Exists(folderPath))
            {
                foreach (string file in Directory.GetFiles(folderPath, "*.json"))
                {
                    try
                    {
                        string json = File.ReadAllText(file);
                        Topic? parsed = JsonSerializer.Deserialize<Topic>(json, JsonSettings.DefaultOptions);
                        
                        //если имя темы совпало с тем, что мы сохраняем, то возвращаем путь в найденному файлу
                        if (parsed != null && string.Equals(parsed.Name, topic.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            return file;
                        }
                    }
                    catch { }
                }
            }

            //если старый файл не найден, то создаем новый
            string name = string.IsNullOrWhiteSpace(topic.Name) //если темы нет, создается случайное
                ? "topic_" + Guid.NewGuid().ToString("N").Substring(0, 8)
                : topic.Name;

            char[] badChars = Path.GetInvalidFileNameChars();
            char[] nameChars = name.ToCharArray();
            for (int i = 0; i < nameChars.Length; i++)
            {
                if (Array.IndexOf(badChars, nameChars[i]) >= 0)
                    nameChars[i] = '_';
            }

            name = new string(nameChars).Trim().TrimEnd('.');

            if (string.IsNullOrWhiteSpace(name))
                name = "topic_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            //добавляем в JSON
            return Path.Combine(folderPath, name + ".json");
        }

        //метод для удаления темы
        public void DeleteTopic(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Grade <= 0 || string.IsNullOrWhiteSpace(topic.Subject))
                throw new InvalidDataException("Некорректные данные темы (Grade или Subject)");

            //удаляем по стандартному имени файла
            string expectedPath = GetTopicFilePath(topic);
            if (File.Exists(expectedPath))
            {
                File.Delete(expectedPath);
                return;
            }

            //если файл по стандартному пути не нашелся, ищем вручную по содержимому папки
            string folderPath = Path.Combine(_basePath, $"{topic.Grade}_class", topic.Subject);
            if (Directory.Exists(folderPath))
            {
                foreach (string file in Directory.GetFiles(folderPath, "*.json"))
                {
                    try
                    {
                        string json = File.ReadAllText(file);
                        Topic? parsed = JsonSerializer.Deserialize<Topic>(json, JsonSettings.DefaultOptions);

                        if (parsed != null && string.Equals(parsed.Name, topic.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            File.Delete(file);
                            return;
                        }
                    }
                    catch (JsonException)
                    {
                        //если файл битый, мы не можем узнать его тему
                        //пропускаем
                    }
                    catch (IOException ex)
                    {
                        //если файл занят другим процессом, сообщаем об ошибке
                        throw new IOException($"Не удалось прочитать файл {file} для проверки темы", ex);
                    }
                }
            }

            //если тема не найдена, то сообщаем об ошибке
            throw new FileNotFoundException($"Тема '{topic.Name}' не найдена для удаления в папке {topic.Grade}_class/{topic.Subject}");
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