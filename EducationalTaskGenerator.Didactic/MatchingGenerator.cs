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
            return GenerateVariants(topic, 1)[0];
        }

        //метод генерирует несколько вариантов задания
        public List<GeneratedTask> GenerateVariants(Topic topic, int count)
        {
            if (topic == null)
                throw new ArgumentNullException(nameof(topic));

            if (count < 1)
                throw new ArgumentException("Количество вариантов должно быть больше 0");

            List<Term> validTerms = GetValidTerms(topic.Terms);
            if (validTerms.Count < 2)
                throw new InvalidOperationException("В теме меньше 2 понятий");

            List<Term> pool = Shuffle(validTerms);
            int poolIndex = 0;
            int termsPerVariant = Math.Min(6, validTerms.Count);
            var variants = new List<GeneratedTask>();

            for (int i = 1; i <= count; i++)
            {
                List<Term> selectedTerms = SelectTermsForVariant(validTerms, ref pool, ref poolIndex, termsPerVariant);
                variants.Add(BuildTask(topic, selectedTerms, i));
            }

            return variants;
        }

        private List<Term> SelectTermsForVariant(List<Term> validTerms, ref List<Term> pool, ref int poolIndex, int termsPerVariant)
        {
            var selectedTerms = new List<Term>(termsPerVariant);
            var usedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            while (selectedTerms.Count < termsPerVariant)
            {
                if (poolIndex >= pool.Count)
                {
                    pool = Shuffle(validTerms);
                    poolIndex = 0;
                }

                Term candidate = pool[poolIndex++];
                if (usedWords.Add(candidate.Word))
                    selectedTerms.Add(candidate);
            }

            return selectedTerms;
        }

        // Отбирает только заполненные и уникальные термины
        private List<Term> GetValidTerms(List<Term>? terms)
        {
            var result = new List<Term>();
            if (terms == null)
                return result;

            var seenWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Term term in terms)
            {
                if (term == null ||
                    string.IsNullOrWhiteSpace(term.Word) ||
                    string.IsNullOrWhiteSpace(term.Definition))
                    continue;

                string word = term.Word.Trim();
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

        //метод собирает одно готовое задание
        private GeneratedTask BuildTask(Topic topic, List<Term> selectedTerms, int variantNumber)
        {
            //Берем слова из терминов
            List<string> concepts = selectedTerms.Select(t => t.Word).ToList();
            //Берем определения и перемешиваем их
            List<string> definitions = Shuffle(selectedTerms.Select(t => t.Definition).ToList());

            if (definitions.Count > 1 && definitions.SequenceEqual(selectedTerms.Select(t => t.Definition)))
            {
                string first = definitions[0];
                definitions.RemoveAt(0);
                definitions.Add(first);
            }

            //Формируем текстовый для PDF 
            List<string> contentLines = new List<string>();
            contentLines.AddRange(concepts);
            contentLines.Add("");
            contentLines.AddRange(definitions);

            //Формируем ответы
            List<string> answerLines = selectedTerms
                .Select(t => $"{t.Word} — {t.Definition}")
                .ToList();

            //Возвращаем готовое задание
            return new MatchingTask
            {
                VariantNumber = variantNumber,
                Title = "Сопоставление понятий: " + topic.Name,
                Instructions = "Соедините стрелкой понятия из левой колонки с определениями из правой.",
                MatchingLeftColumn = concepts,
                MatchingRightColumn = definitions,
                Content = string.Join(Environment.NewLine, contentLines),
                Answers = string.Join(Environment.NewLine, answerLines)
            };
        }

        // Метод для перемешивания списка
        // Проходит по списку с конца и меняет элементы местами со случайными.
        private List<T> Shuffle<T>(IEnumerable<T> source)
        {
            // Создаем копию списка, чтобы не менять оригинал
            List<T> list = new List<T>(source);

            for (int i = list.Count - 1; i > 0; i--)
            {
                // Выбираем случайный индекс от 0 до i
                int j = _random.Next(i + 1);

                // Меняем местами элемент i и элемент j
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
            return list;
        }
    }
}