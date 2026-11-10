using EducationalTaskGenerator.Common;
using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Didactic
{
    public sealed class OddOneOutGenerator : ITaskGenerator
    {
        private const int OptionsCount = 4; //1 лишнее 
        private const int SameCategorySize = OptionsCount - 1; //сколько верных понятий нужно

        private readonly HashSet<string> _categoryWords;
        private readonly Random _random;

        public OddOneOutGenerator(IEnumerable<string> categoryWords, Random? random = null)
        {
            if (categoryWords is null)
                throw new ArgumentNullException(nameof(categoryWords));

            _categoryWords = new HashSet<string>(
                categoryWords.Where(w => !string.IsNullOrWhiteSpace(w)),
                StringComparer.OrdinalIgnoreCase); //со строчной или прописной буквы неважно

            if (_categoryWords.Count == 0)
                throw new ArgumentException("Набор слов категории пуст.", nameof(categoryWords));

            _random = random ?? new Random();
        }

        public GeneratedTask Generate(Topic topic)
        {
            if (topic?.Terms is null)
                throw new ArgumentException("Тема не содержит понятий.", nameof(topic));

            //свои понятия и лишние
            var sameCategory = new List<Term>();
            var distractors = new List<Term>();

            //проходим по всем понятиям темы и раскладываем по спискам
            foreach (var term in topic.Terms)
            {
                if (string.IsNullOrWhiteSpace(term.Word)) continue;
                if (_categoryWords.Contains(term.Word)) sameCategory.Add(term);
                else distractors.Add(term);
            }

            if (distractors.Count == 0)
                throw new InvalidOperationException("В теме нет понятия, не входящего в категорию — нельзя построить «Найди лишнее».");

            if (sameCategory.Count < SameCategorySize)
                throw new InvalidOperationException($"Нужно минимум {SameCategorySize} понятия из темы «{topic.Name}». " + $"Найдено {sameCategory.Count}.");

            //выбираем случайное лишнее понятие
            var distractor = distractors[_random.Next(distractors.Count)];

            var selected = sameCategory
                .OrderBy(r => _random.Next()) //перемешка
                .Take(SameCategorySize) //берем
                .ToList();

            //все 4 варианта в один список
            var options = selected
                .Select(t => (Term: t, IsOdd: false))   //три своих
                .Append((Term: distractor, IsOdd: true)) //одно лишнее
                .OrderBy(o => _random.Next())            
                .ToList();

            var content = new StringBuilder();
            content.AppendLine($"Найдите лишнее понятие, не относящееся к теме «{topic.Name}»:");
            
            for (int i = 0; i < options.Count; i++)
                content.AppendLine($"{i + 1}. {options[i].Term.Word}");

            var answers = new StringBuilder("Ответы:");
            answers.AppendLine();
            for (int i = 0; i < options.Count; i++)
            {
                //только лишнее понятие
                if (options[i].IsOdd)
                    answers.AppendLine($"Лишнее: {i + 1}. {options[i].Term.Word} — {options[i].Term.Definition}");
            }

            return new GeneratedTask
            {
                Title = $"Найди лишнее: {topic.Name}",
                Instructions = "Найдите понятие, которое не относится к заданной теме.",
                Content = content.ToString(),
                Answers = answers.ToString()
            };
        }
    }
}