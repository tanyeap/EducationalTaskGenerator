using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace EducationalTaskGenerator.UI
{
    public sealed class ExportFileNameBuilder
    {
        private const int MaxTopicPartLength = 20;

        private static readonly Dictionary<string, string> SubjectAbbreviations = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Окружающий мир"] = "ОкрМир",
            ["Литературное чтение"] = "ЛитЧтение",
            ["Русский язык"] = "РусЯз",
            ["Математика"] = "Матем"
        };

        private static readonly Dictionary<string, string> TaskTypeLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Matching"] = "Соответствие",
            ["Crossword"] = "Кроссворд",
            ["OddOneOut"] = "НайдиЛишнее"
        };

        public string BuildPdfFileName(string subject, int grade, string topicName, string taskType)
        {
            string subjectPart = FormatSubject(subject);
            string gradePart = grade > 0 ? grade.ToString(CultureInfo.InvariantCulture) : "";
            string topicPart = FormatTopic(topicName);
            string taskPart = FormatTaskType(taskType);

            string rawName = $"{subjectPart}{gradePart}{topicPart}{taskPart}";
            string safeName = SanitizeFileName(rawName);

            if (string.IsNullOrWhiteSpace(safeName))
                safeName = "Учебное_задание";

            return $"{safeName}.pdf";
        }

        private string FormatSubject(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
                return "";

            string trimmed = subject.Trim();
            if (SubjectAbbreviations.TryGetValue(trimmed, out string? shortName))
                return shortName;

            return ToCompactPascalCase(trimmed, 16);
        }

        private string FormatTopic(string topicName)
        {
            if (string.IsNullOrWhiteSpace(topicName))
                return "";

            return ToCompactPascalCase(topicName, MaxTopicPartLength);
        }

        private string FormatTaskType(string taskType)
        {
            if (string.IsNullOrWhiteSpace(taskType))
                return "";

            string trimmed = taskType.Trim();
            if (TaskTypeLabels.TryGetValue(trimmed, out string? label))
                return label;

            return ToCompactPascalCase(trimmed, 16);
        }

        private string ToCompactPascalCase(string text, int maxLength)
        {
            var words = text
                .Split(new[] { ' ', '-', ',', '.', ':', ';', '«', '»', '"', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 1 || char.IsDigit(w[0])) // пропускаем предлоги/союзы из 1 буквы ("и", "в", "с") при сокращении
                .ToList();

            if (words.Count == 0)
                words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

            var sb = new StringBuilder();
            foreach (string word in words)
            {
                string capitalized = char.ToUpper(word[0], CultureInfo.CurrentCulture) + word.Substring(1);
                if (sb.Length + capitalized.Length > maxLength)
                {
                    if (sb.Length == 0)
                        sb.Append(capitalized.Substring(0, Math.Min(maxLength, capitalized.Length)));
                    break;
                }
                sb.Append(capitalized);
            }

            return sb.ToString();
        }

        private string SanitizeFileName(string name)
        {
            char[] invalidChars = Path.GetInvalidFileNameChars();
            var filtered = name.Where(c => Array.IndexOf(invalidChars, c) < 0).ToArray();
            return new string(filtered).Trim();
        }
    }
}