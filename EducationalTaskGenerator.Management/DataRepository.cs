using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Managements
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

        public DataRepository(string basePath)
        {
            _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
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
                    Topic topic = JsonSerializer.Deserialize<Topic>(json, JsonOpts);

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
        public Topic LoadTopic(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Путь к файлу темы не задан", nameof(path));

            if (!File.Exists(path))
                throw new FileNotFoundException("Файл темы не найден", path);

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Topic>(json, JsonOpts);
        }
    }
}