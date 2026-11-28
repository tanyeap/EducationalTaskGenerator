using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    public class MatchingGenerator : ITaskGenerator
    {
        private readonly Random _random;

        public MatchingGenerator(Random? random = null)
        {
            _random = random ?? new Random();
        }

        public GeneratedTask Generate(Topic topic)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (topic.Terms == null || topic.Terms.Count < 2)
                throw new InvalidOperationException("В теме меньше 2 понятий");

            //Перемешиваем все термины темы
            List<Term> shuffled = new List<Term>(topic.Terms);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                Term temp = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = temp;
            }

            //Берем только ПЕРВЫЕ 6 тем, чтобы задание влезало на лист А4
            List<Term> selectedTerms = new List<Term>();
            for (int i = 0; i < shuffled.Count && i < 6; i++)
                selectedTerms.Add(shuffled[i]);

            //Собираем списки слов и определений
            List<string> concepts = new List<string>();
            List<string> definitions = new List<string>();

            foreach (Term t in selectedTerms)
            {
                concepts.Add(t.Word);
                definitions.Add(t.Definition);
            }

            //Перемешиваем определения, чтобы порядок не совпадал 
            for (int i = definitions.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                string temp = definitions[i];
                definitions[i] = definitions[j];
                definitions[j] = temp;
            }

            //Собираем ответы в список
            List<string> contentLines = new List<string>();

            //Добавляем слова
            foreach (string word in concepts)
                contentLines.Add(word);

            contentLines.Add(""); //Пустая строка-разделитель

            //Добавляем определения
            foreach (string def in definitions)
                contentLines.Add(def);

            string contentText = string.Join(Environment.NewLine, contentLines);

            List<string> answerLines = new List<string>();
            foreach (Term t in selectedTerms)
                answerLines.Add(t.Word + " — " + t.Definition);

            string answersText = string.Join(Environment.NewLine, answerLines);

            GeneratedTask result = new GeneratedTask();
            result.Title = "Сопоставление понятий: " + topic.Name;
            result.Instructions = "Соотнесите понятия из левой колонки с определениями из правой.";
            result.Content = contentText;
            result.Answers = answersText;

            result.MatchingLeftColumn = concepts;
            result.MatchingRightColumn = definitions;

            return result;
        }
    }
}