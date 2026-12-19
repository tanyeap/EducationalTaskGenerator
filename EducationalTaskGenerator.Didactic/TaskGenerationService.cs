using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Didactic
{
    public class TaskGenerationService : ITaskGenerationService
    {
        private readonly ITopicReader _topicReader;
        private readonly Random _random;

        public TaskGenerationService(ITopicReader topicReader, Random? random = null)
        {
            _topicReader = topicReader ?? throw new ArgumentNullException(nameof(topicReader));
            _random = random ?? new Random();
        }

        //метод принимает настройки, достает данные и создает N вариантов задания
        public List<GeneratedTask> GenerateTasks(TaskConfiguration config)
        {
            Topic mainTopic = LoadValidatedTopic(config);

            if (string.Equals(config.TaskType, "Matching", StringComparison.OrdinalIgnoreCase))
                return new MatchingGenerator(_random).GenerateVariants(mainTopic, config.VariantsCount);

            List<string> categoryWords = new List<string>();
            List<Topic> allTopics = new List<Topic>();

            if (string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase))
            {
                categoryWords = GetCategoryWords(mainTopic);
                allTopics = _topicReader.GetTopics(config.Grade, config.Subject);
            }

            var result = new List<GeneratedTask>();
            for (int i = 0; i < config.VariantsCount; i++)
            {
                Topic preparedTopic = string.Equals(config.TaskType, "OddOneOut", StringComparison.OrdinalIgnoreCase)
                    ? PrepareOddOneOutTopic(mainTopic, allTopics)
                    : mainTopic;

                ITaskGenerator generator = CreateGenerator(config.TaskType, categoryWords);
                GeneratedTask task = generator.Generate(preparedTopic);
                task.VariantNumber = i + 1;
                result.Add(task);
            }

            return result;
        }

        private List<string> GetCategoryWords(Topic mainTopic)
        {
            var words = new List<string>();
            if (mainTopic.Terms != null)
            {
                foreach (var term in mainTopic.Terms)
                {
                    if (!string.IsNullOrWhiteSpace(term.Word))
                        words.Add(term.Word);
                }
            }

            if (words.Count < 5)
                throw new InvalidOperationException(
                    $"Для задания «Найди лишнее» нужно минимум 5 понятий в теме «{mainTopic.Name}». Найдено: {words.Count}.");

            return words;
        }

        //проверяем настройки и находим нужную тему в репозитории
        private Topic LoadValidatedTopic(TaskConfiguration config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (config.VariantsCount < 1)
                throw new ArgumentException("Количество вариантов должно быть не меньше 1", nameof(config));

            //получаем список тем для класса и предмета
            var topics = _topicReader.GetTopics(config.Grade, config.Subject);
            if (topics == null || topics.Count == 0)
                throw new InvalidOperationException($"Для класса {config.Grade} и предмета «{config.Subject}» не найдено ни одной темы");

            //ищем определенную тему по названию
            Topic? mainTopic = _topicReader.GetTopic(config.Grade, config.Subject, config.Topic);
            if (mainTopic == null)
                throw new InvalidOperationException($"Тема «{config.Topic}» не найдена");

            return mainTopic;
        }

        private ITaskGenerator CreateGenerator(string type, List<string> categoryWords)
        {
            if (string.Equals(type, "Crossword", StringComparison.OrdinalIgnoreCase))
                return new CrosswordGenerator(_random);

            if (string.Equals(type, "Matching", StringComparison.OrdinalIgnoreCase))
                return new MatchingGenerator(_random);

            if (string.Equals(type, "OddOneOut", StringComparison.OrdinalIgnoreCase))
                return new OddOneOutGenerator(categoryWords, _random);

            throw new NotSupportedException($"Тип задания «{type}» не поддерживается.");
        }

        //создаем тему для «найди лишнее»
        private Topic PrepareOddOneOutTopic(Topic mainTopic, List<Topic> allTopics)
        {
            List<Term> others = CollectDistractors(mainTopic, allTopics);
            if (others.Count == 0)
                throw new InvalidOperationException("Для задания «Найди лишнее» нужна хотя бы ещё одна тема с понятиями, не совпадающими с выбранной.");

            Term distractor = others[_random.Next(others.Count)];
            var composite = new Topic
            {
                Grade = mainTopic.Grade,
                Subject = mainTopic.Subject,
                Name = mainTopic.Name,
                Terms = new List<Term>(mainTopic.Terms)
            };
            composite.Terms.Add(distractor);
            return composite;
        }

        private List<Term> CollectDistractors(Topic mainTopic, List<Topic> allTopics)
        {
            var mainWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in mainTopic.Terms)
                mainWords.Add(t.Word);

            var others = new List<Term>();
            foreach (var topic in allTopics)
            {
                if (string.Equals(topic.Name, mainTopic.Name, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (topic.Terms == null)
                    continue;

                foreach (var term in topic.Terms)
                {
                    if (string.IsNullOrWhiteSpace(term.Word) || string.IsNullOrWhiteSpace(term.Definition))
                        continue;
                    if (!mainWords.Contains(term.Word))
                        others.Add(term);
                }
            }

            return others;
        }
    }
}