using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    public sealed class CrosswordGenerator : ITaskGenerator
    {
        private const int MinWords = 3;
        private const int MaxWords = 8; //>слов нельзя

        private readonly Random _random;
        private readonly CrosswordGridBuilder _gridBuilder;
        private readonly CrosswordFormatter _formatter;

        public CrosswordGenerator(Random? random = null)
            : this(random, null, null)
        {
        }

        internal CrosswordGenerator(
            Random? random,
            CrosswordGridBuilder? gridBuilder,
            CrosswordFormatter? formatter)
        {
            _random = random ?? new Random();
            _gridBuilder = gridBuilder ?? new CrosswordGridBuilder(_random);
            _formatter = formatter ?? new CrosswordFormatter();
        }

        // Генерирует задачу типа CrosswordTask на основе переданной темы
        public GeneratedTask Generate(Topic topic)
        {
            if (topic?.Terms is null)
                throw new ArgumentException("Тема не содержит понятий.", nameof(topic));

            var terms = GetValidTerms(topic.Terms)
                .OrderBy(_ => _random.Next())
                .Take(MaxWords)
                .ToList();

            if (terms.Count < MinWords)
                throw new InvalidOperationException(
                    $"Для кроссворда необходимо минимум {MinWords} отдельных слова (без пробелов, длиной от 2 букв) — " +
                    $"словосочетания не используются. В теме «{topic.Name}» найдено подходящих слов: {terms.Count}.");

            var placed = _gridBuilder.Build(terms); //строим сетку

            if (placed.Count < 2)
                throw new InvalidOperationException(
                    "Не удалось составить кроссворд: пересечения между словами не найдены.");

            return new CrosswordTask
            {
                Title = $"Кроссворд: {topic.Name}",
                Instructions = "Прочитайте определения. Подберите к каждому подходящее слово и решите кроссворд.",
                Content = _formatter.RenderQuestion(placed),
                Answers = _formatter.RenderAnswers(placed),
                CrosswordGrid = _formatter.BuildGridArray(placed),
                HorizontalClues = _formatter.BuildCluesList(placed, horizontal: true),
                VerticalClues = _formatter.BuildCluesList(placed, horizontal: false)
            };
        }

        private List<Term> GetValidTerms(List<Term> sourceTerms)
        {
            var result = new List<Term>();
            var seenWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var term in sourceTerms)
            {
                if (term == null ||
                    string.IsNullOrWhiteSpace(term.Word) ||
                    string.IsNullOrWhiteSpace(term.Definition))
                    continue;

                string word = term.Word.Trim();
                if (word.Length < 2 || word.Contains(' '))
                    continue;

                if (seenWords.Add(word))
                {
                    result.Add(new Term
                    {
                        Word = word,
                        Definition = term.Definition.Trim()
                    });
                }
            }

            return result;
        }
    }
}