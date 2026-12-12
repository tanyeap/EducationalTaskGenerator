using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Linq;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    public class ComboBoxLoader
    {
        private readonly IDataRepository _repository;

        public ComboBoxLoader(IDataRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public void LoadSubjects(ComboBox gradeBox, ComboBox subjectBox)
        {
            subjectBox.Items.Clear();

            if (gradeBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                return;

            foreach (string folderName in _repository.GetSubjects(grade))
            {
                var topics = _repository.GetTopics(grade, folderName);
                string displayName = folderName;
                foreach (Topic t in topics)
                {
                    if (!string.IsNullOrWhiteSpace(t.Subject))
                    {
                        displayName = t.Subject;
                        break;
                    }
                }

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

            foreach (Topic topic in _repository.GetTopics(grade, subjectItem.Tag.ToString()!))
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
    }
}
