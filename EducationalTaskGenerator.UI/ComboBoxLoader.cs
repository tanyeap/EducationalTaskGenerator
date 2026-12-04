using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System.Linq;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    // для главного окна и окна для управления данными
    // вынесена загрузка выпадающих списков в один общ класс
    public static class ComboBoxLoader
    {
        public static void LoadSubjects(IDataRepository repository, ComboBox gradeBox, ComboBox subjectBox)
        {
            subjectBox.Items.Clear();

            if (gradeBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                return;

            foreach (string folderName in repository.GetSubjects(grade))
            {
                var topics = repository.GetTopics(grade, folderName);
                string displayName = topics.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.Subject))?.Subject ?? folderName;

                subjectBox.Items.Add(new ComboBoxItem
                {
                    Content = displayName,
                    Tag = folderName
                });
            }

            if (subjectBox.Items.Count > 0)
                subjectBox.SelectedIndex = 0;
        }

        public static void LoadTopics(IDataRepository repository, ComboBox gradeBox, ComboBox subjectBox, ComboBox topicBox)
        {
            topicBox.Items.Clear();

            if (gradeBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade) ||
                subjectBox.SelectedItem is not ComboBoxItem subjectItem ||
                subjectItem.Tag == null)
                return;

            foreach (Topic topic in repository.GetTopics(grade, subjectItem.Tag.ToString()!))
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
