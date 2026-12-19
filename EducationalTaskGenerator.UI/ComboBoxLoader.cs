using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    public class ComboBoxLoader
    {
        private static readonly Dictionary<string, string> SubjectDisplayNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["environmental"] = "Окружающий мир",
            ["environment"] = "Окружающий мир",
            ["literature"] = "Литературное чтение",
            ["math"] = "Математика",
            ["russian"] = "Русский язык"
        };

        private readonly ITopicReader _topicReader;

        public ComboBoxLoader(ITopicReader topicReader)
        {
            _topicReader = topicReader ?? throw new ArgumentNullException(nameof(topicReader));
        }

        public void LoadSubjects(ComboBox gradeBox, ComboBox subjectBox)
        {
            subjectBox.Items.Clear();

            if (gradeBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                return;

            foreach (string folderName in _topicReader.GetSubjects(grade))
            {
                string displayName = GetSubjectDisplayName(grade, folderName);

                subjectBox.Items.Add(new ComboBoxItem
                {
                    Content = displayName,
                    Tag = folderName
                });
            }

            if (subjectBox.Items.Count > 0)
                subjectBox.SelectedIndex = 0;
        }

        public void LoadTopics(ComboBox gradeBox, ComboBox subjectBox, ComboBox topicBox)
        {
            topicBox.Items.Clear();

            if (gradeBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade) ||
                subjectBox.SelectedItem is not ComboBoxItem subjectItem ||
                subjectItem.Tag == null)
                return;

            foreach (Topic topic in _topicReader.GetTopics(grade, subjectItem.Tag.ToString()!))
            {
                topicBox.Items.Add(new ComboBoxItem
                {
                    Content = string.IsNullOrWhiteSpace(topic.Name) ? "Без названия" : topic.Name,
                    Tag = topic
                });
            }

            if (topicBox.Items.Count > 0)
                topicBox.SelectedIndex = 0;
        }

        private string GetSubjectDisplayName(int grade, string folderName)
        {
            if (SubjectDisplayNames.TryGetValue(folderName, out string mappedName))
                return mappedName;

            foreach (Topic t in _topicReader.GetTopics(grade, folderName))
            {
                if (!string.IsNullOrWhiteSpace(t.Subject))
                    return t.Subject;
            }

            return folderName;
        }
    }
}
